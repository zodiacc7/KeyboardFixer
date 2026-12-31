using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

static class Theme
{
    public static bool Dark;

    public static Color Bg { get { return Dark ? Color.FromArgb(24, 24, 28) : Color.FromArgb(240, 240, 242); } }
    public static Color Card { get { return Dark ? Color.FromArgb(32, 33, 38) : Color.White; } }
    public static Color Header { get { return Bg; } }
    public static Color Accent { get { return Dark ? Color.FromArgb(38, 166, 190) : Color.FromArgb(14, 110, 140); } }
    public static Color AccentHover { get { return Dark ? Color.FromArgb(58, 186, 210) : Color.FromArgb(11, 90, 118); } }
    public static Color Text { get { return Dark ? Color.FromArgb(235, 235, 240) : Color.FromArgb(20, 20, 24); } }
    public static Color Muted { get { return Dark ? Color.FromArgb(150, 150, 160) : Color.FromArgb(110, 110, 118); } }
    public static Color Border { get { return Dark ? Color.FromArgb(58, 60, 68) : Color.FromArgb(228, 228, 232); } }
    public static Color Off { get { return Dark ? Color.FromArgb(80, 82, 92) : Color.FromArgb(190, 190, 196); } }
    public static Color Sel { get { return Dark ? Color.FromArgb(34, 62, 72) : Color.FromArgb(224, 240, 246); } }
    public static Color Seg { get { return Dark ? Color.FromArgb(44, 46, 54) : Color.FromArgb(226, 226, 230); } }
    public static Color HeaderSub { get { return Muted; } }

    public static readonly Font Body = new Font("Segoe UI", 9.5f);
    public static readonly Font Bold = new Font("Segoe UI Semibold", 10f);
    public static readonly Font Title = new Font("Segoe UI Semibold", 13f);
    public static readonly Font Small = new Font("Segoe UI", 8.5f);

    public static Button MakeButton(string text, bool primary, int width)
    {
        var b = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            Font = Body,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            BackColor = primary ? Accent : Seg,
            ForeColor = primary ? Color.White : Text
        };
        b.FlatAppearance.BorderSize = 0;
        b.TabStop = false;
        b.FlatAppearance.MouseOverBackColor = primary ? AccentHover : Off;
        Round(b, 8);
        return b;
    }

    public static Label MakeLabel(string text, int x, int y, int w, int h, Font font, Color color)
    {
        return new Label { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = font, ForeColor = color, BackColor = Color.Transparent };
    }

    public static Panel MakeCard(int x, int y, int w, int h)
    {
        return new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Card };
    }

    // Gives a button rounded corners (clips its region). Re-applied on resize.
    public static void Round(Control c, int radius)
    {
        Action apply = () =>
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using (var p = Rounded(new Rectangle(0, 0, c.Width, c.Height), radius))
                c.Region = new Region(p);
        };
        c.Resize += (s, e) => apply();
        apply();
    }

    public static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

// iOS-style on/off switch. Persian: switch on the left, text on the right. English: the reverse.
class ToggleSwitch : Control
{
    bool on;
    public event EventHandler CheckedChanged;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Card;
        ForeColor = Theme.Text;
        Font = Theme.Body;
        Cursor = Cursors.Hand;
        Height = 30;
    }

    public bool Checked
    {
        get { return on; }
        set
        {
            if (on == value) return;
            on = value;
            Invalidate();
            var h = CheckedChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Checked = !Checked;
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        bool rtl = !Loc.En;
        const int tw = 42, th = 24;
        var track = new Rectangle(rtl ? 0 : Width - tw, (Height - th) / 2, tw, th);
        using (var path = Theme.Rounded(track, th / 2))
        using (var br = new SolidBrush(on ? Theme.Accent : Theme.Off))
            g.FillPath(br, path);

        int kd = th - 6;
        int kx = on ? track.Right - kd - 3 : track.X + 3;
        using (var br = new SolidBrush(Color.White))
            g.FillEllipse(br, kx, track.Y + 3, kd, kd);

        var textRect = rtl
            ? new Rectangle(tw + 12, 0, Width - tw - 12, Height)
            : new Rectangle(0, 0, Width - tw - 12, Height);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
                    | (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);
        TextRenderer.DrawText(g, Text, Font, textRect, ForeColor, flags);
    }
}

// Captures a key combination such as Ctrl+Alt+Space.
class HotkeyBox : TextBox
{
    public string Value { get; private set; }

    public HotkeyBox()
    {
        ReadOnly = true;
        TextAlign = HorizontalAlignment.Center;
        Font = Theme.Body;
        BackColor = Theme.Card;
        ForeColor = Theme.Text;
        Value = "";
    }

    public void SetValue(string v)
    {
        Value = v ?? "";
        Text = Hotkeys.Display(Value);
    }

    protected override bool IsInputKey(Keys keyData) { return keyData != Keys.Tab; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Escape: clear the box and pass the key through, so a dialog can cancel.
        if (e.KeyCode == Keys.Escape)
        {
            SetValue("");
            base.OnKeyDown(e);
            return;
        }
        e.Handled = true;
        e.SuppressKeyPress = true;
        switch (e.KeyCode)
        {
            case Keys.ControlKey:
            case Keys.ShiftKey:
            case Keys.Menu:
            case Keys.LWin:
            case Keys.RWin:
                return;
        }
        bool fkey = e.KeyCode >= Keys.F1 && e.KeyCode <= Keys.F24;
        if (e.Modifiers == Keys.None && !fkey)
        {
            System.Media.SystemSounds.Beep.Play();
            return;
        }
        var parts = new List<string>();
        if ((e.Modifiers & Keys.Control) != 0) parts.Add("Ctrl");
        if ((e.Modifiers & Keys.Alt) != 0) parts.Add("Alt");
        if ((e.Modifiers & Keys.Shift) != 0) parts.Add("Shift");
        parts.Add(e.KeyCode.ToString());
        SetValue(string.Join("+", parts));
    }
}

// Segmented control: tab switcher in the header (outlined pill) or a filled
// two-option picker inside the settings page (accent fill for the selected option).
class SegmentedTabs : Control
{
    public string[] Items = new string[0];
    readonly bool filled;
    int sel;
    public event EventHandler SelectedChanged;

    public SegmentedTabs(bool filled)
    {
        this.filled = filled;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Header;
        Cursor = Cursors.Hand;
    }

    public int SelectedIndex
    {
        get { return sel; }
        set
        {
            if (sel == value) return;
            sel = value;
            Invalidate();
            var h = SelectedChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
    }

    bool Rtl { get { return !Loc.En; } }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int n = Items.Length;
        if (n == 0) return;
        int slot = Math.Max(0, Math.Min(n - 1, e.X * n / Math.Max(1, Width)));
        SelectedIndex = Rtl ? n - 1 - slot : slot;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        using (var path = Theme.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2))
        using (var br = new SolidBrush(Theme.Seg))
            g.FillPath(br, path);

        int n = Items.Length;
        if (n == 0) return;
        float w = (float)Width / n;
        for (int slot = 0; slot < n; slot++)
        {
            int idx = Rtl ? n - 1 - slot : slot;
            bool active = idx == sel;
            var cell = new Rectangle((int)(slot * w), 0, (int)w, Height);
            Color textColor = active ? Theme.Text : Theme.Muted;
            if (active)
            {
                var pill = new Rectangle(cell.X + 3, 3, cell.Width - 6, Height - 6);
                using (var path = Theme.Rounded(pill, (Height - 6) / 2))
                using (var br = new SolidBrush(filled ? Theme.Accent : Theme.Card))
                    g.FillPath(br, path);
                if (filled) textColor = Color.White;
            }
            TextRenderer.DrawText(g, Items[idx], active ? Theme.Bold : Theme.Body, cell, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}

// Two-option picker made of native radio buttons drawn as buttons (Appearance = Button).
// It sits in its own panel, so each picker is its own radio group. The selected option uses the accent color.
class ChoiceBox : Panel
{
    readonly RadioButton[] rb = new RadioButton[2];
    int sel;
    bool updating;
    public event EventHandler SelectedChanged;

    public ChoiceBox(Control page, int x, int y, int w, int h, string first, string second)
    {
        BackColor = page.BackColor;
        Location = new Point(x, y);
        Size = new Size(w, h);

        string[] t = { first, second };
        int w0 = w / 2, w1 = w - w0;
        for (int i = 0; i < 2; i++)
        {
            int idx = i;
            rb[i] = new RadioButton
            {
                Text = t[i],
                Appearance = Appearance.Button,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Theme.Body,
                BackColor = Theme.Seg,
                ForeColor = Theme.Text,
                Cursor = Cursors.Hand,
                TabStop = false,
                Size = new Size(i == 0 ? w0 : w1, h)
            };
            rb[i].FlatAppearance.BorderSize = 0;
            rb[i].FlatAppearance.CheckedBackColor = Theme.Accent;
            rb[i].FlatAppearance.MouseOverBackColor = Theme.Off;
            rb[i].FlatAppearance.MouseDownBackColor = Theme.Off;
            // Persian: first option on the right; English: first option on the left
            bool firstLeft = Loc.En;
            int bx = i == 0 ? (firstLeft ? 0 : w1) : (firstLeft ? w0 : 0);
            rb[i].Location = new Point(bx, 0);
            rb[i].CheckedChanged += (s, e) =>
            {
                rb[idx].ForeColor = rb[idx].Checked ? Color.White : Theme.Text;
                if (!updating && rb[idx].Checked) SelectedIndex = idx;
            };
            Controls.Add(rb[i]);
            Theme.Round(rb[i], 8);
        }
        updating = true;
        rb[0].Checked = true;
        rb[0].ForeColor = Color.White;
        updating = false;
        page.Controls.Add(this);
    }

    public int SelectedIndex
    {
        get { return sel; }
        set
        {
            if (sel == value) return;
            sel = value;
            updating = true;
            for (int i = 0; i < 2; i++)
            {
                rb[i].Checked = i == sel;
                rb[i].ForeColor = i == sel ? Color.White : Theme.Text;
            }
            updating = false;
            var h = SelectedChanged;
            if (h != null) h(this, EventArgs.Empty);
        }
    }
}

// Settings window: compact, minimal style. Header with tabs, white content, footer with actions.
class SettingsForm : Form
{
    const int W = 460;
    readonly Settings work;
    readonly Func<Settings, string> apply;
    readonly Action<Settings, int> live;

    readonly SegmentedTabs tabs = new SegmentedTabs(false);
    ChoiceBox segLang, segTheme;
    readonly Panel pageGen = new Panel();
    readonly Panel pageRules = new Panel();
    readonly Panel pageAbout = new Panel();

    const string RepoUrl = "https://github.com/zodiacc7/KeyboardFixer";
    readonly ToggleSwitch tStartup = new ToggleSwitch();
    readonly ToggleSwitch tDigits = new ToggleSwitch();
    readonly ToggleSwitch tSwitch = new ToggleSwitch();
    readonly ListView lv = new ListView();

    // mirror x for the Persian (right-to-left) layout
    static int X(int x, int w) { return Loc.En ? x : W - x - w; }

    public SettingsForm(Settings current, Func<Settings, string> apply, Action<Settings, int> live, int page)
    {
        work = current.Clone();
        this.apply = apply;
        this.live = live;

        Text = Loc.S("title");
        ClientSize = new Size(W, 444);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        Font = Theme.Body;
        RightToLeft = Loc.En ? RightToLeft.No : RightToLeft.Yes;

        // header: icon + title, then the tab switcher
        var header = new Panel { Location = new Point(0, 0), Size = new Size(W, 92), BackColor = Theme.Header };
        var icon = new Panel { Location = new Point(X(24, 28), 14), Size = new Size(28, 28), BackColor = Theme.Header };
        icon.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(Theme.Accent))
                g.FillPath(br, Theme.Rounded(new Rectangle(0, 0, 27, 27), 7));
            TextRenderer.DrawText(g, "K", Theme.Bold, new Rectangle(0, 0, 28, 28), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        header.Controls.Add(icon);
        header.Controls.Add(Theme.MakeLabel(Loc.S("title_short"), X(62, 320), 12, 320, 32, Theme.Title, Theme.Text));

        tabs.Items = new[] { Loc.S("tab_general"), Loc.S("tab_rules"), Loc.S("tab_about") };
        tabs.Location = new Point(X(20, 420), 52);
        tabs.Size = new Size(420, 30);
        tabs.SelectedChanged += (s, e) => SelectPage(tabs.SelectedIndex);
        header.Controls.Add(tabs);
        Controls.Add(header);

        foreach (var p in new[] { pageGen, pageRules, pageAbout })
        {
            p.Location = new Point(0, 92);
            p.Size = new Size(W, 300);
            p.BackColor = Theme.Card;
            Controls.Add(p);
        }
        BuildGeneral();
        BuildRules();
        BuildAbout();

        // footer
        var footer = new Panel { Location = new Point(0, 392), Size = new Size(W, 52), BackColor = Theme.Card };
        footer.Controls.Add(new Panel { Location = new Point(0, 0), Size = new Size(W, 1), BackColor = Theme.Border });
        var bSave = Theme.MakeButton(Loc.S("save"), true, 110);
        bSave.Location = new Point(X(24, 110), 9);
        var bCancel = Theme.MakeButton(Loc.S("cancel"), false, 90);
        bCancel.Location = new Point(X(146, 90), 9);
        footer.Controls.Add(bSave);
        footer.Controls.Add(bCancel);
        Controls.Add(footer);
        CancelButton = bCancel;
        EnterSaves(bSave);
        bSave.Click += (s, e) => Save();
        bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        LoadValues();
        RefreshList();
        SelectPage(page);
        segLang.SelectedChanged += (s, e) => Live();
        segTheme.SelectedChanged += (s, e) => Live();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBar();
    }

    // Colors the window's title bar to match the theme (Windows 10/11, ignored where unsupported).
    void ApplyTitleBar()
    {
        try
        {
            int dark = Theme.Dark ? 1 : 0;
            Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            Native.DwmSetWindowAttribute(Handle, 19, ref dark, 4);
            int caption = ColorTranslator.ToWin32(Theme.Bg);
            Native.DwmSetWindowAttribute(Handle, 35, ref caption, 4);
            int text = ColorTranslator.ToWin32(Theme.Text);
            Native.DwmSetWindowAttribute(Handle, 36, ref text, 4);
        }
        catch { }
    }

    // Enter runs the Save button (without the default-button outline). Not while the list or shortcut box has focus.
    void EnterSaves(Button save)
    {
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            if (ActiveControl is ListView || ActiveControl is HotkeyBox) return;
            e.SuppressKeyPress = true;
            save.PerformClick();
        };
    }

    void SyncWork()
    {
        work.Digits = tDigits.Checked;
        work.SwitchLayout = tSwitch.Checked;
        work.Startup = tStartup.Checked;
        work.English = segLang.SelectedIndex == 1;
        work.Dark = segTheme.SelectedIndex == 1;
    }

    // language or theme changed: apply everywhere right away and reopen this window with the same state
    void Live()
    {
        SyncWork();
        live(work.Clone(), tabs.SelectedIndex);
    }

    void SelectPage(int i)
    {
        tabs.SelectedIndex = i;
        pageGen.Visible = i == 0;
        pageRules.Visible = i == 1;
        pageAbout.Visible = i == 2;
    }

    // About page: name, version, description, author and the project link.
    void BuildAbout()
    {
        pageAbout.Controls.Add(Theme.MakeLabel(Loc.S("tab_about"), X(24, 412), 10, 412, 24, Theme.Bold, Theme.Text));

        var icon = new Panel { Location = new Point(X(24, 48), 34), Size = new Size(48, 48), BackColor = Theme.Card };
        icon.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(Theme.Accent))
                g.FillPath(br, Theme.Rounded(new Rectangle(0, 0, 47, 47), 10));
            TextRenderer.DrawText(g, "K", Theme.Title, new Rectangle(0, 0, 48, 48), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        pageAbout.Controls.Add(icon);

        pageAbout.Controls.Add(Theme.MakeLabel("KeyboardFixer", X(84, 300), 42, 300, 30, Theme.Title, Theme.Text));
        pageAbout.Controls.Add(Theme.MakeLabel(Loc.S("about_version") + AppVersion(), X(84, 300), 76, 300, 20, Theme.Small, Theme.Muted));

        pageAbout.Controls.Add(new Panel { Location = new Point(X(24, 412), 108), Size = new Size(412, 1), BackColor = Theme.Border });
        pageAbout.Controls.Add(Theme.MakeLabel(Loc.S("about_desc"), X(24, 412), 122, 412, 78, Theme.Body, Theme.Text));

        pageAbout.Controls.Add(Theme.MakeLabel(Loc.S("about_author") + Loc.S("about_author_name"), X(24, 412), 212, 412, 20, Theme.Small, Theme.Muted));

        pageAbout.Controls.Add(new Panel { Location = new Point(X(24, 412), 242), Size = new Size(412, 1), BackColor = Theme.Border });
        pageAbout.Controls.Add(Theme.MakeLabel(Loc.S("about_repo"), X(24, 412), 252, 412, 20, Theme.Small, Theme.Muted));
        var lnk = Theme.MakeLabel(RepoUrl, X(24, 412), 274, 412, 20, Theme.Small, Theme.Accent);
        lnk.Cursor = Cursors.Hand;
        lnk.Click += (s, e) => { try { System.Diagnostics.Process.Start(RepoUrl); } catch { } };
        pageAbout.Controls.Add(lnk);
    }

    static string AppVersion()
    {
        try
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v != null ? v.ToString(3) : "1.0.0";
        }
        catch { return "1.0.0"; }
    }

    // one row: a control on the row, with a separator line under it
    void AddRow(Panel page, int y, Control c)
    {
        c.Location = new Point(X(24, 412), y);
        c.Size = new Size(412, 30);
        page.Controls.Add(c);
        page.Controls.Add(new Panel { Location = new Point(X(24, 412), y + 36), Size = new Size(412, 1), BackColor = Theme.Border });
    }

    void AddLabelRow(Panel page, int y, string text)
    {
        // narrow label with a solid background, so it never covers the control on the right
        var lbl = Theme.MakeLabel(text, X(24, 200), y + 4, 200, 22, Theme.Body, Theme.Text);
        lbl.BackColor = Theme.Card;
        page.Controls.Add(lbl);
        page.Controls.Add(new Panel { Location = new Point(X(24, 412), y + 36), Size = new Size(412, 1), BackColor = Theme.Border });
    }

    void BuildGeneral()
    {
        pageGen.Controls.Add(Theme.MakeLabel(Loc.S("group_general"), X(24, 412), 10, 412, 24, Theme.Bold, Theme.Text));

        tStartup.Text = Loc.S("startup");
        tDigits.Text = Loc.S("digits");
        tSwitch.Text = Loc.S("switch");
        AddRow(pageGen, 38, tStartup);
        AddRow(pageGen, 78, tDigits);
        AddRow(pageGen, 118, tSwitch);

        AddLabelRow(pageGen, 158, Loc.S("lang"));
        segLang = new ChoiceBox(pageGen, X(262, 174), 158, 174, 28, "فارسی", "English");

        AddLabelRow(pageGen, 198, Loc.S("theme"));
        segTheme = new ChoiceBox(pageGen, X(262, 174), 198, 174, 28, Loc.S("theme_light"), Loc.S("theme_dark"));

        pageGen.Controls.Add(Theme.MakeLabel(Loc.S("note_general"), X(24, 412), 244, 412, 44, Theme.Small, Theme.Muted));
    }

    void BuildRules()
    {
        pageRules.Controls.Add(Theme.MakeLabel(Loc.S("rules_heading"), X(24, 412), 10, 412, 24, Theme.Bold, Theme.Text));

        lv.Location = new Point(X(24, 412), 40);
        lv.Size = new Size(412, 176);
        lv.View = View.Details;
        lv.FullRowSelect = true;
        lv.MultiSelect = false;
        lv.HideSelection = false;
        lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        lv.BorderStyle = BorderStyle.None;
        lv.Font = Theme.Body;
        lv.BackColor = Theme.Card;
        lv.ForeColor = Theme.Text;
        lv.OwnerDraw = true;
        lv.Columns.Add(Loc.S("col_hotkey"), 140);
        lv.Columns.Add(Loc.S("col_type"), 190);
        lv.Columns.Add(Loc.S("col_status"), 82);
        lv.DrawColumnHeader += (s, e) =>
        {
            using (var br = new SolidBrush(Theme.Card)) e.Graphics.FillRectangle(br, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.Small, Rectangle.Inflate(e.Bounds, -8, 0), Theme.Muted, AlignFlags());
            using (var pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        };
        lv.DrawItem += (s, e) => e.DrawBackground();
        lv.DrawSubItem += (s, e) =>
        {
            Color bg = e.Item.Selected ? Theme.Sel : Theme.Card;
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
            Color fg = e.Item.ForeColor.IsEmpty ? Theme.Text : e.Item.ForeColor;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, lv.Font, Rectangle.Inflate(e.Bounds, -8, 0), fg,
                AlignFlags() | TextFormatFlags.EndEllipsis);
        };
        lv.DoubleClick += (s, e) => EditSelected();
        pageRules.Controls.Add(lv);

        var bAdd = Theme.MakeButton(Loc.S("add"), false, 124);
        bAdd.Location = new Point(X(24, 124), 226);
        var bEdit = Theme.MakeButton(Loc.S("edit"), false, 124);
        bEdit.Location = new Point(X(156, 124), 226);
        var bDel = Theme.MakeButton(Loc.S("delete"), false, 124);
        bDel.Location = new Point(X(288, 124), 226);
        bAdd.Click += (s, e) => AddRule();
        bEdit.Click += (s, e) => EditSelected();
        bDel.Click += (s, e) => DeleteSelected();
        pageRules.Controls.Add(bAdd);
        pageRules.Controls.Add(bEdit);
        pageRules.Controls.Add(bDel);

        pageRules.Controls.Add(Theme.MakeLabel(Loc.S("rules_hint"), X(24, 412), 266, 412, 30, Theme.Small, Theme.Muted));
    }

    static TextFormatFlags AlignFlags()
    {
        return Loc.En
            ? TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine
            : TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.RightToLeft | TextFormatFlags.SingleLine;
    }

    void LoadValues()
    {
        tStartup.Checked = work.Startup;
        tDigits.Checked = work.Digits;
        tSwitch.Checked = work.SwitchLayout;
        segLang.SelectedIndex = work.English ? 1 : 0;
        segTheme.SelectedIndex = work.Dark ? 1 : 0;
    }

    void RefreshList()
    {
        lv.BeginUpdate();
        lv.Items.Clear();
        foreach (var r in work.Rules)
        {
            var item = new ListViewItem(new[] { Hotkeys.Display(r.Hotkey), r.Describe(), Loc.S(r.Enabled ? "status_on" : "status_off") });
            item.Tag = r;
            if (!r.Enabled) item.ForeColor = Theme.Muted;
            lv.Items.Add(item);
        }
        lv.EndUpdate();
    }

    void AddRule()
    {
        using (var dlg = new RuleDialog(null))
        {
            if (dlg.ShowDialog(this) == DialogResult.OK) work.Rules.Add(dlg.Result);
        }
        RefreshList();
    }

    void EditSelected()
    {
        if (lv.SelectedItems.Count == 0) return;
        var old = (Rule)lv.SelectedItems[0].Tag;
        using (var dlg = new RuleDialog(old))
        {
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                int idx = work.Rules.IndexOf(old);
                if (idx >= 0) work.Rules[idx] = dlg.Result;
            }
        }
        RefreshList();
    }

    void DeleteSelected()
    {
        if (lv.SelectedItems.Count == 0) return;
        var r = (Rule)lv.SelectedItems[0].Tag;
        if (MessageBox.Show(this, Loc.S("delete_confirm"), "KeyboardFixer", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        work.Rules.Remove(r);
        RefreshList();
    }

    void Save()
    {
        SyncWork();
        string failed = apply(work);
        if (!string.IsNullOrEmpty(failed))
            MessageBox.Show(this, Loc.S("failed") + "\n" + failed, "KeyboardFixer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        DialogResult = DialogResult.OK;
        Close();
    }
}

// Add / edit one shortcut. Same look as the settings window: header, white body, footer.
class RuleDialog : Form
{
    const int W = 420;
    readonly ChoiceBox mode;
    readonly ComboBox cmbA = new ComboBox();
    readonly ComboBox cmbB = new ComboBox();
    readonly Label lblA = new Label();
    readonly Label lblB = new Label();
    readonly HotkeyBox hk = new HotkeyBox();
    readonly ToggleSwitch tEnabled = new ToggleSwitch();

    public Rule Result;

    // mirror x for the Persian (right-to-left) layout
    static int X(int x, int w) { return Loc.En ? x : W - x - w; }

    public RuleDialog(Rule existing)
    {
        Text = Loc.S(existing == null ? "dlg_new" : "dlg_edit");
        ClientSize = new Size(W, 444);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Card;
        Font = Theme.Body;
        RightToLeft = Loc.En ? RightToLeft.No : RightToLeft.Yes;

        // header
        var header = new Panel { Location = new Point(0, 0), Size = new Size(W, 64), BackColor = Theme.Header };
        var icon = new Panel { Location = new Point(X(24, 28), 18), Size = new Size(28, 28), BackColor = Theme.Header };
        icon.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var br = new SolidBrush(Theme.Accent))
                g.FillPath(br, Theme.Rounded(new Rectangle(0, 0, 27, 27), 7));
            TextRenderer.DrawText(g, "K", Theme.Bold, new Rectangle(0, 0, 28, 28), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        header.Controls.Add(icon);
        header.Controls.Add(Theme.MakeLabel(Text, X(62, 320), 16, 320, 32, Theme.Title, Theme.Text));
        Controls.Add(header);

        // conversion type
        Controls.Add(Theme.MakeLabel(Loc.S("mode"), X(24, 372), 78, 372, 20, Theme.Small, Theme.Muted));
        mode = new ChoiceBox(this, X(24, 372), 98, 372, 30, Loc.S("mode_pair_short"), Loc.S("mode_one_short"));
        mode.SelectedChanged += (s, e) => UpdateMode();

        // languages
        Controls.Add(lblA);
        StyleLabel(lblA, X(24, 372), 142);
        StyleCombo(cmbA, X(24, 372), 164);
        Controls.Add(lblB);
        StyleLabel(lblB, X(24, 372), 202);
        lblB.Text = Loc.S("lang2");
        StyleCombo(cmbB, X(24, 372), 224);

        // shortcut
        Controls.Add(Theme.MakeLabel(Loc.S("hotkey"), X(24, 372), 262, 372, 20, Theme.Small, Theme.Muted));
        hk.Location = new Point(X(24, 240), 282);
        hk.Size = new Size(240, 30);
        hk.BackColor = Theme.Bg;
        hk.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(hk);
        Controls.Add(Theme.MakeLabel(Loc.S("hotkey_hint"), X(24, 372), 318, 372, 20, Theme.Small, Theme.Muted));

        tEnabled.Text = Loc.S("enabled");
        tEnabled.Location = new Point(X(24, 372), 350);
        tEnabled.Size = new Size(372, 30);
        Controls.Add(tEnabled);

        // footer, same as the settings window
        var footer = new Panel { Location = new Point(0, 392), Size = new Size(W, 52), BackColor = Theme.Card };
        footer.Controls.Add(new Panel { Location = new Point(0, 0), Size = new Size(W, 1), BackColor = Theme.Border });
        var bOk = Theme.MakeButton(Loc.S("save"), true, 110);
        bOk.Location = new Point(X(24, 110), 9);
        var bCancel = Theme.MakeButton(Loc.S("cancel"), false, 90);
        bCancel.Location = new Point(X(146, 90), 9);
        footer.Controls.Add(bOk);
        footer.Controls.Add(bCancel);
        Controls.Add(footer);
        CancelButton = bCancel;
        EnterSaves(bOk);
        bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        bOk.Click += (s, e) => Ok();

        if (existing != null)
        {
            mode.SelectedIndex = existing.Pair ? 0 : 1;
            SelectLayout(cmbA, existing.A);
            SelectLayout(cmbB, existing.B);
            hk.SetValue(existing.Hotkey);
            tEnabled.Checked = existing.Enabled;
        }
        else
        {
            mode.SelectedIndex = 0;
            var fa = Layouts.Installed.FirstOrDefault(l => l.IsPersian);
            var en = Layouts.Installed.FirstOrDefault(l => (l.LangId & 0x3FF) == 0x09);
            if (fa != null) cmbA.SelectedItem = fa;
            if (en != null) cmbB.SelectedItem = en;
            tEnabled.Checked = true;
        }
        UpdateMode();
    }

    void StyleLabel(Label lbl, int x, int y)
    {
        lbl.Location = new Point(x, y);
        lbl.Size = new Size(372, 20);
        lbl.Font = Theme.Small;
        lbl.ForeColor = Theme.Muted;
        lbl.BackColor = Color.Transparent;
    }

    void StyleCombo(ComboBox cmb, int x, int y)
    {
        cmb.Location = new Point(x, y);
        cmb.Size = new Size(372, 28);
        cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        cmb.FlatStyle = FlatStyle.Flat;
        cmb.BackColor = Theme.Bg;
        cmb.ForeColor = Theme.Text;
        cmb.DisplayMember = "Name";
        cmb.Items.AddRange(Layouts.Installed.Cast<object>().ToArray());
        Controls.Add(cmb);
    }

    static void SelectLayout(ComboBox cmb, string id)
    {
        var l = Layouts.Find(id);
        if (l != null) cmb.SelectedItem = l;
    }

    void UpdateMode()
    {
        bool pair = mode.SelectedIndex == 0;
        lblA.Text = Loc.S(pair ? "lang1" : "target");
        lblB.Visible = pair;
        cmbB.Visible = pair;
    }

    // Enter runs the Save button (without the default-button outline). Not while the list or shortcut box has focus.
    void EnterSaves(Button save)
    {
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            if (ActiveControl is ListView || ActiveControl is HotkeyBox) return;
            e.SuppressKeyPress = true;
            save.PerformClick();
        };
    }

    void Ok()
    {
        bool pair = mode.SelectedIndex == 0;
        var a = cmbA.SelectedItem as Layout;
        var b = cmbB.SelectedItem as Layout;
        if (a == null || (pair && b == null))
        {
            MessageBox.Show(this, Loc.S("err_lang"), "KeyboardFixer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (pair && a == b)
        {
            MessageBox.Show(this, Loc.S("err_same"), "KeyboardFixer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        uint m, v;
        if (string.IsNullOrEmpty(hk.Value) || !Hotkeys.TryParse(hk.Value, out m, out v))
        {
            MessageBox.Show(this, Loc.S("err_hotkey"), "KeyboardFixer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Result = new Rule
        {
            Pair = pair,
            A = a.Id,
            B = pair ? b.Id : "",
            Hotkey = hk.Value,
            Enabled = tEnabled.Checked
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
