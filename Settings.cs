using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

// One shortcut. Pair = converts between A and B (direction detected automatically).
// One-way (Pair = false) = converts whatever matches best into layout A.
class Rule
{
    public bool Pair = true;
    public string A = "", B = "";
    public string Hotkey = "";
    public bool Enabled = true;
    public int Id;   // runtime hotkey id

    public Rule Clone() { return (Rule)MemberwiseClone(); }

    public string Describe()
    {
        if (Pair) return Loc.S("pair_prefix") + LayoutName(A) + "  ↔  " + LayoutName(B);
        return Loc.S("oneway_prefix") + LayoutName(A);
    }

    static string LayoutName(string id)
    {
        var l = Layouts.Find(id);
        return l != null ? l.Name : Loc.S("not_installed") + id;
    }
}

class Settings
{
    public bool Startup;          // stored in the registry (Run key), not in the file
    public bool Digits = true;
    public bool SwitchLayout;
    public bool English;          // UI language: false = Persian, true = English
    public bool Dark;             // UI theme
    public List<Rule> Rules = new List<Rule>();

    public static string FilePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyboardFixer", "settings.ini"); }
    }

    public Settings Clone()
    {
        var s = (Settings)MemberwiseClone();
        s.Rules = Rules.Select(r => r.Clone()).ToList();
        return s;
    }

    public static Settings Load()
    {
        var s = new Settings();
        s.Startup = Program.IsStartupEnabled();
        if (!File.Exists(FilePath))
        {
            s.Rules = DefaultRules();
            return s;
        }
        try
        {
            foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                if (key == "digits") s.Digits = val == "1";
                else if (key == "switchlayout") s.SwitchLayout = val == "1";
                else if (key == "lang") s.English = val == "en";
                else if (key == "theme") s.Dark = val == "dark";
                else if (key == "rule")
                {
                    var r = ParseRule(val);
                    if (r != null) s.Rules.Add(r);
                }
            }
        }
        catch { }
        return s;
    }

    public void Save()
    {
        var sb = new StringBuilder();
        sb.AppendLine("version=2");
        sb.AppendLine("digits=" + (Digits ? "1" : "0"));
        sb.AppendLine("switchlayout=" + (SwitchLayout ? "1" : "0"));
        sb.AppendLine("lang=" + (English ? "en" : "fa"));
        sb.AppendLine("theme=" + (Dark ? "dark" : "light"));
        foreach (var r in Rules) sb.AppendLine("rule=" + FormatRule(r));
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
    }

    static string FormatRule(Rule r)
    {
        return (r.Pair ? "pair" : "one") + "|" + r.A + "|" + r.B + "|" + r.Hotkey + "|" + (r.Enabled ? "1" : "0");
    }

    static Rule ParseRule(string v)
    {
        var p = v.Split('|');
        if (p.Length != 5 || p[1].Length == 0) return null;
        return new Rule
        {
            Pair = p[0] == "pair",
            A = p[1],
            B = p[2],
            Hotkey = p[3],
            Enabled = p[4] == "1"
        };
    }

    public static List<Rule> DefaultRules()
    {
        var fa = Layouts.Installed.FirstOrDefault(l => l.IsPersian);
        var en = Layouts.Installed.FirstOrDefault(l => (l.LangId & 0x3FF) == 0x09);
        return new List<Rule>
        {
            new Rule
            {
                Pair = true,
                A = fa != null ? fa.Id : "00000429",
                B = en != null ? en.Id : "00000409",
                Hotkey = "Ctrl+Alt+Space",
                Enabled = true
            }
        };
    }
}

static class Hotkeys
{
    // "Ctrl+Alt+Space" -> modifiers + virtual key
    public static bool TryParse(string s, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        if (string.IsNullOrEmpty(s)) return false;
        var parts = s.Split('+');
        for (int i = 0; i < parts.Length - 1; i++)
        {
                switch (parts[i].Trim())
                {
                    case "Ctrl":
                    case "Control": mods |= Native.MOD_CONTROL; break;
                    case "Alt":
                    case "Menu": mods |= Native.MOD_ALT; break;
                    case "Shift": mods |= Native.MOD_SHIFT; break;
                    case "Win":
                    case "Windows": mods |= Native.MOD_WIN; break;
                    default: return false;
                }
        }
        Keys k;
        if (!Enum.TryParse(parts[parts.Length - 1].Trim(), true, out k)) return false;
        vk = (uint)((int)k & 0xFFFF);
        return vk != 0;
    }

    public static string Display(string s)
    {
        return string.IsNullOrEmpty(s) ? "" : s.Replace("+", " + ");
    }
}
