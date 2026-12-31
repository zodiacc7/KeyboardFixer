using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// One installed keyboard layout, read from Windows itself.
// For every physical key (scan code) and modifier combination we ask the layout
// which character it produces. That gives an exact map for any layout, no tables needed.
class Layout
{
    public IntPtr Hkl { get; set; }
    public string Id { get; set; }          // hex of the HKL, e.g. "00000429"
    public int LangId { get; set; }         // low word of the HKL
    public string Name { get; set; }        // display name
    public Dictionary<char, int> CharToCode = new Dictionary<char, int>();
    public Dictionary<int, char> CodeToChar = new Dictionary<int, char>();

    public bool Has(char c) { return CharToCode.ContainsKey(c); }
    public bool IsPersian { get { return (LangId & 0x3FF) == 0x29; } }
    public bool IsArabic { get { return (LangId & 0x3FF) == 0x01; } }
}

static class Layouts
{
    static List<Layout> installed = new List<Layout>();

    public static List<Layout> Installed { get { return installed; } }

    public static void Refresh()
    {
        var list = new List<Layout>();
        try
        {
            int n = Native.GetKeyboardLayoutList(0, null);
            if (n > 0)
            {
                var hkls = new IntPtr[n];
                n = Native.GetKeyboardLayoutList(n, hkls);
                for (int i = 0; i < n; i++)
                {
                    try { list.Add(Build(hkls[i])); } catch { }
                }
            }
        }
        catch { return; } // keep the previous list if Windows layout enumeration fails

        // Names: language name, with " #2" etc. when the same language is installed twice.
        var counts = new Dictionary<int, int>();
        foreach (var l in list)
        {
            int c; counts.TryGetValue(l.LangId, out c);
            counts[l.LangId] = c + 1;
        }
        var seen = new Dictionary<int, int>();
        foreach (var l in list)
        {
            l.Name = LangName(l.LangId);
            if (counts[l.LangId] > 1)
            {
                int s; seen.TryGetValue(l.LangId, out s);
                s++; seen[l.LangId] = s;
                l.Name += " #" + s;
            }
        }
        installed = list;
    }

    public static string IdOf(IntPtr hkl)
    {
        return ((uint)hkl.ToInt64()).ToString("X8");
    }

    // Finds an installed layout by its id; falls back to the same language if the exact one is gone.
    public static Layout Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var l in installed) if (l.Id == id) return l;
        uint v;
        if (!uint.TryParse(id, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return null;
        int lang = (int)(v & 0xFFFF);
        foreach (var l in installed) if (l.LangId == lang) return l;
        return null;
    }

    static string LangName(int langId)
    {
        try { return new CultureInfo(langId).NativeName; }
        catch { return "Layout " + langId.ToString("X4"); }
    }

    static Layout Build(IntPtr hkl)
    {
        var l = new Layout { Hkl = hkl, Id = IdOf(hkl), LangId = (int)(hkl.ToInt64() & 0xFFFF) };
        var st = new byte[256];
        var sb = new StringBuilder(8);

        // modifiers: 0 = none, 1 = Shift, 2 = AltGr (Ctrl+Alt), 3 = Shift+AltGr
        for (int m = 0; m < 4; m++)
        {
            for (uint sc = 1; sc < 0x59; sc++)
            {
                uint vk = Native.MapVirtualKeyEx(sc, 1 /* scancode -> vk */, hkl) & 0xFFFF;
                if (vk == 0) continue;

                Array.Clear(st, 0, st.Length);
                if ((m & 1) != 0) { st[0x10] = 0x80; st[0xA0] = 0x80; st[0xA1] = 0x80; }
                if ((m & 2) != 0) { st[0x11] = 0x80; st[0xA2] = 0x80; st[0x12] = 0x80; st[0xA5] = 0x80; }

                sb.Clear();
                // flag 4: keyboard state is not changed (Windows 10, version 1607 and newer)
                int n = Native.ToUnicodeEx(vk, sc, st, sb, sb.Capacity, 4, hkl);
                if (n != 1) continue;
                char c = sb[0];
                if (char.IsControl(c)) continue;

                int code = (int)sc * 4 + m;
                if (!l.CodeToChar.ContainsKey(code)) l.CodeToChar[code] = c;
                if (!l.CharToCode.ContainsKey(c)) l.CharToCode[c] = code;
            }
        }
        return l;
    }

    // Converts text typed on layout "from" into what the same keys produce on layout "to".
    public static string Map(string text, Layout from, Layout to)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            int code;
            char t;
            if (from.CharToCode.TryGetValue(c, out code) && to.CodeToChar.TryGetValue(code, out t))
                sb.Append(t);
            else
                sb.Append(c);
        }
        return sb.ToString();
    }

    // How many letters of the text belong to layout l and not to layout other.
    public static int Exclusive(string text, Layout l, Layout other)
    {
        int n = 0;
        foreach (char c in text)
            if (char.IsLetter(c) && l.Has(c) && !other.Has(c)) n++;
        return n;
    }
}

enum DigitScript { Latin, Persian, ArabicIndic }

static class Engine
{
    // Converts the text according to the rule. "target" is the layout the text was converted to (or null).
    public static string Process(string text, Rule rule, bool digits, out Layout target)
    {
        target = null;
        Layout from = null, to = null;

        if (rule.Pair)
        {
            Layout a = Layouts.Find(rule.A), b = Layouts.Find(rule.B);
            if (a != null && b != null && a != b)
            {
                int sa = Layouts.Exclusive(text, a, b), sb = Layouts.Exclusive(text, b, a);
                if (sa > sb) { from = a; to = b; }
                else if (sb > sa) { from = b; to = a; }
            }
        }
        else
        {
            // one-way: whatever matches best among the other installed layouts -> target
            to = Layouts.Find(rule.A);
            if (to != null)
            {
                int best = 0;
                foreach (var l in Layouts.Installed)
                {
                    if (l == to) continue;
                    int s = Layouts.Exclusive(text, l, to);
                    if (s > best) { best = s; from = l; }
                }
            }
        }

        string result = text;
        if (from != null && to != null)
        {
            result = Layouts.Map(text, from, to);
            target = to;
        }

        if (digits)
        {
            if (to != null) result = ConvertDigits(result, ScriptOf(to));
            else if (from == null && text.Any(c => c >= '\u06F0' && c <= '\u06F9')) result = ConvertDigits(result, DigitScript.Latin);
        }
        return result;
    }

    static DigitScript ScriptOf(Layout l)
    {
        if (l.IsPersian) return DigitScript.Persian;
        if (l.IsArabic) return DigitScript.ArabicIndic;
        return DigitScript.Latin;
    }

    static int DigitValue(char c)
    {
        if (c >= '0' && c <= '9') return c - '0';
        if (c >= '\u06F0' && c <= '\u06F9') return c - '\u06F0';
        if (c >= '\u0660' && c <= '\u0669') return c - '\u0660';
        return -1;
    }

    public static string ConvertDigits(string s, DigitScript script)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            int v = DigitValue(c);
            if (v < 0) sb.Append(c);
            else if (script == DigitScript.Persian) sb.Append((char)(0x06F0 + v));
            else if (script == DigitScript.ArabicIndic) sb.Append((char)(0x0660 + v));
            else sb.Append((char)('0' + v));
        }
        return sb.ToString();
    }
}
