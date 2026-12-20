// Run "node fake.js" first, then tests.exe
using System;
using System.Threading.Tasks;
class Tests {
    static int bad;
    static void Ok(string n, bool b) { if (!b) bad++; Console.WriteLine((b ? "ok    " : "FAIL  ") + n); }
    static async Task<string> Err(Func<Task> f) { try { await f(); return ""; } catch (Notice e) { return e.Message; } }
    static Core C(string c, string k) { return new Core { Api = "http://127.0.0.1:8141/yt", Channel = c, Key = k, Clock = "127.0.0.1:8141" }; }
    static int Main() { Run().Wait(); Console.WriteLine(bad == 0 ? "ALL OK" : bad + " failed"); return bad; }
    static async Task Run() {
        var n = C("@omeucanal", "boa"); var a = await n.Read(); var b = await n.Read();
        Ok("channel: finds the live video among others", a.Live && a.Viewers != null); Ok("second reading moves on", b.Viewers == a.Viewers + 1);
        Ok("channel link", (await C("https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv", "boa").Read()).Live);
        Ok("stream link", (await C("https://youtube.com/live/LIVE0000001?feature=share", "boa").Read()).Live);
        Ok("watch link", (await C("https://www.youtube.com/watch?app=desktop&v=LIVE0000001&t=3", "boa").Read()).Live);
        Ok("not live", !(await C("@parado", "boa").Read()).Live);
        var h = await C("https://youtu.be/ESCONDIDO01", "boa").Read(); Ok("hidden count", h.Live && h.Viewers == null);
        Ok("finished stream", !(await C("https://youtu.be/ACABOU00001", "boa").Read()).Live);
        Ok("wrong key", (await Err(() => C("@omeucanal", "ma").Read())).Contains("not valid"));
        Ok("daily limit", (await Err(() => C("@omeucanal", "quota").Read())).Contains("limit"));
        Ok("API off", (await Err(() => C("@omeucanal", "desligada").Read())).Contains("Data API"));
        Ok("unknown channel", (await Err(() => C("@ninguem", "boa").Read())).Contains("not found"));
        Ok("odd text", (await Err(() => C("the channel", "boa").Read())).Contains("stream link"));
        await n.Show("137", false); await n.Show("99999", true); await n.Clear();
        n.Clock = "127.0.0.1:1"; Ok("clock off", (await Err(() => n.Show("1", false))).Contains("does not answer"));
        n.Clock = "a b"; Ok("bad address", (await Err(() => n.Show("1", false))).Contains("IP"));
        Ok("big numbers", Core.Short(123456) == "123K" && Core.Short(2500000) == "2M" && Core.Short(0) == "0");
        var p = await Core.Find(new[] { "127.0.0.1:8141", "127.0.0.1:2" }); Ok("finds the clock", p.Count == 1 && p[0] == "127.0.0.1:8141");
        var g = C("@omeucanal", "boa"); g.Clock = "127.0.0.1:8142";
        Ok("AWTRIX NG: shows the number", (await Err(() => g.Show("137", false))) == "");
        Ok("AWTRIX NG: shows only the number", (await Err(() => g.Show("99999", true))) == "");
        Ok("AWTRIX NG: takes the number off", (await Err(() => g.Clear())) == "" && (await Err(() => g.Clear())) == "");
        var f = await Core.Find(new[] { "127.0.0.1:8141", "127.0.0.1:8142", "127.0.0.1:2" }); Ok("finds AWTRIX 3 and AWTRIX NG clocks", f.Count == 2);
    }
}
