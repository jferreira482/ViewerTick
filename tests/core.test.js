// Run "node fake.js" first, then "node core.test.js". Same checks as Tests.cs, for the Mac and Android logic
const { Core, short, drawing } = require('../src/shared/core.js'); let bad = 0;
const ok = (n, b) => { if (!b) bad++; console.log((b ? 'ok    ' : 'FAIL  ') + n); };
const http = async q => { try { const r = await fetch(q.url, { method: q.method, headers: q.headers, body: q.body, signal: AbortSignal.timeout(q.timeout) }); return { status: r.status, body: await r.text() }; } catch (e) { return { status: 0, body: '' }; } };
const C = (c, k) => Object.assign(new Core(http, en => en), { api: 'http://127.0.0.1:8141/yt', channel: c, key: k, clock: '127.0.0.1:8141' });
const err = async f => { try { await f(); return ''; } catch (e) { return e.message; } };
const fs = require('fs'), path = require('path'), cases = JSON.parse(fs.readFileSync(path.join(__dirname, 'cases.json'), 'utf8'));
/** The look in one place: every text has English and Portuguese, and every text the apps ask for exists */
function look() {
  const src = path.join(__dirname, '..', 'src'), read = f => fs.readFileSync(path.join(src, f), 'utf8');
  const s = read('shared/look.js'), a = s.indexOf('window.VT_LOOK = ') + 17, b = s.indexOf('// ---- end of data ----');
  let o = null; try { o = JSON.parse(s.slice(a, b).trim().replace(/;$/, '')); } catch (e) { }
  ok('look.js: the data is plain JSON, as App.cs reads it', !!o); if (!o) return;
  const t = o.texts, missing = [], half = Object.keys(t).filter(k => !(Array.isArray(t[k]) && t[k].length === 2 && t[k][0] && t[k][1]));
  ok('look.js: every text in English and Portuguese' + (half.length ? ' (' + half + ')' : ''), !half.length);
  const used = (f, re) => { for (const m of read(f).matchAll(re)) if (!(m[1] in t)) missing.push(f + ': ' + m[1]); };
  used('shared/app.html', /data-[kp]="(\w+)"/g); used('shared/app.js', /\bL\('(\w+)'\)/g); used('App.cs', /\bL\("(\w+)"\)/g); used('App.cs', /Say\(\w+, "(\w+)"\)/g);
  used('App.cs', /Make\(\w+, "(\w+)"/g); used('App.cs', /Link\(\w+, "(\w+)"/g); used('App.cs', /Cap\(\w+, "(\w+)"/g); used('App.cs', /Box\(\w+, [\d, ]+"(\w+)"\)/g); used('overlay.html', /'(o[A-Z]\w+)'/g);
  ok('look.js: has every text the apps ask for' + (missing.length ? ' (' + missing.join(', ') + ')' : ''), !missing.length);
  ok('look.js: colours are #rrggbb', Object.values(o.colors).every(c => /^#[0-9a-f]{6}$/i.test(c)));
  ok('look.js: LED letters are 5 x 7 dots', Object.values(o.led).every(g => /^[01]{35}$/.test(g)) && '0123456789-KM'.split('').every(c => c in o.led));
}
(async () => {
  const n = C('@omeucanal', 'boa'), a = await n.read(), b = await n.read();
  ok('channel: finds the live video among others', a.live && a.viewers !== null); ok('second reading moves on', b.viewers === a.viewers + 1);
  for (const c of cases.read) { const r = await C(c.channel, c.key).read(); ok(c.name, r.live === c.live && (!c.hidden || r.viewers === null)); }
  for (const c of cases.errors) ok('message: ' + c.name, (await err(() => C(c.channel, c.key).read())).includes(c.message));
  await n.show('137', false); await n.show('99999', true); await n.clear();
  for (const c of cases.clockErrors) { n.clock = c.clock; ok(c.name, (await err(() => n.show('1', false))).includes(c.message)); }
  n.clock = '127.0.0.1:8141';
  ok('big numbers', cases.short.every(([v, t]) => short(v) === t)); ok('drawing is centred', JSON.parse(drawing('123', false)).draw[9].dt[0] === 15);
  const p = await n.find(['127.0.0.1:8141', '127.0.0.1:2']); ok('finds the clock', p.length === 1 && p[0] === '127.0.0.1:8141');
  const g = C('@omeucanal', 'boa'); g.clock = '127.0.0.1:8142';
  ok('AWTRIX NG: shows the number', (await err(() => g.show('137', false))) === '');
  ok('AWTRIX NG: shows only the number', (await err(() => g.show('99999', true))) === '');
  ok('AWTRIX NG: takes the number off', (await err(() => g.clear())) === '' && (await err(() => g.clear())) === '');
  ok('AWTRIX NG: drawing uses the new names', JSON.parse(drawing('123', false, true)).draw[9][0] === 'text' && JSON.parse(drawing('123', false, true)).draw[9][1] === 15);
  const f = await n.find(['127.0.0.1:8141', '127.0.0.1:8142', '127.0.0.1:2']); ok('finds AWTRIX 3 and AWTRIX NG clocks', f.length === 2);
  look();
  console.log(bad ? bad + ' failed' : 'ALL OK'); process.exit(bad);
})();
