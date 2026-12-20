// ViewerTick - GPL-3.0. Talks to the YouTube Data API and to an AWTRIX 3 or AWTRIX NG clock.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

public static class Lang {
    public static bool Pt;
    public static string T(string en, string pt) { return Pt ? pt : en; }
}

/// <summary>A problem the user can read and act on.</summary>
public class Notice : Exception { public Notice(string m) : base(m) { } }

public class Reading { public bool Live; public long? Viewers; public string Title = ""; }

public class Core {
    public string Api = "https://www.googleapis.com/youtube/v3";
    public string Key = "", Channel = "", Clock = "";
    readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
    readonly JavaScriptSerializer js = new JavaScriptSerializer();
    string uploads, video, kindAt; bool ng;

    static Core() {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        ServicePointManager.DefaultConnectionLimit = 300;
    }
    static string T(string en, string pt) { return Lang.T(en, pt); }
    public void Reset() { uploads = null; video = null; }

    static object Get(object o, params string[] path) {
        foreach (var k in path) {
            var d = o as Dictionary<string, object>; object v;
            if (d == null || !d.TryGetValue(k, out v)) return null;
            o = v;
        }
        return o;
    }
    static List<object> Items(object o) {
        var a = Get(o, "items") as IEnumerable;
        return a == null ? new List<object>() : a.Cast<object>().ToList();
    }

    async Task<object> Ask(string path) {
        HttpResponseMessage r; string t;
        try {
            var q = new HttpRequestMessage(HttpMethod.Get, Api + path);
            q.Headers.TryAddWithoutValidation("X-Goog-Api-Key", Key.Trim()); // header, so the key never shows up in a URL
            r = await http.SendAsync(q); t = await r.Content.ReadAsStringAsync();
        } catch (Exception) { throw new Notice(T("Cannot reach YouTube. Trying again by itself.", "Sem ligação ao YouTube. Volto a tentar sozinho.")); }
        if (r.IsSuccessStatusCode) {
            try { return js.DeserializeObject(t); }
            catch (Exception) { throw new Notice(T("YouTube sent an answer that could not be read.", "O YouTube mandou uma resposta que não se consegue ler.")); }
        }
        t = t ?? "";
        if (t.Contains("API_KEY_INVALID") || t.Contains("keyInvalid") || t.Contains("API key not valid")) throw new Notice(T("The YouTube key is not valid. Copy it again.", "A chave do YouTube não é válida. Copie-a outra vez."));
        if (t.Contains("SERVICE_DISABLED") || t.Contains("accessNotConfigured")) throw new Notice(T("Enable the YouTube Data API v3 in the project of this key.", "Falta ativar a YouTube Data API v3 no projeto desta chave."));
        if (t.Contains("quotaExceeded") || t.Contains("rateLimitExceeded") || (int)r.StatusCode == 429) throw new Notice(T("The free daily YouTube limit is used up. It comes back tomorrow.", "O limite diário gratuito do YouTube acabou. Volta amanhã."));
        if (t.Contains("API_KEY_") && t.Contains("BLOCKED")) throw new Notice(T("This key is restricted and cannot use the YouTube Data API.", "Esta chave está restrita e não pode usar a YouTube Data API."));
        throw new Notice(T("YouTube answered with error ", "O YouTube respondeu com o erro ") + (int)r.StatusCode + ".");
    }

    public static string VideoOf(string s) {
        var m = Regex.Match(s ?? "", @"(?:[?&]v=|youtu\.be/|/live/|/video/|/shorts/)([\w-]{11})(?![\w-])");
        return m.Success ? m.Groups[1].Value : null;
    }
    public static string ChannelOf(string s) {
        s = Uri.UnescapeDataString((s ?? "").Trim());
        var m = Regex.Match(s, @"(?:^|/)(UC[\w-]{22})(?![\w-])");
        if (m.Success) return "id=" + m.Groups[1].Value;
        m = Regex.Match(s, @"@([^/\s?#]+)");
        if (m.Success) return "forHandle=" + Uri.EscapeDataString("@" + m.Groups[1].Value);
        return Regex.IsMatch(s, @"^[\w.\-·]+$") ? "forHandle=" + Uri.EscapeDataString("@" + s) : null;
    }

    const string VideoPath = "/videos?part=snippet,liveStreamingDetails&id=";

    /// <summary>One to three API units: the known stream first, then the newest uploads of the channel.</summary>
    public async Task<Reading> Read() {
        var direct = VideoOf(Channel);
        if (direct != null) video = direct;
        if (video != null) {
            var l = Pick(await Ask(VideoPath + video));
            if (l.Live || direct != null) return l;
            video = null;
        }
        if (uploads == null) {
            var c = ChannelOf(Channel);
            if (c == null) throw new Notice(T("Type the channel, for example @mychannel, or paste the stream link.", "Escreva o canal, por exemplo @omeucanal, ou cole o link do direto."));
            var i = Items(await Ask("/channels?part=contentDetails&" + c));
            if (i.Count == 0) throw new Notice(T("That channel was not found on YouTube.", "Não encontrei esse canal no YouTube."));
            uploads = Get(i[0], "contentDetails", "relatedPlaylists", "uploads") as string;
            if (string.IsNullOrEmpty(uploads)) throw new Notice(T("Cannot see the videos of that channel. Paste the stream link.", "Não consigo ver os vídeos desse canal. Cole o link do direto."));
        }
        object p;
        try { p = await Ask("/playlistItems?part=contentDetails&maxResults=25&playlistId=" + uploads); }
        catch (Notice e) { if (e.Message.Contains(" 404")) return new Reading(); throw; } // channel with no public videos
        var ids = Items(p).Select(x => Get(x, "contentDetails", "videoId") as string).Where(x => x != null).ToArray();
        return ids.Length == 0 ? new Reading() : Pick(await Ask(VideoPath + string.Join(",", ids)));
    }

    Reading Pick(object o) {
        foreach (var v in Items(o)) {
            if ((Get(v, "snippet", "liveBroadcastContent") as string) != "live" || Get(v, "liveStreamingDetails", "actualEndTime") != null) continue;
            long n; var c = Get(v, "liveStreamingDetails", "concurrentViewers");
            video = Get(v, "id") as string;
            return new Reading { Live = true, Title = (Get(v, "snippet", "title") as string) ?? "", Viewers = c != null && long.TryParse(c.ToString(), out n) ? (long?)n : null };
        }
        return new Reading();
    }

    // ---- AWTRIX 3 or AWTRIX NG clock, 32 x 8 pixels ----
    public static string Short(long n) { return n < 100000 ? n.ToString() : n < 1000000 ? (n / 1000) + "K" : (n / 1000000) + "M"; }

    /// <summary>The eye and the number. AWTRIX NG (ng true) takes the same picture with other names.</summary>
    public static string Drawing(string text, bool only, bool ng = false) {
        int w = text.Length * 4 - 1, x = 10 + Math.Max(0, (22 - w) / 2);
        const string W = "\"#FFFFFF\"", R = "\"#FF2020\"";
        if (ng) return "{\"draw\":[[\"line\",2,0,6,0," + W + "],[\"line\",2,6,6,6," + W + "],[\"line\",0,2,0,4," + W + "],[\"line\",8,2,8,4," + W + "],"
            + "[\"pixel\",1,1," + W + "],[\"pixel\",7,1," + W + "],[\"pixel\",1,5," + W + "],[\"pixel\",7,5," + W + "],[\"rectFill\",3,2,3,3," + R + "],"
            + "[\"text\"," + x + ",1,\"" + text + "\"," + W + "]],\"durationMs\":" + (only ? 45000 : 8000) + ",\"lifetimeMs\":150000}";
        return "{\"draw\":[{\"dl\":[2,0,6,0," + W + "]},{\"dl\":[2,6,6,6," + W + "]},{\"dl\":[0,2,0,4," + W + "]},{\"dl\":[8,2,8,4," + W + "]},"
            + "{\"dp\":[1,1," + W + "]},{\"dp\":[7,1," + W + "]},{\"dp\":[1,5," + W + "]},{\"dp\":[7,5," + W + "]},{\"df\":[3,2,3,3," + R + "]},"
            + "{\"dt\":[" + x + ",1,\"" + text + "\"," + W + "]}],\"duration\":" + (only ? 45 : 8) + ",\"lifetime\":150}";
    }

    string Address() {
        var s = Regex.Replace((Clock ?? "").Trim(), @"^https?://", "").Trim('/');
        if (!Regex.IsMatch(s, @"^[\w.\-]+(:\d+)?$")) throw new Notice(T("Type the clock's IP address or press Find.", "Escreva o endereço IP do relógio ou carregue em Procurar."));
        return s;
    }
    static Notice Silent() { return new Notice(T("The clock does not answer. Check that it is on and on the same network.", "O relógio não responde. Veja se está ligado e na mesma rede.")); }

    async Task Call(HttpMethod method, string path, string body, bool quiet = false) {
        var q = new HttpRequestMessage(method, "http://" + Address() + "/api/" + path);
        if (body != null) q.Content = new StringContent(body, Encoding.UTF8, "application/json");
        HttpResponseMessage r;
        try { r = await http.SendAsync(q); }
        catch (Exception) { throw Silent(); }
        if (r.StatusCode == HttpStatusCode.Unauthorized) throw new Notice(T("The clock asks for a password. Turn off its password in the clock settings.", "O relógio pede uma palavra-passe. Desligue a palavra-passe nas definições do relógio."));
        if (!r.IsSuccessStatusCode && !(quiet && r.StatusCode == HttpStatusCode.NotFound)) throw new Notice(T("The clock refused the number, error ", "O relógio recusou o número, erro ") + (int)r.StatusCode + ".");
    }
    /// <summary>True for AWTRIX NG, false for AWTRIX 3. Asked once for each address.</summary>
    async Task<bool> IsNg() {
        var s = Address();
        if (kindAt == s) return ng;
        HttpResponseMessage r;
        try { r = await http.GetAsync("http://" + s + "/api/v1/version"); }
        catch (Exception) { throw Silent(); }
        ng = r.StatusCode == HttpStatusCode.Unauthorized || r.IsSuccessStatusCode && (await r.Content.ReadAsStringAsync()).Contains("\"version\"");
        kindAt = s;
        return ng;
    }
    public async Task Show(string text, bool only) {
        if (await IsNg()) {
            await Call(HttpMethod.Put, "v1/apps/pushed/viewertick", Drawing(text, only, true));
            if (only) await Call(HttpMethod.Put, "v1/apps/active", "{\"name\":\"viewertick\"}");
        } else {
            await Call(HttpMethod.Post, "custom?name=viewertick", Drawing(text, only));
            if (only) await Call(HttpMethod.Post, "switch", "{\"name\":\"viewertick\"}");
        }
    }
    public async Task Clear() {
        if (await IsNg()) await Call(HttpMethod.Delete, "v1/apps/viewertick", null, true);
        else await Call(HttpMethod.Post, "custom?name=viewertick", "");
    }

    public static async Task<List<string>> Find(IEnumerable<string> targets) {
        using (var h = new HttpClient { Timeout = TimeSpan.FromSeconds(4) }) {
            var t = targets.Select(async ip => {
                // AWTRIX 3 answers at /api/stats, AWTRIX NG at /api/v1/device
                try { if (await IsClock(await h.GetAsync("http://" + ip + "/api/stats"))) return ip; } catch { return null; } // nothing there
                try { return await IsClock(await h.GetAsync("http://" + ip + "/api/v1/device")) ? ip : null; } catch { return null; }
            }).ToArray();
            return (await Task.WhenAll(t)).Where(x => x != null).ToList();
        }
    }
    static async Task<bool> IsClock(HttpResponseMessage r) {
        if (!r.IsSuccessStatusCode) return false;
        var s = await r.Content.ReadAsStringAsync();
        return s.Contains("\"uid\"") && s.Contains("\"version\"");
    }
    /// <summary>The other addresses of the private home networks this PC is on.</summary>
    public static List<string> Neighbours() {
        var l = new List<string>();
        foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) {
            if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var p = n.GetIPProperties();
            if (!p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork)) continue;
            foreach (var a in p.UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)) {
                var b = a.Address.GetAddressBytes();
                if (!(b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32)) continue;
                for (int i = 1; i < 255; i++) if (i != b[3]) l.Add(b[0] + "." + b[1] + "." + b[2] + "." + i);
            }
        }
        return l.Distinct().ToList();
    }
}
