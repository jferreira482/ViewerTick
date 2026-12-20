// ViewerTick - GPL-3.0. Talks to the YouTube Data API and to an AWTRIX 3 or AWTRIX NG clock. Used by the Mac and Android apps.
// "http" is given by the app: ({method, url, headers, body, timeout}) => Promise<{status, body}>, status 0 when there is no connection.
(function (root) {
'use strict';
class Notice extends Error {}
const VIDEO = '/videos?part=snippet,liveStreamingDetails&id=';

function videoOf(s) { const m = /(?:[?&]v=|youtu\.be\/|\/live\/|\/video\/|\/shorts\/)([\w-]{11})(?![\w-])/.exec(s || ''); return m ? m[1] : null; }
function channelOf(s) {
  s = (s || '').trim(); try { s = decodeURIComponent(s); } catch (e) { }
  let m = /(?:^|\/)(UC[\w-]{22})(?![\w-])/.exec(s); if (m) return 'id=' + m[1];
  m = /@([^\/\s?#]+)/.exec(s); if (m) return 'forHandle=' + encodeURIComponent('@' + m[1]);
  return /^[\p{L}\p{N}_.\-·]+$/u.test(s) ? 'forHandle=' + encodeURIComponent('@' + s) : null;
}
const short = n => n < 100000 ? String(n) : n < 1000000 ? Math.floor(n / 1000) + 'K' : Math.floor(n / 1000000) + 'M';

// 32 x 8 pixels: the eye and the number. AWTRIX NG (ng true) takes the same picture with other names
function drawing(text, only, ng) {
  const W = '#FFFFFF', R = '#FF2020', x = 10 + Math.max(0, Math.floor((22 - (text.length * 4 - 1)) / 2));
  const d = [['line', 2, 0, 6, 0, W], ['line', 2, 6, 6, 6, W], ['line', 0, 2, 0, 4, W], ['line', 8, 2, 8, 4, W],
    ['pixel', 1, 1, W], ['pixel', 7, 1, W], ['pixel', 1, 5, W], ['pixel', 7, 5, W], ['rectFill', 3, 2, 3, 3, R], ['text', x, 1, text, W]];
  if (ng) return JSON.stringify({ draw: d, durationMs: only ? 45000 : 8000, lifetimeMs: 150000 });
  const old = { line: 'dl', pixel: 'dp', rectFill: 'df', text: 'dt' };
  return JSON.stringify({ draw: d.map(([c, ...a]) => ({ [old[c]]: a })), duration: only ? 45 : 8, lifetime: 150 });
}

class Core {
  constructor(http, T) { this.http = http; this.T = T; this.api = 'https://www.googleapis.com/youtube/v3'; this.key = this.channel = this.clock = ''; this.reset(); }
  reset() { this.uploads = this.video = null; }

  async ask(path) {
    const T = this.T; // the key goes in a header, so it never shows up in a URL
    const r = await this.http({ method: 'GET', url: this.api + path, headers: { 'X-Goog-Api-Key': this.key.trim() }, timeout: 12000 });
    if (!r.status) throw new Notice(T('Cannot reach YouTube. Trying again by itself.', 'Sem ligação ao YouTube. Volto a tentar sozinho.'));
    const t = r.body || '', has = x => t.includes(x);
    if (r.status >= 200 && r.status < 300) {
      try { return JSON.parse(t); } catch (e) { throw new Notice(T('YouTube sent an answer that could not be read.', 'O YouTube mandou uma resposta que não se consegue ler.')); }
    }
    if (has('API_KEY_INVALID') || has('keyInvalid') || has('API key not valid')) throw new Notice(T('The YouTube key is not valid. Copy it again.', 'A chave do YouTube não é válida. Copie-a outra vez.'));
    if (has('SERVICE_DISABLED') || has('accessNotConfigured')) throw new Notice(T('Enable the YouTube Data API v3 in the project of this key.', 'Falta ativar a YouTube Data API v3 no projeto desta chave.'));
    if (has('quotaExceeded') || has('rateLimitExceeded') || r.status === 429) throw new Notice(T('The free daily YouTube limit is used up. It comes back tomorrow.', 'O limite diário gratuito do YouTube acabou. Volta amanhã.'));
    if (has('API_KEY_') && has('BLOCKED')) throw new Notice(T('This key is restricted and cannot use the YouTube Data API.', 'Esta chave está restrita e não pode usar a YouTube Data API.'));
    const e = new Notice(T('YouTube answered with error ', 'O YouTube respondeu com o erro ') + r.status + '.'); e.status = r.status; throw e;
  }

  // One to three API units: the known stream first, then the newest uploads of the channel
  async read() {
    const T = this.T, direct = videoOf(this.channel);
    if (direct) this.video = direct;
    if (this.video) {
      const l = this.pick(await this.ask(VIDEO + this.video));
      if (l.live || direct) return l;
      this.video = null;
    }
    if (!this.uploads) {
      const c = channelOf(this.channel);
      if (!c) throw new Notice(T('Type the channel, for example @mychannel, or paste the stream link.', 'Escreva o canal, por exemplo @omeucanal, ou cole o link do direto.'));
      const i = (await this.ask('/channels?part=contentDetails&' + c)).items || [];
      if (!i.length) throw new Notice(T('That channel was not found on YouTube.', 'Não encontrei esse canal no YouTube.'));
      this.uploads = (((i[0].contentDetails || {}).relatedPlaylists) || {}).uploads;
      if (!this.uploads) throw new Notice(T('Cannot see the videos of that channel. Paste the stream link.', 'Não consigo ver os vídeos desse canal. Cole o link do direto.'));
    }
    let p;
    try { p = await this.ask('/playlistItems?part=contentDetails&maxResults=25&playlistId=' + this.uploads); }
    catch (e) { if (e.status === 404) return { live: false }; throw e; } // channel with no public videos
    const ids = (p.items || []).map(x => (x.contentDetails || {}).videoId).filter(Boolean);
    return ids.length ? this.pick(await this.ask(VIDEO + ids.join(','))) : { live: false };
  }
  pick(o) {
    for (const v of o.items || []) {
      const s = v.snippet || {}, d = v.liveStreamingDetails || {};
      if (s.liveBroadcastContent !== 'live' || d.actualEndTime) continue;
      this.video = v.id;
      return { live: true, title: s.title || '', viewers: /^\d+$/.test(d.concurrentViewers) ? Number(d.concurrentViewers) : null };
    }
    return { live: false };
  }

  address() {
    const s = (this.clock || '').trim().replace(/^https?:\/\//, '').replace(/^\/+|\/+$/g, '');
    if (!/^[\w.\-]+(:\d+)?$/.test(s)) throw new Notice(this.T("Type the clock's IP address or press Find.", 'Escreva o endereço IP do relógio ou carregue em Procurar.'));
    return s;
  }
  async call(method, path, body, quiet) {
    const T = this.T, s = this.address();
    const r = await this.http({ method, url: 'http://' + s + '/api/' + path, headers: body === undefined ? {} : { 'Content-Type': 'application/json' }, body, timeout: 8000 });
    if (!r.status) throw new Notice(T('The clock does not answer. Check that it is on and on the same network.', 'O relógio não responde. Veja se está ligado e na mesma rede.'));
    if (r.status === 401) throw new Notice(T('The clock asks for a password. Turn off its password in the clock settings.', 'O relógio pede uma palavra-passe. Desligue a palavra-passe nas definições do relógio.'));
    if ((r.status < 200 || r.status > 299) && !(quiet && r.status === 404)) throw new Notice(T('The clock refused the number, error ', 'O relógio recusou o número, erro ') + r.status + '.');
    return r;
  }
  /** true for AWTRIX NG, false for AWTRIX 3. Asked once for each address */
  async isNg() {
    const s = this.address();
    if (this.kind && this.kind.at === s) return this.kind.ng;
    const r = await this.http({ method: 'GET', url: 'http://' + s + '/api/v1/version', headers: {}, timeout: 8000 });
    if (!r.status) throw new Notice(this.T('The clock does not answer. Check that it is on and on the same network.', 'O relógio não responde. Veja se está ligado e na mesma rede.'));
    const ng = r.status === 401 || (r.status === 200 && r.body.includes('"version"'));
    this.kind = { at: s, ng };
    return ng;
  }
  async show(text, only) {
    if (await this.isNg()) {
      await this.call('PUT', 'v1/apps/pushed/viewertick', drawing(text, only, true));
      if (only) await this.call('PUT', 'v1/apps/active', '{"name":"viewertick"}');
    } else {
      await this.call('POST', 'custom?name=viewertick', drawing(text, only));
      if (only) await this.call('POST', 'switch', '{"name":"viewertick"}');
    }
  }
  async clear() {
    if (await this.isNg()) await this.call('DELETE', 'v1/apps/viewertick', undefined, true);
    else await this.call('POST', 'custom?name=viewertick', '');
  }
  /** The addresses where an AWTRIX 3 or AWTRIX NG clock answers */
  async find(targets) {
    const clock = r => r.status === 200 && r.body.includes('"uid"') && r.body.includes('"version"');
    const l = await Promise.all(targets.map(async ip => {
      const r = await this.http({ method: 'GET', url: 'http://' + ip + '/api/stats', headers: {}, timeout: 2500 });
      if (clock(r)) return ip;
      if (!r.status) return null; // nothing there
      return clock(await this.http({ method: 'GET', url: 'http://' + ip + '/api/v1/device', headers: {}, timeout: 2500 })) ? ip : null;
    }));
    return l.filter(Boolean);
  }
}
const all = { Core, Notice, videoOf, channelOf, short, drawing };
if (typeof module !== 'undefined') module.exports = all; else root.VT = all;
})(this);
