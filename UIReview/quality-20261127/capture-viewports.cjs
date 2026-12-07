'use strict';
// Captures the LIVE web demo at several device viewports (template aspect lock
// removed via request interception so the Unity canvas fills the viewport,
// like a phone). Usage: node capture-viewports.cjs <outDir> [viewports] [games]
const proj = 'C:/Users/shind/Downloads/com.JindoBlu.OfflineGames/PocketArcadeOffline';
const { chromium } = require(proj + '/Demo/node_modules/playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const out = path.resolve(process.argv[2]);
const viewports = (process.argv[3] || '360x640,360x800,390x844,412x915,480x1152,768x1024,800x1280').split(',').map(v => v.split('x').map(Number));
const order = ['118_RINGSORT', '154_QUEENS', '141_ARROWS', '125_AMAZE', '158_SHIKAKU', '152_MATCHINGNUMBERS',
  '116_BLOCKBLAST', '110_UNBLOCKME', '132_SLOPE', '108_FILL2', '139_TOWER', '99_WATERSORT', '108_FILL',
  '134_SPADES', '109_SPIDERETTE', '109_SPIDERSOLITAIRE', '105_DARTS', '115_NUMBERDROP', '111_NUMBERSUMS',
  '83_2248', '102_CARDPARTY', '92_FLOW', '93_FREECELL', '58_SOLITAIRE', '59_SUDOKU', '98_HEARTS',
  '117_REVERSI', '64_TAPMATCH', '73_2048', '44_CONNECT4', '4_TRIS', '74_WORDLE', '80_MINESWEEPER',
  '76_HANGMAN', '78_SIMON', '79_SNAKE2', '81_CHESSPUZZLE', '49_MEMORY', '60_SLIDINGPUZZLE', '1_PINGPONG',
  '62_BLOCKPUZZLE', '57_DOTSBOXES', '67_MANCALA'];
const games = (process.argv[4] || '118_RINGSORT,116_BLOCKBLAST,99_WATERSORT,109_SPIDERETTE,59_SUDOKU,44_CONNECT4,74_WORDLE,60_SLIDINGPUZZLE').split(',');
const setupInfo = Object.fromEntries([...fs.readFileSync(proj + '/Assets/Scripts/PocketArcadeApp.SetupScreenData.cs', 'utf8')
  .matchAll(/d\["([^"]+)"\] = new SetupScreenInfo\((\d), (true|false)/g)].map(m => [m[1], { tiers: +m[2], versus: m[3] === 'true' }]));
const COLUMN = Number(process.env.COLUMN_ASPECT || 1.5); // live build threshold (new code: 1.76)
const TOP_INSET = 80;
const messages = [], errors = [], log = [];
let page;

async function geometry() {
  const b = await page.locator('canvas').boundingBox();
  const column = b.height < b.width * COLUMN;
  const k = column ? b.height / 1280 : b.width / 720;          // CSS px per 720-ref unit
  const left = column ? (b.width - 720 * k) / 2 : 0;
  return { b, k, left, column, height: b.height / k + TOP_INSET };
}
async function click(x, y) {
  const g = await geometry();
  await page.mouse.click(g.b.x + g.left + x * g.k, g.b.y + (y - TOP_INSET) * g.k);
}
async function waitLog(pred, start = 0, timeout = 8000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { const m = messages.slice(start).find(pred); if (m) return m; await page.waitForTimeout(60); }
  throw new Error('log not seen: ' + pred);
}
async function shot(name) {
  const file = path.join(out, name + '.png');
  await page.screenshot({ path: file }); log.push(name); return file;
}
async function enterCard(index) {
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(160);
  const { height } = await geometry(), viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const rows = 22, range = rows * cardHeight + (rows - 1) * 18 + 64 - viewport, center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) { steps++; y = center - Math.min(range, steps * viewport * .85); if (steps > 14) throw new Error('scroll'); }
  for (let n = 0; n < steps; n++) { await page.keyboard.press('PageDown'); await page.waitForTimeout(100); }
  await click(12 + index % 2 * 357 + 339 / 2, y); await page.waitForTimeout(450);
}
async function backToMenu(confirm) {
  const marker = messages.length;
  await click(67, 159); await page.waitForTimeout(350);
  if (confirm) { const g = await geometry(); await click(506, 1068 + (g.height - 1612) * .35 + 60); await page.waitForTimeout(350); }
  const end = Date.now() + 3000; let where = null;
  while (Date.now() < end && !where) {
    const recent = messages.slice(marker);
    if (recent.some(l => l.includes('VideoReview screen=launcher'))) where = 'menu';
    else if (recent.some(l => l.includes('ReferenceLobby id='))) where = 'setup';
    else await page.waitForTimeout(80);
  }
  if (where !== 'menu') { const { height } = await geometry(); await page.waitForTimeout(400); await click(67, height * .068 + 49); }
  await waitLog(l => l.includes('VideoReview screen=launcher'), marker, 10000); await page.waitForTimeout(200);
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const [w0, h0] = viewports[0];
  const context = await browser.newContext({ viewport: { width: w0, height: h0 }, deviceScaleFactor: Number(process.env.DPR || 1) });
  page = await context.newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  await page.route(url, async route => {
    const response = await route.fetch(); let html = await response.text();
    html = html.replace('</style>', 'header{display:none!important}#player{height:100dvh!important;width:100vw!important;max-width:none!important;aspect-ratio:auto!important}</style>');
    await route.fulfill({ response, body: html, headers: { ...response.headers(), 'content-type': 'text/html' } });
  });
  await page.goto(url, { timeout: 60000 });
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(l => l.includes('VideoReview screen=launcher'), 0, 240000);
  await page.waitForTimeout(1500);
  for (const [w, h] of viewports) {
    const tag = w + 'x' + h;
    await page.setViewportSize({ width: w, height: h }); await page.waitForTimeout(700);
    // Rebuild the launcher at the new size: settings -> back.
    let marker = messages.length;
    await click(66, 155); await waitLog(l => l.includes('VideoReview screen=settings'), marker).catch(() => {});
    await page.waitForTimeout(500); await shot(tag + '-settings');
    marker = messages.length; await click(66, 155);
    await waitLog(l => l.includes('VideoReview screen=launcher'), marker, 10000).catch(() => {});
    await page.waitForTimeout(500); await shot(tag + '-menu');
    for (const id of games) {
      const index = order.indexOf(id); const info = setupInfo[id] || { tiers: 5, versus: false };
      try {
        await enterCard(index); await page.waitForTimeout(250);
        if (id === games[0] || id === '44_CONNECT4') await shot(tag + '-setup-' + id);
        const { height } = await geometry(); const f = height / 1612, s = Math.max(.72, Math.min(1.12, f));
        await click(360, info.versus ? 1180 * f + 71 * s : 1247 * f + 68 * s); await page.waitForTimeout(1100);
        await shot(tag + '-game-' + id);
        await backToMenu(id === '60_SLIDINGPUZZLE');
      } catch (e) {
        log.push('FAIL ' + tag + ' ' + id + ': ' + e.message);
        // Recover: try confirm YES (sliding), then back.
        const { height } = await geometry();
        await click(506, 1068 + (height - 1612) * .5 + 60).catch(() => {}); await page.waitForTimeout(500);
        await backToMenu().catch(() => {});
      }
    }
  }
  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, viewports, games, columnAspect: COLUMN, shots: log, errors: [...new Set(errors)].slice(0, 30), lastLogs: messages.slice(-30) }, null, 1));
  await browser.close();
  console.log('done', log.length, 'shots', errors.length, 'errors');
})().catch(e => { console.error(e); process.exitCode = 1; });
