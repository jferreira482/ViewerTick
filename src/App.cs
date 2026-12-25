// ViewerTick - GPL-3.0. The window. Texts, colours and the LED letters come from src/shared/look.js, built into the program.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("ViewerTick")]
[assembly: AssemblyProduct("ViewerTick")]
[assembly: AssemblyVersion("0.9.3.0")]
[assembly: AssemblyInformationalVersion("0.9.3-beta")]

/// <summary>The look in one place: reads the JSON part of look.js.</summary>
static class Look {
    // Fields are filled in the order they are written: the data first, then the colours that use it
    static readonly Dictionary<string, object> data = Read(), colors = Part("colors"), texts = Part("texts"), led = Part("led");
    static Dictionary<string, object> Read() {
        var s = Server.Resource("look.js");
        int a = s.IndexOf("window.VT_LOOK = ") + 17, b = s.IndexOf("// ---- end of data ----");
        return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(s.Substring(a, b - a).Trim().TrimEnd(';'));
    }
    static Dictionary<string, object> Part(string k) { return (Dictionary<string, object>)data[k]; }
    public static Color C(string k) { return ColorTranslator.FromHtml((string)colors[k]); }
    public static string L(string k) { object v; if (!texts.TryGetValue(k, out v)) return k; var l = (IList)v; return (string)l[Lang.Pt ? 1 : 0]; }
    public static string Glyph(char c) { object v; return led.TryGetValue(c.ToString(), out v) ? (string)v : null; }
    public static readonly Color Back = C("back"), Card = C("card"), Field = C("field"), Line = C("line"), Edge = C("edge"), Ink = C("ink"), Soft = C("soft"), Dim = C("dim"),
        Tally = C("tally"), Amber = C("amber"), Bad = C("bad"), Blue = C("blue"), Ok = C("ok");
    public static GraphicsPath Round(RectangleF r, float d) {
        var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    /// <summary>Draws text in 5 x 7 LED dots, centred in the box. Unlit dots are faint, like the clock.</summary>
    public static void Led(Graphics g, string text, RectangleF box, Color lit) {
        var cols = 0; foreach (var c in text) { if (Glyph(c == '–' ? '-' : c) != null) cols += 6; else if (char.IsWhiteSpace(c) || c == '.' || c == ',') cols += 2; }
        cols = Math.Max(1, cols - 1);
        float u = Math.Min(box.Height / 7f, box.Width / cols), x = box.X + (box.Width - cols * u) / 2, y = box.Y + (box.Height - 7 * u) / 2, r = u * .92f;
        using (var on = new SolidBrush(lit)) using (var off = new SolidBrush(Color.FromArgb(14, 255, 255, 255))) {
            foreach (var c0 in text) {
                var c = c0 == '–' ? '-' : c0; var gl = Glyph(c);
                if (gl == null) { if (char.IsWhiteSpace(c) || c == '.' || c == ',') x += 2 * u; continue; }
                for (int i = 0; i < 35; i++) g.FillEllipse(gl[i] == '1' ? on : off, x + (i % 5) * u + (u - r) / 2, y + (i / 5) * u + (u - r) / 2, r, r);
                x += 6 * u;
            }
        }
    }
}

/// <summary>Flat button whose disabled text stays readable on a dark window.</summary>
class Btn : Button {
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if (Enabled) return;
        using (var b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(115, 122, 138), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>The screen at the top: an "on air" frame in the colour of the state, the state, the number in LED dots and the last message.</summary>
class Hero : Control {
    public string State = "idle", Pill = "", Number = "–", Info = "", Status = ""; public bool Bad;
    public Hero() { DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true); }
    Color Frame { get { return State == "live" ? Look.Tally : State == "wait" || State == "nocount" ? Look.Amber : State == "error" ? Look.Bad : Look.Edge; } }
    float S(float v) { return v * DeviceDpi / 96f; }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Look.Back);
        var r = new RectangleF(S(3), S(3), Width - S(7), Height - S(7));
        using (var glow = new Pen(Color.FromArgb(50, Frame), S(6))) using (var p = Look.Round(r, S(18))) g.DrawPath(glow, p);
        using (var b = new SolidBrush(Look.Card)) using (var pen = new Pen(Frame, S(2))) using (var p = Look.Round(r, S(18))) { g.FillPath(b, p); g.DrawPath(pen, p); }
        // the state
        using (var f = new Font("Consolas", 9f, FontStyle.Bold)) {
            var t = Pill.ToUpper(CultureInfo.CurrentCulture); var sz = TextRenderer.MeasureText(t, f);
            float w = sz.Width + S(34), x = (Width - w) / 2, y = S(14);
            using (var b = new SolidBrush(Color.FromArgb(255, Frame.R / 4, Frame.G / 4, Frame.B / 4))) using (var p = Look.Round(new RectangleF(x, y, w, S(24)), S(6))) g.FillPath(b, p);
            using (var b = new SolidBrush(Frame)) g.FillEllipse(b, x + S(10), y + S(7), S(10), S(10));
            TextRenderer.DrawText(g, t, f, new Point((int)(x + S(26)), (int)(y + S(12) - sz.Height / 2f)), Color.White);
        }
        // the number
        var screen = new RectangleF(S(14), S(46), Width - S(28), S(86));
        using (var b = new SolidBrush(Color.Black)) using (var p = Look.Round(screen, S(10))) g.FillPath(b, p);
        var lit = State == "live" && Number.IndexOfAny("0123456789".ToCharArray()) >= 0 ? Color.White : Look.Dim;
        Look.Led(g, Number, new RectangleF(screen.X + S(10), screen.Y + S(12), screen.Width - S(20), screen.Height - S(24)), lit);
        // the title and the message
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        int ty = (int)S(138);
        if (State != "error") { TextRenderer.DrawText(g, Info, Font, new Rectangle((int)S(14), ty, Width - (int)S(28), (int)S(22)), Look.Soft, flags); ty += (int)S(22); }
        if (Status != "" && !(State == "live" && !Bad))
            using (var f = new Font(Font.FontFamily, Bad ? 10f : 9f, Bad ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Status, f, new Rectangle((int)S(14), ty, Width - (int)S(28), Height - ty - (int)S(8)), Bad ? Look.Bad : Look.Soft, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }
}

/// <summary>A step number that turns into a green tick once the step is filled in.</summary>
class Step : Control {
    public int N; bool done; public bool Done { get { return done; } set { done = value; Invalidate(); } }
    public Step() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Parent.BackColor);
        var r = new RectangleF(1, 1, Width - 3, Height - 3);
        using (var p = Look.Round(r, Height / 3f)) {
            if (done) using (var b = new SolidBrush(Look.Ok)) g.FillPath(b, p);
            else using (var pen = new Pen(Color.FromArgb(74, 80, 96), 1)) g.DrawPath(pen, p);
        }
        using (var f = new Font("Consolas", 9f, FontStyle.Bold))
            TextRenderer.DrawText(g, done ? "✓" : N.ToString(), f, ClientRectangle, done ? Color.FromArgb(3, 36, 15) : Look.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>The corner of the picture, chosen by clicking one of four squares.</summary>
class Corners : Control {
    static readonly string[] All = { "tl", "tr", "bl", "br" };
    string value = "tl"; public event EventHandler Changed;
    public string Value { get { return value; } set { this.value = Array.IndexOf(All, value) < 0 ? "tl" : value; Invalidate(); } }
    public Corners() { DoubleBuffered = true; Cursor = Cursors.Hand; }
    protected override void OnMouseClick(MouseEventArgs e) { Value = All[(e.Y > Height / 2 ? 2 : 0) + (e.X > Width / 2 ? 1 : 0)]; if (Changed != null) Changed(this, EventArgs.Empty); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) {
        int i = Array.IndexOf(All, value), n = e.KeyCode == Keys.Left ? i & 2 : e.KeyCode == Keys.Right ? i | 1 : e.KeyCode == Keys.Up ? i & 1 : e.KeyCode == Keys.Down ? i | 2 : i;
        if (n != i) { Value = All[n]; if (Changed != null) Changed(this, EventArgs.Empty); }
    }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Look.Back);
        var r = new RectangleF(1, 1, Width - 3, Height - 3);
        using (var b = new SolidBrush(Color.Black)) using (var pen = new Pen(Focused ? Look.Blue : Look.Edge, Focused ? 2 : 1)) using (var p = Look.Round(r, 10)) { g.FillPath(b, p); g.DrawPath(pen, p); }
        float gap = 5, w = (Width - 3 * gap) / 2f, h = (Height - 3 * gap) / 2f;
        for (int i = 0; i < 4; i++)
            using (var b = new SolidBrush(All[i] == value ? Look.Tally : Color.FromArgb(42, 46, 57))) using (var p = Look.Round(new RectangleF(gap + (i % 2) * (w + gap), gap + (i / 2) * (h + gap), w, h), 4)) g.FillPath(b, p);
    }
}

class App : Form {
    const string Home = "https://github.com/jferreira482/ViewerTick", Coffee = "https://ko-fi.com/Q8B72CLMP4";
    readonly Core core = new Core();
    readonly Server server = new Server();
    readonly Timer timer = new Timer();
    readonly List<Action> texts = new List<Action>();
    string folder; bool running, busy, onClock, accepted, portTaken; DateTime lastRead;
    Hero hero; Label summary; Panel setup, desk; Step s1, s2, s3; TextBox channel, key, clock; CheckBox only; ComboBox size; Corners corners; Btn find, test, go, lang; LinkLabel keyHelp;
    static readonly string[] Sizes = { "s", "m", "l" };

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

    [STAThread] static void Main(string[] a) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Lang.Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
        var app = new App(a);
        if (app.accepted || app.AskConsent()) Application.Run(app);
    }
    static string L(string k) { return Look.L(k); }
    int S(int v) { return (int)Math.Round(v * DeviceDpi / 96.0); }
    void Say(Control c, string k) { Action f = () => c.Text = L(k); texts.Add(f); f(); }
    Label Cap(Control parent, string k, int x, int y, Color c, Font f) { var l = new Label { ForeColor = c, AutoSize = true, Location = new Point(S(x), S(y)), BackColor = parent.BackColor }; if (f != null) l.Font = f; Say(l, k); parent.Controls.Add(l); return l; }
    TextBox Box(Control parent, int x, int y, int w, string hint) {
        var t = new TextBox { BackColor = Look.Field, ForeColor = Look.Ink, BorderStyle = BorderStyle.FixedSingle, Location = new Point(S(x), S(y)), Width = S(w) };
        parent.Controls.Add(t); texts.Add(() => { if (t.IsHandleCreated) SendMessage(t.Handle, 0x1501, (IntPtr)1, L(hint)); }); t.HandleCreated += (s, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, L(hint)); // grey example while empty
        return t;
    }
    Btn Make(Control parent, string k, int x, int y, int w, int h, Color c) {
        var b = new Btn { FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Location = new Point(S(x), S(y)), Size = new Size(S(w), S(h)), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = c == Look.Field ? 1 : 0; b.FlatAppearance.BorderColor = Look.Line; Say(b, k); parent.Controls.Add(b); return b;
    }
    LinkLabel Link(Control parent, string k, string url, Point at) {
        var l = new LinkLabel { AutoSize = true, Location = at, LinkColor = Look.Blue, ActiveLinkColor = Look.Ink, Font = new Font("Segoe UI", 9f), BackColor = parent.BackColor };
        Say(l, k); l.LinkClicked += (s, e) => { try { Process.Start(url); } catch { } }; parent.Controls.Add(l); return l;
    }
    Step StepAt(Control parent, int n, int x, int y) { var s = new Step { N = n, Location = new Point(S(x), S(y)), Size = new Size(S(22), S(22)) }; parent.Controls.Add(s); return s; }

    App(string[] a) {
        folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ViewerTick");
        for (int i = 0; i + 1 < a.Length; i++) { // for tests
            if (a[i] == "--folder") folder = a[i + 1];
            if (a[i] == "--api") core.Api = a[i + 1];
            if (a[i] == "--port") Server.Port = int.Parse(a[i + 1]);
            if (a[i] == "--lang") Lang.Pt = a[i + 1] == "pt";
        }
        Text = "ViewerTick"; BackColor = Look.Back; ForeColor = Look.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(460), S(690));
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        var mono = new Font("Consolas", 9f, FontStyle.Bold);

        var brand = new Label { Text = "V I E W E R T I C K", Font = mono, AutoSize = true, Location = new Point(S(22), S(18)) }; Controls.Add(brand);
        lang = Make(this, "lang", 350, 12, 86, 28, Look.Field); lang.Font = new Font("Segoe UI", 9f);
        hero = new Hero { Location = new Point(S(22), S(48)), Size = new Size(S(416), S(208)), Font = new Font("Segoe UI", 10f) }; Controls.Add(hero);
        go = Make(this, "start", 24, 266, 412, 48, Look.Tally); go.Font = new Font("Segoe UI Semibold", 12f); texts.Add(() => go.Text = running ? L("stop") : L("start"));
        summary = new Label { ForeColor = Look.Soft, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, UseMnemonic = false, Location = new Point(S(24), S(322)), Size = new Size(S(412), S(24)), Visible = false }; Controls.Add(summary);

        // Setup, in three steps
        setup = new Panel { BackColor = Look.Card, Location = new Point(S(24), S(324)), Size = new Size(S(412), S(220)) }; Controls.Add(setup);
        s1 = StepAt(setup, 1, 12, 12); Cap(setup, "stepKey", 40, 12, Look.Soft, null);
        keyHelp = Link(setup, "keyHelp", Home + "#youtube-key", new Point(S(200), S(13)));
        key = Box(setup, 12, 38, 388, "keyHint"); key.UseSystemPasswordChar = true;
        s2 = StepAt(setup, 2, 12, 76); Cap(setup, "stepChannel", 40, 76, Look.Soft, null);
        channel = Box(setup, 12, 102, 388, "channelHint");
        s3 = StepAt(setup, 3, 12, 140); Cap(setup, "stepClock", 40, 140, Look.Soft, null);
        clock = Box(setup, 12, 166, 186, "clockHint");
        find = Make(setup, "find", 206, 163, 94, 30, Look.Field); test = Make(setup, "test", 306, 163, 94, 30, Look.Field);
        only = new CheckBox { AutoSize = true, Location = new Point(S(12), S(196)), BackColor = Look.Card, Font = new Font("Segoe UI", 9f) }; Say(only, "only"); setup.Controls.Add(only);

        // The picture for OBS and vMix
        desk = new Panel { BackColor = Look.Back, Location = new Point(S(24), S(556)), Size = new Size(S(412), S(130)) }; Controls.Add(desk);
        Cap(desk, "pictureWin", 0, 0, Look.Soft, mono);
        size = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Look.Field, ForeColor = Look.Ink, Location = new Point(0, S(22)), Width = S(316) };
        Action sizes = () => { int i = Math.Max(0, size.SelectedIndex); size.Items.Clear(); size.Items.AddRange(new object[] { L("small"), L("medium"), L("large") }); size.SelectedIndex = i; size.AccessibleName = L("size"); };
        texts.Add(sizes); sizes();
        desk.Controls.Add(size);
        corners = new Corners { Location = new Point(S(326), S(20)), Size = new Size(S(86), S(32)), TabStop = true }; texts.Add(() => corners.AccessibleName = L("corner")); desk.Controls.Add(corners);
        var overlay = Make(desk, "copyPicture", 0, 60, 202, 34, Look.Field); var panel = Make(desk, "copyPanel", 210, 60, 202, 34, Look.Field);
        Link(desk, "privacy", Home + "/blob/main/PRIVACY.md", new Point(0, S(104)));
        Link(desk, "terms", "https://www.youtube.com/t/terms", new Point(S(90), S(104)));
        Link(desk, "releases", Home + "/releases", new Point(S(220), S(104)));
        Link(desk, "coffee", Coffee, new Point(S(320), S(104)));
        texts.Add(() => {
            channel.AccessibleName = L("stepChannel"); key.AccessibleName = L("stepKey"); clock.AccessibleName = L("stepClock");
            keyHelp.Left = setup.Width - S(12) - keyHelp.PreferredWidth;
        });

        size.SelectedIndex = 1; Load_();
        portTaken = !server.Start(); overlay.Enabled = panel.Enabled = !portTaken;
        size.SelectedIndexChanged += (s, e) => Place(); corners.Changed += (s, e) => Place(); Place();
        foreach (var t in new[] { key, channel, clock }) t.TextChanged += (s, e) => Steps();
        lang.Click += (s, e) => { Lang.Pt = !Lang.Pt; Retext(); };
        overlay.Click += (s, e) => Copy("overlay", L("copiedPictureWin"));
        panel.Click += (s, e) => Copy("panel", L("copiedPanel"));
        go.Click += async (s, e) => { if (running) await Stop(); else await Begin(); };
        test.Click += async (s, e) => await Try();
        find.Click += async (s, e) => await Search();
        timer.Tick += async (s, e) => await Round();
        bool closing = false;
        FormClosing += async (s, e) => {
            if (closing) return;
            e.Cancel = true; closing = true; Save(); timer.Stop(); running = false; server.Stop(); Hide();
            if (onClock) try { await Task.WhenAny(core.Clear(), Task.Delay(3000)); } catch { }
            Close();
        };
        Retext();
    }

    void Retext() {
        foreach (var f in texts) f();
        Lock_();
        if (running) { timer.Stop(); var again = Round(); GC.KeepAlive(again); return; } // refreshes every text at once
        Idle();
        if (portTaken) Tell(L("portTakenWin"), true);
        else Tell(L("fillIn"), false);
    }
    /// <summary>What the app is doing, next to the number: idle, wait, live, nocount, error or stopped.</summary>
    void State(string k, string pill) { hero.State = k; hero.Pill = pill; hero.Invalidate(); }
    void Number(string n, string info) { hero.Number = n; hero.Info = info; hero.Invalidate(); }
    void Idle() { Number("–", L("watching")); State("idle", L("stIdle")); }
    void Tell(string t, bool bad) { hero.Status = t; hero.Bad = bad; hero.Invalidate(); }
    void Steps() { s1.Done = key.Text.Trim().Length >= 30; s2.Done = channel.Text.Trim() != ""; s3.Done = clock.Text.Trim() != ""; }
    void Place() { if (size.SelectedIndex >= 0) server.Size = Sizes[size.SelectedIndex]; server.Corner = corners.Value; }
    void Take() { core.Channel = channel.Text.Trim(); core.Key = key.Text.Trim(); core.Clock = clock.Text.Trim(); }
    void Lock_() {
        channel.Enabled = key.Enabled = clock.Enabled = find.Enabled = test.Enabled = !running;
        go.Text = running ? L("stop") : L("start"); go.BackColor = running ? Look.Field : Look.Tally; go.FlatAppearance.BorderSize = running ? 1 : 0;
        // while live the setup folds away and the number has the room
        setup.Visible = !running; summary.Visible = running; desk.Top = running ? S(356) : S(556);
        summary.Text = L("summary") + (channel.Text.Trim() == "" ? "–" : channel.Text.Trim()) + (clock.Text.Trim() == "" ? "" : L("summaryClock") + clock.Text.Trim());
        Steps();
    }
    void Copy(string page, string done) { try { Clipboard.SetText(Server.Link(page)); Tell(done, false); } catch { Tell(L("notCopied") + Server.Link(page), true); } }

    async Task Try() {
        Take(); test.Enabled = false; server.Test("123", 60);
        try {
            if (core.Clock == "") Tell(L("testWin"), false);
            else { await core.Show("123", false); onClock = true; Tell(L("sentWin"), false); }
        } catch (Notice x) { Tell(x.Message, true); }
        test.Enabled = !running;
    }
    async Task Search() {
        find.Enabled = false; Tell(L("looking"), false);
        var l = await Core.Find(Core.Neighbours()); find.Enabled = !running;
        if (l.Count == 0) { Tell(L("notFound"), true); return; }
        clock.Text = l[0]; Tell(L("found") + string.Join(", ", l), false);
    }
    async Task Begin() {
        Take();
        if (core.Channel == "" || core.Key == "") { State("error", L("stError")); Tell(L("missing"), true); return; }
        Save(); core.Reset(); lastRead = DateTime.UtcNow; running = true; Lock_(); Tell(L("stConnecting"), false); State("wait", L("stConnecting")); await Round();
    }
    async Task Stop() { running = false; timer.Stop(); server.Set("", "stopped"); Lock_(); Idle(); Tell(L("stopped"), false); State("stopped", L("stStopped")); await Wipe(); }
    async Task Wipe() { if (!onClock) return; onClock = false; try { await core.Clear(); } catch { } }
    async Task ToClock(string t) { if (core.Clock == "") return; await core.Show(t, only.Checked); onClock = true; if (!running) await Wipe(); }

    async Task Round() {
        if (busy || !running) return;
        busy = true; timer.Stop(); int wait = 60;
        try {
            var r = await core.Read(); if (!running) return;
            lastRead = DateTime.UtcNow; var h = DateTime.Now.ToString("HH:mm");
            if (!r.Live) {
                server.Set("", "offline"); Number("–", L("notLive")); State("wait", L("stWaiting"));
                Tell(L("waitingChecked") + h + ".", false); await Wipe();
            } else {
                wait = 30; var title = r.Title == "" ? L("watching") : r.Title;
                if (r.Viewers == null) {
                    server.Set("", "nocount"); Number("--", title); State("nocount", L("stNoCount"));
                    Tell(L("liveNoCount"), false); await ToClock("--");
                } else {
                    server.Set(r.Viewers.Value.ToString(), "live"); Number(r.Viewers.Value.ToString("N0", CultureInfo.GetCultureInfo(Lang.Pt ? "pt-PT" : "en-US")), title); State("live", L("stLive") + h);
                    Tell(L("liveUpdated") + h + ".", false); await ToClock(Core.Short(r.Viewers.Value));
                }
            }
        } catch (Notice x) { if (running) { Tell(x.Message, true); State("error", L("stError")); } }
        catch (Exception x) { if (running) { Tell(L("error") + x.Message, true); State("error", L("stError")); } }
        finally {
            busy = false;
            if (running) {
                if (DateTime.UtcNow - lastRead > TimeSpan.FromMinutes(3)) { server.Set("", "nolink"); Number("–", L("watching")); State("error", L("stNoLink")); } // never leave an old number on air
                timer.Interval = wait * 1000; timer.Start();
            }
        }
    }

    /// <summary>YouTube requires users to agree to a privacy policy before they use the program.</summary>
    bool AskConsent() {
        using (var f = new Form { Text = "ViewerTick", BackColor = Look.Back, ForeColor = Look.Ink, Font = Font, AutoScaleMode = AutoScaleMode.None, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(S(480), S(336)), Icon = Icon }) {
            f.Controls.Add(new Label { Text = L("consentTitle"), Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(S(21), S(18)) });
            f.Controls.Add(new Label { Location = new Point(S(24), S(58)), Size = new Size(S(432), S(176)), Text = L("consent1") + "\n\n" + L("consent2") + "\n\n" + L("consent3") });
            Link(f, "privacyFull", Home + "/blob/main/PRIVACY.md", new Point(S(21), S(240)));
            Link(f, "terms", "https://www.youtube.com/t/terms", new Point(S(190), S(240)));
            Link(f, "google", "https://policies.google.com/privacy", new Point(S(320), S(240)));
            var ok = new Btn { Text = L("agree"), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Look.Tally, ForeColor = Color.White, Location = new Point(S(24), S(280)), Size = new Size(S(280), S(38)) }; ok.FlatAppearance.BorderSize = 0;
            var no = new Btn { Text = L("close"), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Look.Field, ForeColor = Color.White, Location = new Point(S(316), S(280)), Size = new Size(S(140), S(38)) }; no.FlatAppearance.BorderSize = 0;
            f.Controls.Add(ok); f.Controls.Add(no); f.CancelButton = no;
            accepted = f.ShowDialog() == DialogResult.OK;
        }
        if (accepted) Save(); else server.Stop();
        return accepted;
    }

    static readonly string[] CornerNames = { "tl", "tr", "bl", "br" };
    string SettingsFile { get { return Path.Combine(folder, "settings.json"); } }
    void Save() {
        try {
            Directory.CreateDirectory(folder); var k = key.Text.Trim();
            File.WriteAllText(SettingsFile, new JavaScriptSerializer().Serialize(new Dictionary<string, object> {
                { "accepted", accepted }, { "pt", Lang.Pt }, { "channel", channel.Text.Trim() }, { "clock", clock.Text.Trim() }, { "only", only.Checked }, { "size", size.SelectedIndex }, { "corner", Array.IndexOf(CornerNames, corners.Value) },
                { "key", k == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(k), null, DataProtectionScope.CurrentUser)) } }));
        } catch { }
    }
    void Load_() {
        try {
            if (!File.Exists(SettingsFile)) return;
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(SettingsFile));
            accepted = (bool)d["accepted"]; Lang.Pt = (bool)d["pt"]; channel.Text = (string)d["channel"]; clock.Text = (string)d["clock"]; only.Checked = (bool)d["only"];
            size.SelectedIndex = Math.Max(0, Math.Min(2, (int)d["size"])); corners.Value = CornerNames[Math.Max(0, Math.Min(3, (int)d["corner"]))];
            var k = (string)d["key"]; if (k != "") key.Text = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(k), null, DataProtectionScope.CurrentUser));
        } catch { }
    }
}
