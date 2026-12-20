// ViewerTick - GPL-3.0. The screen of the Mac and Android apps. The app behind it answers the commands sent with "native".
'use strict';
const $ = i => document.getElementById(i), HOME = 'https://github.com/jferreira482/ViewerTick';
const URLS = { privacy: HOME + '/blob/main/PRIVACY.md', terms: 'https://www.youtube.com/t/terms', google: 'https://policies.google.com/privacy', key: HOME + '#youtube-key', releases: HOME + '/releases', coffee: 'https://ko-fi.com/Q8B72CLMP4' };
let pt = /^pt/i.test(navigator.language), accepted = false, running = false, busy = false, onClock = false, session = 0;
let next = 0, lastRead = 0, testUntil = 0, data = { viewers: '', state: 'stopped' }, boot = {}, serial = 0;
const T = (en, p) => pt ? p : en, waiting = {};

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
function tell(t, bad) { $('status').textContent = t; $('status').className = bad ? 'bad' : ''; if (bad) $('status').scrollIntoView(false); }
function number(n, i) { $('num').textContent = $('fnum').textContent = n; $('info').textContent = $('finfo').textContent = i; }
const watching = () => T('people watching on YouTube', 'pessoas a ver no YouTube');
function idle() { number('–', watching()); }
function lock() {
  for (const i of ['channel', 'key', 'clock', 'find', 'test']) $(i).disabled = running;
  $('go').textContent = running ? T('Stop', 'Parar') : T('Start', 'Começar'); $('go').className = running ? 'on' : '';
}
function retext() {
  document.documentElement.lang = pt ? 'pt-PT' : 'en';
  for (const e of document.querySelectorAll('[data-t]')) e.textContent = e.dataset.t.split('|')[pt ? 1 : 0];
  $('size').setAttribute('aria-label', T('Size', 'Tamanho')); $('corner').setAttribute('aria-label', T('Corner', 'Canto')); lock();
  if (running) { next = 0; return; }
  idle();
  if (boot.desk && !boot.port) tell(T('ViewerTick, or another program on the same port, is already open. Close it so OBS gets the number from here.', 'O ViewerTick, ou outro programa na mesma porta, já está aberto. Feche-o para o OBS receber o número daqui.'), true);
  else tell(T('Fill in the channel and the key, then press Start.', 'Preencha o canal e a chave e carregue em Começar.'));
}
function serve(viewers, state) {
  if (state) { data = { viewers, state }; testUntil = 0; }
  const t = Date.now() < testUntil;
  native('serve', { json: JSON.stringify([{ viewers: t ? '123' : data.viewers, state: t ? 'test' : data.state, size: $('size').value, corner: $('corner').value, lang: pt ? 'pt' : 'en' }]) });
}
function take() { core.channel = $('channel').value.trim(); core.key = $('key').value.trim(); core.clock = $('clock').value.trim(); }
function save() {
  return native('save', { key: $('key').value.trim(), settings: JSON.stringify({ accepted, pt, channel: $('channel').value.trim(), clock: $('clock').value.trim(), only: $('only').checked, size: $('size').value, corner: $('corner').value }) });
}

// ---- actions ----
async function wipe() { if (!onClock) return; onClock = false; try { await core.clear(); } catch (e) { } }
async function toClock(t, me) { if (!core.clock) return; await core.show(t, $('only').checked); onClock = true; if (me !== session) await wipe(); }
async function begin() {
  take();
  if (!core.channel || !core.key) return tell(T('The channel or the key is missing.', 'Falta o canal ou a chave.'), true);
  save(); core.reset(); session++; running = true; lastRead = Date.now(); lock(); tell(T('Connecting…', 'A ligar…'));
  native('live', { on: true, text: T('Connecting…', 'A ligar…') }); next = 0; round();
}
async function stop() {
  running = false; session++; serve('', 'stopped'); lock(); idle(); tell(T('Stopped.', 'Parado.')); native('live', { on: false, text: '' }); await wipe();
}
async function round() {
  if (busy || !running) return;
  busy = true; const me = session; let wait = 60;
  try {
    const r = await core.read(); if (me !== session) return;
    lastRead = Date.now(); const h = new Date().toLocaleTimeString(pt ? 'pt-PT' : 'en-GB', { hour: '2-digit', minute: '2-digit' });
    if (!r.live) {
      serve('', 'offline'); number('–', T('not live now', 'sem direto agora')); native('live', { on: true, text: T('Waiting for the stream to start', 'À espera que o direto comece') });
      tell(T('Waiting for the stream to start. Last checked at ', 'À espera que o direto comece. Última verificação às ') + h + '.'); await wipe();
    } else {
      wait = 30; const title = r.title || watching();
      if (r.viewers === null) {
        serve('', 'nocount'); number('--', title); native('live', { on: true, text: T('Live, no number from YouTube', 'Em direto, o YouTube não mandou número') });
        tell(T('Live, but YouTube sent no number. Either nobody is watching yet or the count is hidden.', 'Em direto, mas o YouTube não mandou número. Ou ninguém está a ver, ou a contagem está escondida.')); await toClock('--', me);
      } else {
        const n = r.viewers.toLocaleString(pt ? 'pt-PT' : 'en-US'); serve(String(r.viewers), 'live'); number(n, title); native('live', { on: true, text: n + ' ' + T('watching on YouTube', 'a ver no YouTube') });
        tell(T('Live. Updated at ', 'Em direto. Atualizado às ') + h + '.'); await toClock(VT.short(r.viewers), me);
      }
    }
  } catch (e) { if (me === session) tell(e instanceof VT.Notice ? e.message : T('Error: ', 'Erro: ') + e.message, true); }
  finally { busy = false; next = me === session ? Date.now() + wait * 1000 : 0; }
}
// Called by the app every second. Timers of the page would slow down with the window hidden.
window.vtTick = () => {
  if (testUntil && Date.now() >= testUntil) { testUntil = 0; serve(); }
  if (!running) return;
  if (Date.now() - lastRead > 180000 && data.state !== 'nolink') { serve('', 'nolink'); number('–', watching()); native('live', { on: true, text: T('No connection to YouTube', 'Sem ligação ao YouTube') }); } // never leave an old number on air
  if (Date.now() >= next) round();
};
window.vtClose = async () => { if (accepted) await save(); running = false; session++; await wipe(); native('bye'); };
window.vtBack = () => { if ($('full').hidden) return false; $('full').hidden = true; return true; };

$('go').onclick = () => running ? stop() : begin();
$('lang').onclick = () => { pt = !pt; retext(); serve(); save(); };
$('size').onchange = $('corner').onchange = () => { serve(); save(); };
$('only').onchange = save;
$('test').onclick = async () => {
  take(); $('test').disabled = true; testUntil = Date.now() + 60000; serve();
  try {
    if (core.clock) { await core.show('123', false); onClock = true; tell(boot.desk ? T('Sent 123 to the clock and OBS.', 'Enviei 123 para o relógio e o OBS.') : T('Sent 123 to the clock.', 'Enviei 123 para o relógio.')); }
    else if (boot.desk) tell(T('OBS shows 123 for one minute.', 'O OBS mostra 123 durante um minuto.'));
    else tell(T("Type the clock's IP address or press Find.", 'Escreva o endereço IP do relógio ou carregue em Procurar.'), true);
  } catch (e) { tell(e.message, true); }
  $('test').disabled = running;
};
$('find').onclick = async () => {
  $('find').disabled = true; tell(T('Looking for the clock on your network…', 'A procurar o relógio na sua rede…'));
  const l = await core.find(await native('neighbours')); $('find').disabled = running;
  if (!l.length) return tell(T('Clock not found. Type the IP address it shows when it starts.', 'Não encontrei o relógio. Escreva o IP que ele mostra ao ligar.'), true);
  $('clock').value = l[0]; tell(T('Found: ', 'Encontrei: ') + l.join(', '));
};
function copy(page, done) { native('copy', { text: 'http://127.0.0.1:' + boot.port + '/' + page }); tell(done); }
$('overlay').onclick = () => copy('overlay', T('Link copied. In OBS add a Browser source, with the size of your video, for example 1920 x 1080.', 'Link copiado. No OBS junte uma fonte Browser, com o tamanho do seu vídeo, por exemplo 1920 x 1080.'));
$('panel').onclick = () => copy('panel', T('Link copied. In OBS use Docks, Custom Browser Docks. Only you see this number.', 'Link copiado. No OBS use Docas, Docas de browser personalizadas. Só você vê este número.'));
$('big').onclick = () => { $('full').hidden = false; }; $('full').onclick = () => { $('full').hidden = true; };
$('yes').onclick = () => { accepted = true; $('ask').hidden = true; $('app').hidden = false; save(); };
$('no').onclick = () => native('bye');
for (const a of document.querySelectorAll('[data-u]')) { a.tabIndex = 0; a.setAttribute('role', 'link'); a.onclick = e => { e.preventDefault(); native('open', { url: URLS[a.dataset.u] }); }; a.onkeydown = e => { if (e.key === 'Enter') a.onclick(e); }; }

(async () => {
  boot = await native('load'); if (boot.api) core.api = boot.api;
  try {
    const s = JSON.parse(boot.settings); accepted = !!s.accepted; pt = !!s.pt; $('channel').value = s.channel || ''; $('clock').value = s.clock || ''; $('only').checked = !!s.only;
    if (/^[sml]$/.test(s.size)) $('size').value = s.size; if (/^[tb][lr]$/.test(s.corner)) $('corner').value = s.corner;
  } catch (e) { }
  $('key').value = boot.key || ''; $('desk').hidden = !boot.desk; $('big').hidden = !!boot.desk; $('overlay').disabled = $('panel').disabled = !boot.port;
  retext(); serve(); $(accepted ? 'app' : 'ask').hidden = false;
  if (boot.autostart) begin();
})();
