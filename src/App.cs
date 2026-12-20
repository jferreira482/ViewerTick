// ViewerTick - GPL-3.0. The window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("ViewerTick")]
[assembly: AssemblyProduct("ViewerTick")]
[assembly: AssemblyVersion("0.9.3.0")]
[assembly: AssemblyInformationalVersion("0.9.3-beta")]

static class Look {
    public static readonly Color Back = Color.FromArgb(12, 13, 16), Field = Color.FromArgb(32, 35, 42), Ink = Color.FromArgb(240, 242, 246),
        Soft = Color.FromArgb(172, 179, 191), Red = Color.FromArgb(206, 32, 32), Bad = Color.FromArgb(255, 165, 155), Blue = Color.FromArgb(150, 185, 255);
}

/// <summary>Flat button whose disabled text stays readable on a dark window.</summary>
class Btn : Button {
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if (Enabled) return;
        using (var b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(128, 134, 146), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class App : Form {
    const string Home = "https://github.com/jferreira482/ViewerTick", Coffee = "https://ko-fi.com/Q8B72CLMP4";
    readonly Core core = new Core();
    readonly Server server = new Server();
    readonly Timer timer = new Timer();
    readonly List<Action> texts = new List<Action>();
    string folder; bool running, busy, onClock, accepted, portTaken; DateTime lastRead;
    Label num, info, status; TextBox channel, key, clock; CheckBox only; ComboBox size, corner; Btn find, test, go, lang;
    static readonly string[] Sizes = { "s", "m", "l" }, Corners = { "tl", "tr", "bl", "br" };

    [STAThread] static void Main(string[] a) {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Lang.Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
        var app = new App(a);
        if (app.accepted || app.AskConsent()) Application.Run(app);
    }
    static string T(string en, string pt) { return Lang.T(en, pt); }
    int S(int v) { return (int)Math.Round(v * DeviceDpi / 96.0); }
    void Say(Control c, string en, string pt) { Action f = () => c.Text = T(en, pt); texts.Add(f); f(); }
    Label Cap(string en, string pt, int y) { var l = new Label { ForeColor = Look.Soft, AutoSize = true, Location = new Point(S(21), S(y)) }; Say(l, en, pt); Controls.Add(l); return l; }
    TextBox Box(int y, int w) { var t = new TextBox { BackColor = Look.Field, ForeColor = Look.Ink, BorderStyle = BorderStyle.FixedSingle, Location = new Point(S(24), S(y)), Width = S(w) }; Controls.Add(t); return t; }
    Btn Make(string en, string pt, int x, int y, int w, int h, Color c) {
        var b = new Btn { FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Location = new Point(S(x), S(y)), Size = new Size(S(w), S(h)), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0; Say(b, en, pt); Controls.Add(b); return b;
    }
    ComboBox Pick(int x, int y, string[] en, string[] pt, string nameEn, string namePt) {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Look.Field, ForeColor = Look.Ink, Location = new Point(S(x), S(y)), Width = S(202) };
        Action f = () => { int i = Math.Max(0, c.SelectedIndex); c.Items.Clear(); c.Items.AddRange(Lang.Pt ? pt : en); c.SelectedIndex = i; c.AccessibleName = T(nameEn, namePt); };
        texts.Add(f); f(); Controls.Add(c); return c;
    }
    LinkLabel Link(Control parent, string en, string pt, string url, Point at) {
        var l = new LinkLabel { AutoSize = true, Location = at, LinkColor = Look.Blue, ActiveLinkColor = Look.Ink, Font = new Font("Segoe UI", 9f) };
        Say(l, en, pt); l.LinkClicked += (s, e) => { try { Process.Start(url); } catch { } }; parent.Controls.Add(l); return l;
    }

    App(string[] a) {
        folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ViewerTick");
        for (int i = 0; i + 1 < a.Length; i++) { // for tests
            if (a[i] == "--folder") folder = a[i + 1];
            if (a[i] == "--api") core.Api = a[i + 1];
            if (a[i] == "--port") Server.Port = int.Parse(a[i + 1]);
            if (a[i] == "--lang") Lang.Pt = a[i + 1] == "pt";
        }
        Text = "ViewerTick"; BackColor = Look.Back; ForeColor = Look.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(S(460), S(618));
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        lang = Make("Português", "English", 350, 12, 86, 28, Look.Field); lang.Font = new Font("Segoe UI", 9f);
        num = new Label { Text = "–", Font = new Font("Segoe UI Semibold", 48f), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, S(24)), Size = new Size(ClientSize.Width, S(84)) }; Controls.Add(num);
        info = new Label { ForeColor = Look.Soft, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true, UseMnemonic = false, Location = new Point(S(24), S(108)), Size = new Size(S(412), S(24)) }; Controls.Add(info);
        Cap("YouTube channel (@mychannel) or stream link", "Canal do YouTube (@omeucanal) ou link do direto", 144); channel = Box(166, 412);
        Cap("YouTube key", "Chave do YouTube", 202); key = Box(224, 412); key.UseSystemPasswordChar = true;
        Link(this, "How to get one, free", "Como criar uma, grátis", Home + "#youtube-key", new Point(S(150), S(204)));
        Cap("Clock IP address (optional)", "Endereço IP do relógio (opcional)", 260); clock = Box(282, 190);
        find = Make("Find", "Procurar", 224, 278, 96, 32, Look.Field); test = Make("Test", "Testar", 330, 278, 106, 32, Look.Field);
        only = new CheckBox { AutoSize = true, Location = new Point(S(24), S(320)) }; Say(only, "While live, the clock shows only this number", "Durante o direto, o relógio mostra só este número"); Controls.Add(only);
        Cap("Number in OBS, vMix and similar", "Número no OBS, no vMix e parecidos", 354);
        size = Pick(24, 378, new[] { "Small", "Medium", "Large" }, new[] { "Pequeno", "Médio", "Grande" }, "Size", "Tamanho");
        corner = Pick(234, 378, new[] { "Top left", "Top right", "Bottom left", "Bottom right" }, new[] { "Em cima, à esquerda", "Em cima, à direita", "Em baixo, à esquerda", "Em baixo, à direita" }, "Corner", "Canto");
        var overlay = Make("Copy link for the picture", "Copiar link para a imagem", 24, 414, 202, 34, Look.Field); var panel = Make("Copy link just for me", "Copiar link só para mim", 234, 414, 202, 34, Look.Field);
        go = Make("Start", "Começar", 24, 464, 412, 44, Look.Red); go.Font = new Font("Segoe UI Semibold", 12f); texts.Add(() => go.Text = running ? T("Stop", "Parar") : T("Start", "Começar"));
        status = new Label { ForeColor = Look.Soft, UseMnemonic = false, Location = new Point(S(21), S(516)), Size = new Size(S(418), S(62)) }; Controls.Add(status);
        var l1 = Link(this, "Privacy", "Privacidade", Home + "/blob/main/PRIVACY.md", new Point(S(21), S(588)));
        Link(this, "YouTube Terms", "Termos do YouTube", "https://www.youtube.com/t/terms", new Point(S(112), S(588)));
        Link(this, "New versions", "Versões novas", Home + "/releases", new Point(S(242), S(588)));
        Link(this, "Buy me a coffee", "Pagar um café", Coffee, new Point(S(342), S(588)));
        texts.Add(() => { channel.AccessibleName = T("Channel or stream link", "Canal ou link do direto"); key.AccessibleName = T("YouTube key", "Chave do YouTube"); clock.AccessibleName = T("Clock IP address", "Endereço IP do relógio"); });

        size.SelectedIndex = 1; Load_();
        portTaken = !server.Start(); overlay.Enabled = panel.Enabled = !portTaken;
        size.SelectedIndexChanged += (s, e) => Place(); corner.SelectedIndexChanged += (s, e) => Place(); Place();
        lang.Click += (s, e) => { Lang.Pt = !Lang.Pt; Retext(); };
        overlay.Click += (s, e) => Copy("overlay", T("Link copied. In OBS add a Browser source, in vMix a Web Browser input. Use the size of your video, for example 1920 x 1080.", "Link copiado. No OBS junte uma fonte Browser, no vMix um input Web Browser. Use o tamanho do seu vídeo, por exemplo 1920 x 1080."));
        panel.Click += (s, e) => Copy("panel", T("Link copied. In OBS use Docks, Custom Browser Docks. Only you see this number.", "Link copiado. No OBS use Docas, Docas de browser personalizadas. Só você vê este número."));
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
        if (running) { timer.Stop(); var again = Round(); return; } // refreshes every text at once
        Idle();
        if (portTaken) Tell(T("ViewerTick, or another program on the same port, is already open. Close it so OBS and vMix get the number from here.", "O ViewerTick, ou outro programa na mesma porta, já está aberto. Feche-o para o OBS e o vMix receberem o número daqui."), true);
        else Tell(T("Fill in the channel and the key, then press Start.", "Preencha o canal e a chave e carregue em Começar."), false);
    }
    void Idle() { num.Text = "–"; info.Text = T("people watching on YouTube", "pessoas a ver no YouTube"); }
    void Tell(string t, bool bad) { status.Text = t; status.ForeColor = bad ? Look.Bad : Look.Soft; }
    void Place() { if (size.SelectedIndex >= 0) server.Size = Sizes[size.SelectedIndex]; if (corner.SelectedIndex >= 0) server.Corner = Corners[corner.SelectedIndex]; }
    void Take() { core.Channel = channel.Text.Trim(); core.Key = key.Text.Trim(); core.Clock = clock.Text.Trim(); }
    void Lock_() { channel.Enabled = key.Enabled = clock.Enabled = find.Enabled = test.Enabled = !running; go.Text = running ? T("Stop", "Parar") : T("Start", "Começar"); go.BackColor = running ? Look.Field : Look.Red; }
    void Copy(string page, string done) { try { Clipboard.SetText(Server.Link(page)); Tell(done, false); } catch { Tell(T("Could not copy. The link is ", "Não consegui copiar. O link é ") + Server.Link(page), true); } }

    async Task Try() {
        Take(); test.Enabled = false; server.Test("123", 60);
        try {
            if (core.Clock == "") Tell(T("OBS and vMix show 123 for one minute.", "O OBS e o vMix mostram 123 durante um minuto."), false);
            else { await core.Show("123", false); onClock = true; Tell(T("Sent 123 to the clock, OBS and vMix.", "Enviei 123 para o relógio, o OBS e o vMix."), false); }
        } catch (Notice x) { Tell(x.Message, true); }
        test.Enabled = !running;
    }
    async Task Search() {
        find.Enabled = false; Tell(T("Looking for the clock on your network…", "A procurar o relógio na sua rede…"), false);
        var l = await Core.Find(Core.Neighbours()); find.Enabled = !running;
        if (l.Count == 0) { Tell(T("Clock not found. Type the IP address it shows when it starts.", "Não encontrei o relógio. Escreva o IP que ele mostra ao ligar."), true); return; }
        clock.Text = l[0]; Tell(T("Found: ", "Encontrei: ") + string.Join(", ", l), false);
    }
    async Task Begin() {
        Take();
        if (core.Channel == "" || core.Key == "") { Tell(T("The channel or the key is missing.", "Falta o canal ou a chave."), true); return; }
        Save(); core.Reset(); lastRead = DateTime.UtcNow; running = true; Lock_(); Tell(T("Connecting…", "A ligar…"), false); await Round();
    }
    async Task Stop() { running = false; timer.Stop(); server.Set("", "stopped"); Lock_(); Idle(); Tell(T("Stopped.", "Parado."), false); await Wipe(); }
    async Task Wipe() { if (!onClock) return; onClock = false; try { await core.Clear(); } catch { } }
    async Task ToClock(string t) { if (core.Clock == "") return; await core.Show(t, only.Checked); onClock = true; if (!running) await Wipe(); }

    async Task Round() {
        if (busy || !running) return;
        busy = true; timer.Stop(); int wait = 60;
        try {
            var r = await core.Read(); if (!running) return;
            lastRead = DateTime.UtcNow; var h = DateTime.Now.ToString("HH:mm");
            if (!r.Live) {
                server.Set("", "offline"); num.Text = "–"; info.Text = T("not live now", "sem direto agora");
                Tell(T("Waiting for the stream to start. Last checked at ", "À espera que o direto comece. Última verificação às ") + h + ".", false); await Wipe();
            } else {
                wait = 30; info.Text = r.Title == "" ? T("people watching on YouTube", "pessoas a ver no YouTube") : r.Title;
                if (r.Viewers == null) {
                    server.Set("", "nocount"); num.Text = "--";
                    Tell(T("Live, but YouTube sent no number. Either nobody is watching yet or the count is hidden.", "Em direto, mas o YouTube não mandou número. Ou ninguém está a ver, ou a contagem está escondida."), false);
                    await ToClock("--");
                } else {
                    server.Set(r.Viewers.Value.ToString(), "live"); num.Text = r.Viewers.Value.ToString("N0", CultureInfo.GetCultureInfo(Lang.Pt ? "pt-PT" : "en-US"));
                    Tell(T("Live. Updated at ", "Em direto. Atualizado às ") + h + ".", false); await ToClock(Core.Short(r.Viewers.Value));
                }
            }
        } catch (Notice x) { if (running) Tell(x.Message, true); }
        catch (Exception x) { if (running) Tell(T("Error: ", "Erro: ") + x.Message, true); }
        finally {
            busy = false;
            if (running) {
                if (DateTime.UtcNow - lastRead > TimeSpan.FromMinutes(3)) { server.Set("", "nolink"); num.Text = "–"; } // never leave an old number on air
                timer.Interval = wait * 1000; timer.Start();
            }
        }
    }

    /// <summary>YouTube requires users to agree to a privacy policy before they use the program.</summary>
    bool AskConsent() {
        using (var f = new Form { Text = "ViewerTick", BackColor = Look.Back, ForeColor = Look.Ink, Font = Font, AutoScaleMode = AutoScaleMode.None, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(S(480), S(336)), Icon = Icon }) {
            f.Controls.Add(new Label { Text = T("Before you start", "Antes de começar"), Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(S(21), S(18)) });
            f.Controls.Add(new Label { Location = new Point(S(24), S(58)), Size = new Size(S(432), S(176)), Text = T(
                "ViewerTick uses YouTube API Services to read how many people are watching a stream.\n\nIt sends YouTube your key and the channel or stream you type. Your settings stay on this PC, with the key encrypted. There are no accounts, adverts or statistics, and nothing is sent to the author.\n\nBy using ViewerTick you agree to its privacy policy and to the YouTube Terms of Service.",
                "O ViewerTick usa os YouTube API Services para saber quantas pessoas estão a ver um direto.\n\nEnvia ao YouTube a sua chave e o canal ou direto que escrever. As definições ficam neste PC, com a chave encriptada. Não há contas, anúncios nem estatísticas, e nada é enviado ao autor.\n\nAo usar o ViewerTick, aceita a política de privacidade dele e os Termos de Serviço do YouTube.") });
            Link(f, "ViewerTick privacy", "Privacidade do ViewerTick", Home + "/blob/main/PRIVACY.md", new Point(S(21), S(240)));
            Link(f, "YouTube Terms", "Termos do YouTube", "https://www.youtube.com/t/terms", new Point(S(190), S(240)));
            Link(f, "Google Privacy", "Privacidade da Google", "https://policies.google.com/privacy", new Point(S(320), S(240)));
            var ok = new Btn { Text = T("I agree", "Aceito"), DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = Look.Red, ForeColor = Color.White, Location = new Point(S(24), S(280)), Size = new Size(S(280), S(38)) }; ok.FlatAppearance.BorderSize = 0;
            var no = new Btn { Text = T("Close", "Fechar"), DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Look.Field, ForeColor = Color.White, Location = new Point(S(316), S(280)), Size = new Size(S(140), S(38)) }; no.FlatAppearance.BorderSize = 0;
            f.Controls.Add(ok); f.Controls.Add(no); f.CancelButton = no;
            accepted = f.ShowDialog() == DialogResult.OK;
        }
        if (accepted) Save(); else server.Stop();
        return accepted;
    }

    string SettingsFile { get { return Path.Combine(folder, "settings.json"); } }
    void Save() {
        try {
            Directory.CreateDirectory(folder); var k = key.Text.Trim();
            File.WriteAllText(SettingsFile, new JavaScriptSerializer().Serialize(new Dictionary<string, object> {
                { "accepted", accepted }, { "pt", Lang.Pt }, { "channel", channel.Text.Trim() }, { "clock", clock.Text.Trim() }, { "only", only.Checked }, { "size", size.SelectedIndex }, { "corner", corner.SelectedIndex },
                { "key", k == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(k), null, DataProtectionScope.CurrentUser)) } }));
        } catch { }
    }
    void Load_() {
        try {
            if (!File.Exists(SettingsFile)) return;
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(SettingsFile));
            accepted = (bool)d["accepted"]; Lang.Pt = (bool)d["pt"]; channel.Text = (string)d["channel"]; clock.Text = (string)d["clock"]; only.Checked = (bool)d["only"];
            size.SelectedIndex = Math.Max(0, Math.Min(2, (int)d["size"])); corner.SelectedIndex = Math.Max(0, Math.Min(3, (int)d["corner"]));
            var k = (string)d["key"]; if (k != "") key.Text = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(k), null, DataProtectionScope.CurrentUser));
        } catch { }
    }
}
