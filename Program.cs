using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunValueName = "KeyboardFixer";

    [STAThread]
    static void Main(string[] args)
    {
        bool created;
        using (var mutex = new Mutex(true, "KeyboardFixer_SingleInstance_v2", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool hidden = args.Any(a => a.Equals("/tray", StringComparison.OrdinalIgnoreCase));
            Layouts.Refresh();
            Application.Run(new MainForm(hidden));
        }
    }

    public static bool IsStartupEnabled()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                return k != null && k.GetValue(RunValueName) != null;
        }
        catch { return false; }
    }

    public static void SetStartup(bool on)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (k == null) return;
                if (on) k.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\" /tray");
                else k.DeleteValue(RunValueName, false);
            }
        }
        catch { }
    }
}

// Hidden window that owns the hotkeys and the tray icon.
class MainForm : Form
{
    const int FirstHotkeyId = 100;
    const int MaxRules = 100;

    Settings settings;
    NotifyIcon tray;
    ContextMenuStrip trayMenu;
    SettingsForm settingsWin;
    bool busy;
    readonly bool startHidden;

    public MainForm(bool hidden)
    {
        startHidden = hidden;
        Text = "KeyboardFixer";
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-32000, -32000);
        _ = Handle; // create the window now so hotkeys can be registered

        settings = Settings.Load();
        if (!File.Exists(Settings.FilePath)) settings.Save();

        Loc.En = settings.English;
        Theme.Dark = settings.Dark;
        trayMenu = new ContextMenuStrip();
        BuildTrayMenu();
        tray = new NotifyIcon { Icon = LoadIcon(), Text = "KeyboardFixer", Visible = true, ContextMenuStrip = trayMenu };
        tray.DoubleClick += (s, e) => ShowSettings();

        string regFail = RegisterAll();
        if (!string.IsNullOrEmpty(regFail)) Warn(regFail);

        Application.Idle += WarmUpOnce;
        if (!startHidden) BeginInvoke(new Action(ShowSettings));
    }

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(false); // this window is never shown; the settings window is separate
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            var rule = settings.Rules.FirstOrDefault(r => r.Id == id);
            if (rule != null) BeginInvoke(new Action(() => Fix(rule)));
            return;
        }
        base.WndProc(ref m);
    }

    // Registers every enabled rule. Returns the names of the shortcuts that failed.
    void BuildTrayMenu()
    {
        trayMenu.Items.Clear();
        trayMenu.Items.Add(Loc.S("tray_settings"), null, (s, e) => ShowSettings());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(Loc.S("tray_exit"), null, (s, e) => ExitApp());
    }

    // Tells the user (via a tray balloon) that some shortcuts could not be registered.
    void Warn(string msg)
    {
        try { tray.ShowBalloonTip(4000, "KeyboardFixer", msg, ToolTipIcon.Warning); } catch { }
    }

    string RegisterAll()
    {
        for (int i = 0; i < MaxRules; i++) Native.UnregisterHotKey(Handle, FirstHotkeyId + i);
        var failed = new List<string>();
        for (int i = 0; i < settings.Rules.Count && i < MaxRules; i++)
        {
            var r = settings.Rules[i];
            r.Id = FirstHotkeyId + i;
            if (!r.Enabled) continue;
            uint mods, vk;
            if (!Hotkeys.TryParse(r.Hotkey, out mods, out vk)) { failed.Add(Hotkeys.Display(r.Hotkey)); continue; }
            if (!Native.RegisterHotKey(Handle, r.Id, mods | Native.MOD_NOREPEAT, vk))
                failed.Add(Hotkeys.Display(r.Hotkey));
        }
        return string.Join("، ", failed);
    }

    string Apply(Settings s)
    {
        settings = s;
        Loc.En = s.English;
        Theme.Dark = s.Dark;
        BuildTrayMenu();
        try { settings.Save(); } catch { }
        Program.SetStartup(s.Startup);
        return RegisterAll();
    }

    void ShowSettings()
    {
        if (settingsWin != null && !settingsWin.IsDisposed)
        {
            settingsWin.Activate();
            return;
        }
        OpenSettings(0, null);
    }

    // Opens the settings window. "state" keeps unsaved edits when the window is reopened.
    void OpenSettings(int page, Settings state)
    {
        Layouts.Refresh();
        var st = state ?? settings.Clone();
        if (state == null) st.Startup = Program.IsStartupEnabled();
        var old = settingsWin;
        settingsWin = new SettingsForm(st, Apply, LiveAppearance, page);
        settingsWin.Show();
        settingsWin.Activate();
        if (old != null && !old.IsDisposed) old.Close();
    }

    // Language or theme changed in the window: apply and save it now, then reopen the window.
    void LiveAppearance(Settings state, int page)
    {
        settings.English = state.English;
        settings.Dark = state.Dark;
        Loc.En = settings.English;
        Theme.Dark = settings.Dark;
        BuildTrayMenu();
        try { settings.Save(); } catch { }
        BeginInvoke(new Action(() => OpenSettings(page, state)));
    }

    void ExitApp()
    {
        tray.Visible = false;
        tray.Dispose();
        Application.Exit();
    }

    void WarmUpOnce(object sender, EventArgs e)
    {
        Application.Idle -= WarmUpOnce;
        try
        {
            Layout unused;
            Engine.Process("warm up", settings.Rules.FirstOrDefault() ?? new Rule(), true, out unused);
            GetClipText();
        }
        catch { }
    }

    static Icon LoadIcon()
    {
        try
        {
            using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                if (st != null) return new Icon(st);
        }
        catch { }
        return SystemIcons.Application;
    }

    // ---------- the actual work ----------
    void Fix(Rule rule)
    {
        if (busy) return;
        busy = true;
        bool deferred = false;
        try
        {
            uint mods, vk;
            Hotkeys.TryParse(rule.Hotkey, out mods, out vk);
            WaitKeyUp((int)vk, 400);
            ReleaseHeldModifiers();

            var backup = BackupClipboard();
            uint seq = Native.GetClipboardSequenceNumber();
            SendCtrl(0x43); // Ctrl+C

            string got = null;
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 400)
            {
                if (Native.GetClipboardSequenceNumber() != seq)
                {
                    got = GetClipText();
                    if (!string.IsNullOrEmpty(got)) break;
                }
                Thread.Sleep(3);
            }

            if (string.IsNullOrEmpty(got))
            {
                if (Native.GetClipboardSequenceNumber() != seq) RestoreClipboard(backup);
                return;
            }

            Layout target;
            string result = Engine.Process(got, rule, settings.Digits, out target);
            if (result == got)
            {
                RestoreClipboard(backup);
                return;
            }

            SetClipText(result);
            SendCtrl(0x56); // Ctrl+V

            if (settings.SwitchLayout && target != null)
                Native.PostMessage(Native.GetForegroundWindow(), Native.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, target.Hkl);

            // Restore the old clipboard shortly after the paste, without blocking the UI.
            deferred = true;
            var timer = new System.Windows.Forms.Timer();
            timer.Interval = 350;
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();
                try { RestoreClipboard(backup); } catch { }
                busy = false;
            };
            timer.Start();
        }
        catch { }
        finally { if (!deferred) busy = false; }
    }

    static void WaitKeyUp(int vk, int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms && (Native.GetAsyncKeyState(vk) & 0x8000) != 0)
            Thread.Sleep(10);
    }

    static readonly int[] ModifierVks = { 0x10, 0x11, 0x12, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C };

    static void ReleaseHeldModifiers()
    {
        foreach (int vk in ModifierVks)
        {
            if ((Native.GetAsyncKeyState(vk) & 0x8000) != 0)
            {
                bool extended = vk == 0xA3 || vk == 0xA5 || vk == 0x5B || vk == 0x5C;
                Native.keybd_event((byte)vk, 0, extended ? 3u : 2u, UIntPtr.Zero);
            }
        }
    }

    static void SendCtrl(byte vk)
    {
        Native.keybd_event(0x11, 0, 0, UIntPtr.Zero);
        Native.keybd_event(vk, 0, 0, UIntPtr.Zero);
        Native.keybd_event(vk, 0, 2, UIntPtr.Zero);
        Native.keybd_event(0x11, 0, 2, UIntPtr.Zero);
    }

    // ---------- clipboard ----------
    static string GetClipText()
    {
        for (int i = 0; i < 5; i++)
        {
            try
            {
                return Clipboard.ContainsText(TextDataFormat.UnicodeText)
                    ? Clipboard.GetText(TextDataFormat.UnicodeText) : null;
            }
            catch { Thread.Sleep(20); }
        }
        return null;
    }

    static void SetClipText(string text)
    {
        for (int i = 0; i < 8; i++)
        {
            try { Clipboard.SetDataObject(text, false); return; }
            catch { Thread.Sleep(30); }
        }
    }

    static List<KeyValuePair<string, object>> BackupClipboard()
    {
        var list = new List<KeyValuePair<string, object>>();
        try
        {
            var d = Clipboard.GetDataObject();
            if (d == null) return list;
            foreach (string f in d.GetFormats(false))
            {
                try
                {
                    object v = d.GetData(f, false);
                    if (v != null) list.Add(new KeyValuePair<string, object>(f, v));
                }
                catch { }
            }
        }
        catch { }
        return list;
    }

    static void RestoreClipboard(List<KeyValuePair<string, object>> backup)
    {
        try
        {
            if (backup.Count == 0) { Clipboard.Clear(); return; }
            var d = new DataObject();
            foreach (var kv in backup)
            {
                try { d.SetData(kv.Key, kv.Value); } catch { }
            }
            Clipboard.SetDataObject(d, true);
        }
        catch { }
    }
}
