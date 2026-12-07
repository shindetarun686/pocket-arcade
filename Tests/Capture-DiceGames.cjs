'use strict';

// Backgammon / Ludo / Yatzy review captures (2026-11-27). Opens each game from
// the launcher through real pointer input in the web review build and captures
// setup, game settings, board start, a roll, a selection / move, a bot turn and
// (Yatzy) a full game to the end screen. Not original-app frames.
// Usage: node Tests/Capture-DiceGames.cjs [outputFolder] [ids comma list]
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const out = path.resolve(process.argv[2] || path.join(__dirname, '../UIReview/dice-review-20261127/before'));
const only = (process.argv[3] || '87_BACKGAMMON,70_LUDO,71_YAZY').split(',');
const messages = [], errors = [], shots = [];
let page, browser;
const TOP_INSET = 80;
const source = path.resolve(__dirname, '../Assets/Scripts');
const catalog = fs.readFileSync(path.join(source, 'PocketArcadeApp.Catalog.cs'), 'utf8');
const titles = Object.fromEntries([...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(m => [m[1], m[2]]));
const GAMES = Object.keys(titles).length;
const reference = fs.readFileSync(path.join(source, 'PocketArcadeApp.VideoReview.cs'), 'utf8');
const order = [...reference.match(/LauncherOriginalOrder = \{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(m => m[1]).filter(g => titles[g]);

async function geometry() {
  const bounds = await page.locator('canvas').boundingBox();
  return { bounds, height: 720 * bounds.height / bounds.width + TOP_INSET };
}
async function click(x, y) {
  const { bounds } = await geometry();
  await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + (y - TOP_INSET) * bounds.width / 720);
}
async function waitLog(predicate, start = 0, timeout = 8000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { const m = messages.slice(start).find(predicate); if (m) return m; await page.waitForTimeout(40); }
  throw new Error('Expected Unity log was not emitted: ' + predicate + ' | ' + messages.slice(-6).join(' || '));
}
async function shot(name) {
  const file = path.join(out, String(shots.length).padStart(2, '0') + '-' + name + '.png');
  await page.locator('canvas').screenshot({ path: file }); shots.push(path.basename(file));
}
function last(prefix) { return [...messages].reverse().find(l => l.includes(prefix)) || ''; }
function field(line, key) { const m = new RegExp(' ' + key + '=([^ ]*)').exec(line); return m ? m[1] : null; }
async function enterCard(index) {
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(160);
  const { height } = await geometry(), viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const rows = Math.ceil(GAMES / 2), range = rows * cardHeight + (rows - 1) * 18 + 64 - viewport, center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) { steps++; y = center - Math.min(range, steps * viewport * .85); }
  for (let n = 0; n < steps; n++) { await page.keyboard.press('PageDown'); await page.waitForTimeout(90); }
  await click(12 + index % 2 * 357 + 339 / 2, y); await page.waitForTimeout(700);
}
async function openSetup(id) {
  const marker = messages.length;
  await enterCard(order.indexOf(id));
  await waitLog(l => l.includes('ReferenceLobby id=' + id), marker, 6000).catch(() => {});
  await page.waitForTimeout(900);
}
async function play(vsBot, gamePrefix) {
  const { height } = await geometry(), f = height / 1612, s = Math.max(.72, Math.min(1.12, f));
  await click(173.5, 1001.5 * f); await page.waitForTimeout(250); // Easy
  const marker = messages.length;
  await click(360, vsBot ? 1180 * f + 71 * s : 1382 * f + 70 * s);
  await waitLog(l => l.includes(gamePrefix + ' enter'), marker, 10000);
  await page.waitForTimeout(1300);
}
async function back() { await click(66, 160); await page.waitForTimeout(900); }

// ---- per game ----
async function ludo() {
  await openSetup('70_LUDO'); await shot('ludo-setup');
  const { height } = await geometry(), f = height / 1612;
  await click(654.5, 160 * f); await page.waitForTimeout(900); await shot('ludo-settings');
  await click(654.5, 160 * f); await page.waitForTimeout(700);
  await play(true, 'ReferenceLudo'); await shot('ludo-start');
  // Geometry of PocketArcadeApp.ReferenceLudo.cs (2026-11-30 match pass).
  const H = height, cell = Math.min(720 / 16.4, (H - 236 - 40) / 20.8), cyBoard = Math.max(H / 2, 236 + 10.4 * cell);
  const slotY = cyBoard + 9.25 * cell;
  for (let turn = 0; turn < 6; turn++) {
    const marker = messages.length;
    await waitLog(l => l.includes('ReferenceLudo turn') && l.includes('turn=you'), Math.max(0, marker - 40), 25000);
    await page.waitForTimeout(500);
    await click(360 + 52 * 2.69, slotY);
    await waitLog(l => l.includes('ReferenceLudo roll'), marker, 4000);
    await page.waitForTimeout(450); if (turn < 2) await shot('ludo-roll-' + turn);
    await page.waitForTimeout(900); if (turn < 2) await shot('ludo-after-roll-' + turn);
    if (turn === 1) { await page.waitForTimeout(700); await shot('ludo-bot-turn'); }
  }
  await shot('ludo-later');
  await back(); await play(false, 'ReferenceLudo'); await shot('ludo-friend-start'); await back();
}
async function backgammon() {
  await openSetup('87_BACKGAMMON'); await shot('bg-setup');
  await play(true, 'ReferenceBackgammon'); await shot('bg-start');
  const { height } = await geometry(), H = height;
  // Geometry of PocketArcadeApp.ReferenceBackgammon.cs (2026-11-30 match pass).
  const u = Math.min(720 / 13.4, (H - 236 - 24) / 18.05), cy = Math.max(H / 2, 236 + 7.95 * u);
  const pointX = a => a <= 6 ? 6.7 - a : a <= 12 ? 6.3 - a : a <= 18 ? a - 18.7 : a - 18.3;
  let marker = messages.length;
  await waitLog(l => l.includes('ReferenceBackgammon turn'), 0, 8000);
  if (last('ReferenceBackgammon turn').includes('turn=you')) {
    await page.waitForTimeout(400);
    await click(360, cy + 9.057 * u - 4);
    await waitLog(l => l.includes('ReferenceBackgammon roll'), marker, 4000);
    await page.waitForTimeout(150); await shot('bg-roll-mid');
    await page.waitForTimeout(700); await shot('bg-rolled');
    // Select the first red point that reacts.
    for (const a of [24, 13, 8, 6]) {
      marker = messages.length;
      await click(360 + pointX(a) * u, cy - (a >= 13 ? 1 : -1) * 3.3 * u); await page.waitForTimeout(500);
      if (messages.slice(marker).some(l => l.includes('ReferenceBackgammon select') || l.includes('ReferenceBackgammon step'))) break;
    }
    await shot('bg-selected');
  }
  await page.waitForTimeout(6000); await shot('bg-later');
  await back(); await play(false, 'ReferenceBackgammon'); await shot('bg-friend-start'); await back();
}
async function yatzy() {
  await openSetup('71_YAZY'); await shot('yatzy-setup');
  const { height } = await geometry(), f = height / 1612, H = height;
  await click(654.5, 160 * f); await page.waitForTimeout(900); await shot('yatzy-settings');
  await click(654.5, 160 * f); await page.waitForTimeout(700);
  await play(true, 'ReferenceYatzy'); await shot('yatzy-start');
  // Geometry of PocketArcadeApp.ReferenceYatzy.cs (2026-11-30 match pass).
  const u = Math.min(720 / 16.4, (H - 236 - 24) / 27.6), cy = Math.max(H / 2, 236 + 12.65 * u), diceY = cy + 8.3 * u;
  const frame = 14.28 * u / 264, buttonsH = Math.max(96, 46.5 * frame);
  const buttonsY = Math.min(H - buttonsH - 26, Math.max(diceY + 1.9 * u, H / 2 + .3833 * H - buttonsH / 2));
  const rollX = Math.max(24, 360 - 137 * frame), rollW = 360 + 47 * frame - rollX;
  const rowYs = [10.85, 8.23, 5.61, 2.98, .36, -2.26];
  const boxAt = c => c <= 5 ? [360 - 3.86 * u, cy - rowYs[c] * u] : [360 + 3.86 * u, cy - (c - 6 < 6 ? rowYs[c - 6] : -4.69) * u];
  for (let round = 0; round < 14; round++) {
    let marker = messages.length;
    try { await waitLog(l => l.includes('ReferenceYatzy turn') && l.includes('turn=you') || l.includes('ReferenceYatzy end'), Math.max(0, marker - 30), 30000); }
    catch (e) { break; }
    if (last('ReferenceYatzy').includes('ReferenceYatzy end')) break;
    if (/turn=over/.test(last('ReferenceYatzy turn'))) break;
    await page.waitForTimeout(400);
    marker = messages.length;
    await click(rollX + rollW / 2, buttonsY + buttonsH / 2);
    await waitLog(l => l.includes('ReferenceYatzy roll'), marker, 4000); await page.waitForTimeout(900);
    if (round === 0) { await shot('yatzy-rolled'); await click(360 - 2 * 3.08 * u, diceY); await page.waitForTimeout(250); await shot('yatzy-keep'); }
    const line = last('ReferenceYatzy roll'), sheet = field(line, 'sheet').split('|')[0].split(',').map(Number);
    const open = sheet.findIndex(v => v < 0);
    await click(...boxAt(open)); await page.waitForTimeout(250);
    if (round === 0) await shot('yatzy-picked');
    marker = messages.length;
    await click(360 + 96 * frame, buttonsY + buttonsH / 2);
    await waitLog(l => l.includes('ReferenceYatzy score'), marker, 4000);
    if (round === 0) { await page.waitForTimeout(1500); await shot('yatzy-bot-turn'); }
  }
  await page.waitForTimeout(2500); await shot('yatzy-end');
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const f of fs.readdirSync(out)) if (f.endsWith('.png')) fs.unlinkSync(path.join(out, f));
  browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const context = await browser.newContext({ viewport: { width: 540, height: 1209 }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(l => l.includes('VideoReview screen=launcher'), 0, 240000);
  await page.waitForTimeout(3500);
  const runs = { '87_BACKGAMMON': backgammon, '70_LUDO': ludo, '71_YAZY': yatzy };
  const failures = [];
  for (const id of only) {
    try { await runs[id](); } catch (e) { failures.push(id + ': ' + e.message); await shot(id + '-failure').catch(() => {}); await back().catch(() => {}); await back().catch(() => {}); }
  }
  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, capturedUtc: new Date().toISOString(), shots, failures, errors,
    gameLines: messages.filter(l => /Reference(Ludo|Backgammon|Yatzy) /.test(l)).slice(-400),
    note: 'Actual WebGL review-build captures through pointer input. Not original-app frames.' }, null, 2));
  console.log((failures.length ? 'PARTIAL: ' + failures.join(' / ') : 'PASS') + ': ' + shots.length + ' frames in ' + out + (errors.length ? ' errors: ' + errors.slice(0, 3).join(' / ') : ', zero browser errors'));
  await browser.close();
})().catch(async error => { console.error(error); console.error(messages.slice(-8).join('\n')); if (browser) await browser.close().catch(() => {}); process.exit(1); });
