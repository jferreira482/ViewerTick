// Tries the screens in a browser, as a person would see them, with a pretend live stream. Run "node fake.js" first, then "node visual.js".
// Needs Playwright with Chromium (npm i playwright). Pictures go to build/visual, to look at; the checks below decide pass or fail.
'use strict';
const fs = require('fs'), path = require('path');
let chromium; try { ({ chromium } = require('playwright')); } catch (e) { console.log('skipped: Playwright is not installed (npm i playwright)'); process.exit(0); }
const src = path.join(__dirname, '..', 'src'), out = path.join(__dirname, '..', 'build', 'visual'), look = fs.readFileSync(path.join(src, 'shared', 'look.js'), 'utf8');
let bad = 0; const ok = (n, b) => { if (!b) bad++; console.log((b ? 'ok    ' : 'FAIL  ') + n); };
fs.mkdirSync(out, { recursive: true });

// Stands in for the Mac and Android apps: answers the page's commands; web requests go through Node
function bridge(cfg) {
  window.__served = [];
  const answer = async q => {
    switch (q.cmd) {
      case 'load': return { settings: JSON.stringify(cfg.settings), key: cfg.key || '', desk: cfg.desk, port: 48765, api: 'http://127.0.0.1:8141/yt', autostart: !!cfg.key };
      case 'http': return await window.nodeHttp(JSON.stringify(q));
      case 'serve': window.__served.push(JSON.parse(q.json)[0]); return true;
      case 'neighbours': return ['127.0.0.1:8141'];
      default: return true;
    }
  };
  window.webkit = { messageHandlers: { vt: { postMessage: m => { const q = JSON.parse(m); answer(q).then(a => window.vtReply(q.id, a)); } } } };
  setInterval(() => window.vtTick && window.vtTick(), 500);
}
async function nodeHttp(j) {
  const q = JSON.parse(j);
  try { const r = await fetch(q.url, { method: q.method, headers: q.headers, body: q.body, signal: AbortSignal.timeout(q.timeout || 5000) }); return { status: r.status, body: await r.text() }; } catch (e) { return { status: 0, body: '' }; }
}
const fits = p => p.evaluate(() => document.documentElement.scrollWidth <= innerWidth && [...document.querySelectorAll('button,input,select,.pill')].filter(e => e.offsetParent).every(e => e.scrollWidth <= e.clientWidth + 1));
const small = p => p.evaluate(() => [...document.querySelectorAll('main:not([hidden]) button, main:not([hidden]) input, main:not([hidden]) select')].filter(e => e.offsetParent && !e.closest('.corners') && e.type !== 'checkbox' && e.getBoundingClientRect().height < 44).map(e => e.id || e.textContent));
const big = async p => { const s = await small(p); if (s.length) console.log('      too small to tap: ' + s.join(', ')); return !s.length; };

async function app(browser, name, cfg, width, check) {
  const p = await browser.newPage({ viewport: { width, height: 900 } });
  await p.exposeFunction('nodeHttp', nodeHttp); await p.addInitScript(bridge, cfg);
  await p.goto('file://' + path.join(src, 'shared', 'app.html')); await p.waitForSelector('#app:not([hidden]), #ask:not([hidden])');
  await check(p); await p.screenshot({ path: path.join(out, name + '.png'), fullPage: true }); await p.close();
}
async function overlay(browser, name, mode, data, check) {
  const p = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  await p.route('http://vt.test/**', r => r.request().url().endsWith('/data.json')
    ? r.fulfill({ contentType: 'application/json', body: JSON.stringify(data) })
    : r.fulfill({ contentType: 'text/html', body: fs.readFileSync(path.join(src, 'overlay.html'), 'utf8').replace('{MODE}', mode).replace('/*{LOOK}*/', look) }));
  await p.goto('http://vt.test/' + mode); await p.waitForTimeout(1500);
  await check(p); await p.screenshot({ path: path.join(out, name + '.png') }); await p.close();
}
const settings = (pt, more) => Object.assign({ accepted: true, pt, channel: '@omeucanal', clock: '127.0.0.1:8141', size: 'm', corner: 'tl' }, more);
const state = p => p.evaluate(() => document.body.dataset.state);

(async () => {
  const browser = await chromium.launch();
  await app(browser, 'consent', { settings: { accepted: false }, desk: true }, 460, async p => {
    ok('consent: asked before anything else', await p.isVisible('#ask') && !(await p.isVisible('#app')));
    ok('consent: buttons are easy to tap', await big(p));
  });
  for (const pt of [false, true]) {
    const l = pt ? 'pt' : 'en';
    await app(browser, 'setup-' + l, { settings: settings(pt, { channel: '', clock: '' }), desk: true }, 460, async p => {
      ok(l + ' setup: ready, nothing ticked yet', await state(p) === 'idle' && await p.locator('.done').count() === 0);
      await p.fill('#channel', '@omeucanal'); await p.fill('#clock', '127.0.0.1:8141');
      ok(l + ' setup: steps tick when filled', await p.locator('.done').count() === 2);
      ok(l + ' setup: nothing cut off', await fits(p)); ok(l + ' setup: buttons are easy to tap', await big(p));
    });
    await app(browser, 'live-' + l, { settings: settings(pt), key: 'boa', desk: true }, 460, async p => {
      await p.waitForFunction(() => document.body.dataset.state === 'live', null, { timeout: 15000 });
      ok(l + ' live: the number is shown in LED dots', /\d/.test(await p.getAttribute('#led', 'aria-label')) && await p.locator('#led circle').count() > 35);
      ok(l + ' live: the setup folds away', !(await p.isVisible('.setup')) && await p.isVisible('#summary'));
      ok(l + ' live: the picture gets the number', await p.evaluate(() => window.__served.some(s => s.state === 'live' && /\d/.test(s.viewers))));
      ok(l + ' live: nothing cut off', await fits(p));
    });
  }
  await app(browser, 'error', { settings: settings(true), key: 'ma', desk: true }, 460, async p => {
    await p.waitForFunction(() => document.body.dataset.state === 'error', null, { timeout: 15000 });
    ok('error: shown at the top, in the frame', await p.evaluate(() => { const s = document.getElementById('status'); return s.className === 'bad' && s.closest('.hero') && s.offsetParent && s.textContent.length > 5; }));
  });
  await app(browser, 'phone-live', { settings: settings(true), key: 'boa', desk: false }, 360, async p => {
    await p.waitForFunction(() => document.body.dataset.state === 'live', null, { timeout: 15000 });
    ok('phone: no picture buttons, a full screen button instead', !(await p.isVisible('#desk')) && await p.isVisible('#big'));
    ok('phone: nothing cut off at 360 px', await fits(p)); ok('phone: buttons are easy to tap', await big(p));
    await p.click('#big'); ok('phone: full screen shows the number', await p.isVisible('#full') && /\d/.test(await p.getAttribute('#fled', 'aria-label')));
  });
  const row = (viewers, st, more) => [Object.assign({ viewers, state: st, size: 'm', corner: 'tl', lang: 'pt' }, more)];
  await overlay(browser, 'picture-live', 'overlay', row('1234', 'live'), async p => {
    ok('picture live: the number shows', await p.isVisible('#box') && await p.locator('#box circle').count() > 35);
  });
  for (const st of ['stopped', 'offline', 'nocount', 'nolink'])
    await overlay(browser, 'picture-' + st, 'overlay', row('', st), async p => ok('picture ' + st + ': nothing on air', !(await p.isVisible('#box'))));
  await overlay(browser, 'picture-corner', 'overlay', row('1234', 'live', { corner: 'br', size: 'l' }), async p => {
    const b = await p.locator('#box').boundingBox(); ok('picture: goes to the corner chosen', b && b.x > 640 && b.y > 360);
  });
  await overlay(browser, 'panel-live', 'panel', row('1234', 'live'), async p => ok('panel live: the number shows', await p.locator('circle').count() > 35));
  await overlay(browser, 'panel-offline', 'panel', row('', 'offline'), async p => ok('panel waiting: says so in words', (await p.textContent('body')).trim().length > 3));
  await browser.close();
  console.log(bad ? bad + ' failed' : 'ALL OK'); console.log('pictures: ' + out); process.exit(bad);
})();
