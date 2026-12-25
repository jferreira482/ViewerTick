// ViewerTick - GPL-3.0. The screen of the Mac and Android apps. The app behind it answers the commands sent with "native".
// Texts and colours are in look.js.
'use strict';
const $ = i => document.getElementById(i), HOME = 'https://github.com/jferreira482/ViewerTick';
const URLS = { privacy: HOME + '/blob/main/PRIVACY.md', terms: 'https://www.youtube.com/t/terms', google: 'https://policies.google.com/privacy', key: HOME + '#youtube-key', releases: HOME + '/releases', coffee: 'https://ko-fi.com/Q8B72CLMP4' };
let pt = /^pt/i.test(navigator.language), accepted = false, running = false, busy = false, onClock = false, session = 0;
let next = 0, lastRead = 0, testUntil = 0, data = { viewers: '', state: 'stopped' }, boot = {}, serial = 0, shown = '–';
const T = (en, p) => pt ? p : en, L = k => VT_L(k, pt), waiting = {};
for (const k in VT_LOOK.colors) document.documentElement.style.setProperty('--' + k, VT_LOOK.colors[k]);

// ---- bridge ----
function native(cmd, more) {
  return new Promise(ok => {
    const id = ++serial; waiting[id] = ok; const m = JSON.stringify(Object.assign({ id, cmd }, more));
    if (window.ViewerTickAndroid) ViewerTickAndroid.post(m); else webkit.messageHandlers.vt.postMessage(m);
  });
}
window.vtReply = (id, answer) => { const f = waiting[id]; delete waiting[id]; if (f) f(answer); };
const core = new VT.Core(q => native('http', q), T);

// ---- screen ----
function tell(t, bad) { $('status').textContent = t; $('status').className = bad ? 'bad' : ''; }
/** The number in LED dots: white when it is current, grey otherwise */
function draw() {
  const lit = /\d/.test(shown) && document.body.dataset.state === 'live' ? '#fff' : VT_LOOK.colors.dim;
  for (const i of ['led', 'fled']) { VT_LED($(i), shown, lit); $(i).setAttribute('aria-label', shown); }
}
function number(n, i) { shown = n; $('info').textContent = $('finfo').textContent = i; draw(); }
/** What the app is doing, next to the number: idle, wait, live, nocount, error or stopped */
function state(k, label) { document.body.dataset.state = k; $('state').textContent = label; draw(); }
function idle() { number('–', L('watching')); state('idle', L('stIdle')); }
function steps() {
  const ok = { key: $('key').value.trim().length >= 30, channel: !!(VT.videoOf($('channel').value) || VT.channelOf($('channel').value)), clock: !!$('clock').value.trim() };
  for (const k in ok) document.querySelector('[data-step=' + k + ']').classList.toggle('done', ok[k]);
}
function corners() { for (const b of document.querySelectorAll('[data-corner]')) b.setAttribute('aria-pressed', b.dataset.corner === corner()); }
const corner = () => document.querySelector('[data-corner][data-on]')?.dataset.corner || 'tl';
function pick(c) { for (const b of document.querySelectorAll('[data-corner]')) b.toggleAttribute('data-on', b.dataset.corner === c); corners(); }
function lock() {
  for (const i of ['channel', 'key', 'clock', 'find', 'test']) $(i).disabled = running;
  $('go').textContent = running ? L('stop') : L('start'); $('go').className = running ? 'on' : '';
  document.body.classList.toggle('running', running); steps();
  const c = $('clock').value.trim(); $('summary').textContent = L('summary') + ($('channel').value.trim() || '–') + (c ? L('summaryClock') + c : '');
}
function retext() {
  document.documentElement.lang = pt ? 'pt-PT' : 'en';
  for (const e of document.querySelectorAll('[data-k]')) e.textContent = L(e.dataset.k);
  for (const e of document.querySelectorAll('[data-p]')) e.placeholder = L(e.dataset.p);
  for (const b of document.querySelectorAll('[data-corner]')) b.setAttribute('aria-label', L(b.dataset.corner));
  $('size').setAttribute('aria-label', L('size')); $('corners').setAttribute('aria-label', L('corner')); lock();
  if (running) { next = 0; return; }
  idle();
  if (boot.desk && !boot.port) tell(L('portTakenMac'), true);
  else tell(L('fillIn'));
}
function serve(viewers, st) {
  if (st) { data = { viewers, state: st }; testUntil = 0; }
  const t = Date.now() < testUntil;
  native('serve', { json: JSON.stringify([{ viewers: t ? '123' : data.viewers, state: t ? 'test' : data.state, size: $('size').value, corner: corner(), lang: pt ? 'pt' : 'en' }]) });
}
function take() { core.channel = $('channel').value.trim(); core.key = $('key').value.trim(); core.clock = $('clock').value.trim(); }
function save() {
  return native('save', { key: $('key').value.trim(), settings: JSON.stringify({ accepted, pt, channel: $('channel').value.trim(), clock: $('clock').value.trim(), only: $('only').checked, size: $('size').value, corner: corner() }) });
}

// ---- actions ----
async function wipe() { if (!onClock) return; onClock = false; try { await core.clear(); } catch (e) { } }
async function toClock(t, me) { if (!core.clock) return; await core.show(t, $('only').checked); onClock = true; if (me !== session) await wipe(); }
async function begin() {
  take();
  if (!core.channel || !core.key) { state('error', L('stError')); return tell(L('missing'), true); }
  save(); core.reset(); session++; running = true; lastRead = Date.now(); lock(); tell(L('stConnecting')); state('wait', L('stConnecting'));
  native('live', { on: true, text: L('stConnecting') }); next = 0; round();
}
async function stop() {
  running = false; session++; serve('', 'stopped'); lock(); idle(); tell(L('stopped')); state('stopped', L('stStopped')); native('live', { on: false, text: '' }); await wipe();
}
async function round() {
  if (busy || !running) return;
  busy = true; const me = session; let wait = 60;
  try {
    const r = await core.read(); if (me !== session) return;
    lastRead = Date.now(); const h = new Date().toLocaleTimeString(pt ? 'pt-PT' : 'en-GB', { hour: '2-digit', minute: '2-digit' });
    if (!r.live) {
      serve('', 'offline'); number('–', L('notLive')); state('wait', L('stWaiting')); native('live', { on: true, text: L('noteWaiting') });
      tell(L('waitingChecked') + h + '.'); await wipe();
    } else {
      wait = 30; const title = r.title || L('watching');
      if (r.viewers === null) {
        serve('', 'nocount'); number('--', title); state('nocount', L('stNoCount')); native('live', { on: true, text: L('noteLiveNoCount') });
        tell(L('liveNoCount')); await toClock('--', me);
      } else {
        const n = r.viewers.toLocaleString(pt ? 'pt-PT' : 'en-US'); serve(String(r.viewers), 'live'); number(n, title); state('live', L('stLive') + h);
        native('live', { on: true, text: n + ' ' + L('noteWatching') }); tell(L('liveUpdated') + h + '.'); await toClock(VT.short(r.viewers), me);
      }
    }
  } catch (e) { if (me === session) { tell(e instanceof VT.Notice ? e.message : L('error') + e.message, true); state('error', L('stError')); } }
  finally { busy = false; next = me === session ? Date.now() + wait * 1000 : 0; }
}
// Called by the app every second. Timers of the page would slow down with the window hidden.
window.vtTick = () => {
  if (testUntil && Date.now() >= testUntil) { testUntil = 0; serve(); }
  if (!running) return;
  if (Date.now() - lastRead > 180000 && data.state !== 'nolink') { serve('', 'nolink'); number('–', L('watching')); state('error', L('stNoLink')); native('live', { on: true, text: L('stNoLink') }); } // never leave an old number on air
  if (Date.now() >= next) round();
};
window.vtClose = async () => { if (accepted) await save(); running = false; session++; await wipe(); native('bye'); };
window.vtBack = () => { if ($('full').hidden) return false; $('full').hidden = true; return true; };

$('go').onclick = () => running ? stop() : begin();
$('lang').onclick = () => { pt = !pt; retext(); serve(); save(); };
$('size').onchange = () => { serve(); save(); };
for (const b of document.querySelectorAll('[data-corner]')) b.onclick = () => { pick(b.dataset.corner); serve(); save(); };
$('only').onchange = save;
for (const i of ['key', 'channel', 'clock']) $(i).oninput = steps;
$('test').onclick = async () => {
  take(); $('test').disabled = true; testUntil = Date.now() + 60000; serve();
  try {
    if (core.clock) { await core.show('123', false); onClock = true; tell(boot.desk ? L('sentMac') : L('sentPhone')); }
    else if (boot.desk) tell(L('testMac'));
    else tell(L('typeIp'), true);
  } catch (e) { tell(e.message, true); }
  $('test').disabled = running;
};
$('find').onclick = async () => {
  $('find').disabled = true; tell(L('looking'));
  const l = await core.find(await native('neighbours')); $('find').disabled = running;
  if (!l.length) return tell(L('notFound'), true);
  $('clock').value = l[0]; steps(); tell(L('found') + l.join(', '));
};
function copy(page, done) { native('copy', { text: 'http://127.0.0.1:' + boot.port + '/' + page }); tell(done); }
$('overlay').onclick = () => copy('overlay', L('copiedPictureMac'));
$('panel').onclick = () => copy('panel', L('copiedPanel'));
$('big').onclick = () => { $('full').hidden = false; }; $('full').onclick = () => { $('full').hidden = true; };
$('yes').onclick = () => { accepted = true; $('ask').hidden = true; $('app').hidden = false; save(); };
$('no').onclick = () => native('bye');
for (const a of document.querySelectorAll('[data-u]')) { a.tabIndex = 0; a.setAttribute('role', 'link'); a.onclick = e => { e.preventDefault(); native('open', { url: URLS[a.dataset.u] }); }; a.onkeydown = e => { if (e.key === 'Enter') a.onclick(e); }; }

(async () => {
  boot = await native('load'); if (boot.api) core.api = boot.api;
  let c = 'tl';
  try {
    const s = JSON.parse(boot.settings); accepted = !!s.accepted; pt = !!s.pt; $('channel').value = s.channel || ''; $('clock').value = s.clock || ''; $('only').checked = !!s.only;
    if (/^[sml]$/.test(s.size)) $('size').value = s.size; if (/^[tb][lr]$/.test(s.corner)) c = s.corner;
  } catch (e) { }
  pick(c);
  $('key').value = boot.key || ''; $('desk').hidden = !boot.desk; $('big').hidden = !!boot.desk; $('overlay').disabled = $('panel').disabled = !boot.port;
  retext(); serve(); $(accepted ? 'app' : 'ask').hidden = false;
  if (boot.autostart) begin();
})();
