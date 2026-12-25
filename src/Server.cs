// ViewerTick - GPL-3.0. Small local web page for OBS, vMix and other software. Listens on this PC only.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

public class Server {
    public static int Port = 48765;
    readonly object gate = new object();
    TcpListener listener;
    string number = "", state = "stopped", test;
    DateTime testUntil;
    public string Size = "m", Corner = "tl";

    public static string Link(string page) { return "http://127.0.0.1:" + Port + "/" + page; }
    public bool Start() {
        try { listener = new TcpListener(IPAddress.Loopback, Port); listener.ExclusiveAddressUse = true; listener.Start(); Loop(listener); return true; }
        catch (SocketException) { listener = null; return false; }
    }
    public void Stop() { var x = listener; listener = null; if (x != null) try { x.Stop(); } catch { } }
    public void Set(string n, string s) { lock (gate) { number = n; state = s; test = null; } }
    public void Test(string n, int seconds) { lock (gate) { test = n; testUntil = DateTime.UtcNow.AddSeconds(seconds); } }

    string Json() {
        lock (gate) {
            if (test != null && DateTime.UtcNow > testUntil) test = null;
            return "[{\"viewers\":\"" + (test ?? number) + "\",\"state\":\"" + (test != null ? "test" : state) + "\",\"size\":\"" + Size + "\",\"corner\":\"" + Corner + "\",\"lang\":\"" + (Lang.Pt ? "pt" : "en") + "\"}]";
        }
    }
    async void Loop(TcpListener x) {
        while (listener == x) { TcpClient c; try { c = await x.AcceptTcpClientAsync(); } catch { return; } Answer(c); }
    }
    async void Answer(TcpClient c) {
        using (c) {
            try {
                var s = c.GetStream(); var b = new byte[8192]; int n = 0;
                while (n < b.Length) {
                    var t = s.ReadAsync(b, n, b.Length - n);
                    if (await Task.WhenAny(t, Task.Delay(3000)) != t) return;
                    if (t.Result <= 0) return;
                    n += t.Result;
                    if (Encoding.ASCII.GetString(b, 0, n).Contains("\r\n\r\n")) break;
                }
                var p = Encoding.ASCII.GetString(b, 0, n).Split(' '); if (p.Length < 2) return;
                string path = p[1].Split('?')[0], type = "text/html; charset=utf-8", body = "", code = "200 OK";
                if (p[0] != "GET") code = "405 Method Not Allowed";
                else if (path == "/data.json") { type = "application/json; charset=utf-8"; body = Json(); }
                else if (path == "/overlay" || path == "/panel") body = Page().Replace("{MODE}", path.Substring(1));
                else code = "404 Not Found";
                var d = Encoding.UTF8.GetBytes(body);
                var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + code + "\r\nContent-Type: " + type + "\r\nContent-Length: " + d.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                await s.WriteAsync(h, 0, h.Length); await s.WriteAsync(d, 0, d.Length); await s.FlushAsync();
            } catch { }
        }
    }
    static string Page() { return Resource("overlay.html").Replace("/*{LOOK}*/", Resource("look.js")); }
    public static string Resource(string name) {
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name), Encoding.UTF8)) return r.ReadToEnd();
    }
}
