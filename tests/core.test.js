// Run "node fake.js" first, then "node core.test.js". Same checks as Tests.cs, for the Mac and Android logic
const { Core, short, drawing } = require('../src/shared/core.js'); let bad = 0;
const ok = (n, b) => { if (!b) bad++; console.log((b ? 'ok    ' : 'FAIL  ') + n); };
const http = async q => { try { const r = await fetch(q.url, { method: q.method, headers: q.headers, body: q.body, signal: AbortSignal.timeout(q.timeout) }); return { status: r.status, body: await r.text() }; } catch (e) { return { status: 0, body: '' }; } };
const C = (c, k) => Object.assign(new Core(http, en => en), { api: 'http://127.0.0.1:8141/yt', channel: c, key: k, clock: '127.0.0.1:8141' });
const err = async f => { try { await f(); return ''; } catch (e) { return e.message; } };
(async () => {
  const n = C('@omeucanal', 'boa'), a = await n.read(), b = await n.read();
  ok('channel: finds the live video among others', a.live && a.viewers !== null); ok('second reading moves on', b.viewers === a.viewers + 1);
  for (const [t, u] of [['channel link', 'https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv'], ['stream link', 'https://youtube.com/live/LIVE0000001?feature=share'], ['watch link', 'https://www.youtube.com/watch?app=desktop&v=LIVE0000001&t=3'], ['name with accents', 'cançõesaovivo']]) ok(t, (await C(u, 'boa').read()).live);
  ok('not live', !(await C('@parado', 'boa').read()).live);
  const h = await C('https://youtu.be/ESCONDIDO01', 'boa').read(); ok('hidden count', h.live && h.viewers === null);
  ok('finished stream', !(await C('https://youtu.be/ACABOU00001', 'boa').read()).live);
  for (const [c, k, m] of [['@omeucanal', 'ma', 'not valid'], ['@omeucanal', 'quota', 'limit'], ['@omeucanal', 'desligada', 'Data API'], ['@ninguem', 'boa', 'not found'], ['the channel', 'boa', 'stream link']]) ok('message: ' + m, (await err(() => C(c, k).read())).includes(m));
  await n.show('137', false); await n.show('99999', true); await n.clear();
  n.clock = '127.0.0.1:1'; ok('clock off', (await err(() => n.show('1', false))).includes('does not answer'));
  n.clock = 'a b'; ok('bad address', (await err(() => n.show('1', false))).includes('IP'));
  ok('big numbers', short(123456) === '123K' && short(2500000) === '2M' && short(0) === '0'); ok('drawing is centred', JSON.parse(drawing('123', false)).draw[9].dt[0] === 15);
  const p = await n.find(['127.0.0.1:8141', '127.0.0.1:2']); ok('finds the clock', p.length === 1 && p[0] === '127.0.0.1:8141');
  const g = C('@omeucanal', 'boa'); g.clock = '127.0.0.1:8142';
  ok('AWTRIX NG: shows the number', (await err(() => g.show('137', false))) === '');
  ok('AWTRIX NG: shows only the number', (await err(() => g.show('99999', true))) === '');
  ok('AWTRIX NG: takes the number off', (await err(() => g.clear())) === '' && (await err(() => g.clear())) === '');
  ok('AWTRIX NG: drawing uses the new names', JSON.parse(drawing('123', false, true)).draw[9][0] === 'text' && JSON.parse(drawing('123', false, true)).draw[9][1] === 15);
  const f = await n.find(['127.0.0.1:8141', '127.0.0.1:8142', '127.0.0.1:2']); ok('finds AWTRIX 3 and AWTRIX NG clocks', f.length === 2);
  console.log(bad ? bad + ' failed' : 'ALL OK'); process.exit(bad);
})();
