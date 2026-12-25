// Run "node fake.js" first, then tests.exe
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
class Tests {
    static int bad;
    static void Ok(string n, bool b) { if (!b) bad++; Console.WriteLine((b ? "ok    " : "FAIL  ") + n); }
    static async Task<string> Err(Func<Task> f) { try { await f(); return ""; } catch (Notice e) { return e.Message; } }
    // The cases shared with core.test.js, in cases.json next to this program
    static readonly Dictionary<string, object> cases = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "cases.json")));
    static IEnumerable<Dictionary<string, object>> List(string k) { return ((ArrayList)cases[k]).Cast<Dictionary<string, object>>(); }
    static string S(Dictionary<string, object> d, string k) { return (string)d[k]; }
    static Core C(string c, string k) { return new Core { Api = "http://127.0.0.1:8141/yt", Channel = c, Key = k, Clock = "127.0.0.1:8141" }; }
    static int Main() { Run().Wait(); Console.WriteLine(bad == 0 ? "ALL OK" : bad + " failed"); return bad; }
    static async Task Run() {
        var n = C("@omeucanal", "boa"); var a = await n.Read(); var b = await n.Read();
        Ok("channel: finds the live video among others", a.Live && a.Viewers != null); Ok("second reading moves on", b.Viewers == a.Viewers + 1);
        foreach (var c in List("read")) { var r = await C(S(c, "channel"), S(c, "key")).Read(); Ok(S(c, "name"), r.Live == (bool)c["live"] && (!c.ContainsKey("hidden") || r.Viewers == null)); }
        foreach (var c in List("errors")) { var c1 = c; Ok("message: " + S(c, "name"), (await Err(() => C(S(c1, "channel"), S(c1, "key")).Read())).Contains(S(c, "message"))); }
        await n.Show("137", false); await n.Show("99999", true); await n.Clear();
        foreach (var c in List("clockErrors")) { n.Clock = S(c, "clock"); Ok(S(c, "name"), (await Err(() => n.Show("1", false))).Contains(S(c, "message"))); }
        n.Clock = "127.0.0.1:8141";
        Ok("big numbers", ((ArrayList)cases["short"]).Cast<ArrayList>().All(v => Core.Short(Convert.ToInt64(v[0])) == (string)v[1]));
        var p = await Core.Find(new[] { "127.0.0.1:8141", "127.0.0.1:2" }); Ok("finds the clock", p.Count == 1 && p[0] == "127.0.0.1:8141");
        var g = C("@omeucanal", "boa"); g.Clock = "127.0.0.1:8142";
        Ok("AWTRIX NG: shows the number", (await Err(() => g.Show("137", false))) == "");
        Ok("AWTRIX NG: shows only the number", (await Err(() => g.Show("99999", true))) == "");
        Ok("AWTRIX NG: takes the number off", (await Err(() => g.Clear())) == "" && (await Err(() => g.Clear())) == "");
        var f = await Core.Find(new[] { "127.0.0.1:8141", "127.0.0.1:8142", "127.0.0.1:2" }); Ok("finds AWTRIX 3 and AWTRIX NG clocks", f.Count == 2);
    }
}
