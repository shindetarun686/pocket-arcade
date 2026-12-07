'use strict';

// Dominoes / Pool review captures (2026-11-27, table agent). Drives the web
// review build through real pointer input and saves canvas screenshots:
// setup, table start, aiming / selecting, a shot or play with its score
// effect, the bot turn, the round card and (time permitting) the end screen.
// Usage: node Tests/Capture-TableGames.cjs domino|pool [outputFolder] [maxSeconds]
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const game = process.argv[2] || 'domino';
const out = path.resolve(process.argv[3] || path.join(__dirname, '../UIReview/table-games-20261127/' + game));
const budget = Number(process.argv[4] || 300) * 1000;
const messages = [], errors = [], shots = [];
let page, browser;
const TOP_INSET = 80; // PocketArcadeApp.RecordedTopInset
const started = Date.now();

const source = path.resolve(__dirname, '../Assets/Scripts');
const catalog = fs.readFileSync(path.join(source, 'PocketArcadeApp.Catalog.cs'), 'utf8');
const titles = Object.fromEntries([...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(m => [m[1], m[2]]));
const reference = fs.readFileSync(path.join(source, 'PocketArcadeApp.VideoReview.cs'), 'utf8');
const order = [...(reference.match(/LauncherOriginalOrder = \{([^}]+)\}/) || reference.match(/string\[\] order = \{([^}]+)\}/))[1].matchAll(/"([^"]+)"/g)]
  .map(m => m[1]).filter(id => titles[id]);
const GAMES = Object.keys(titles).length;

async function geometry() {
  const bounds = await page.locator('canvas').boundingBox();
  return { bounds, height: 720 * bounds.height / bounds.width + TOP_INSET };
}
async function toScreen(x, y) { const { bounds } = await geometry(); return [bounds.x + x * bounds.width / 720, bounds.y + (y - TOP_INSET) * bounds.width / 720]; }
async function click(x, y) { const [sx, sy] = await toScreen(x, y); await page.mouse.click(sx, sy); }
async function waitLog(predicate, start = 0, timeout = 8000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { const match = messages.slice(start).find(predicate); if (match) return match; await page.waitForTimeout(40); }
  throw new Error('Expected Unity log was not emitted: ' + predicate);
}
async function shot(name) {
  const file = path.join(out, String(shots.length).padStart(2, '0') + '-' + name + '.png');
  await page.locator('canvas').screenshot({ path: file }); shots.push(path.basename(file));
}
function latest(tag) { return [...messages].reverse().find(l => l.includes(tag + ' ')); }
function field(line, key) { const m = new RegExp(key + '=([^ ]*)').exec(line || ''); return m ? m[1] : null; }

async function enterCard(index) {
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(140);
  const { height } = await geometry(), viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const rows = Math.ceil(GAMES / 2), range = rows * cardHeight + (rows - 1) * 18 + 64 - viewport, center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) { steps++; y = center - Math.min(range, steps * viewport * .85); assert(steps < 14); }
  for (let n = 0; n < steps; n++) { await page.keyboard.press('PageDown'); await page.waitForTimeout(90); }
  await click(12 + index % 2 * 357 + 339 / 2, y); await page.waitForTimeout(500);
}
async function setDifficulty(index, versus) {
  const { height } = await geometry(), f = height / 1612;
  await click(173.5 + 186.5 * index, (versus ? 1001.5 : 1009.5) * f); await page.waitForTimeout(200);
}
async function play(versus) {
  const { height } = await geometry(), f = height / 1612, s = Math.max(.72, Math.min(1.12, f));
  await click(360, versus ? 1180 * f + 71 * s : 1247 * f + 68 * s);
}

// ---- Dominoes ----
async function domino() {
  const { height: H } = await geometry();
  let marker = messages.length;
  await play(false);
  await waitLog(l => l.includes('ReferenceDomino open'), marker, 10000);
  await page.waitForTimeout(900); await shot('table-start');
  let scoredShot = false, botShot = false, rounds = 0, plays = 0;
  while (Date.now() - started < budget) {
    const line = latest('ReferenceDomino');
    const turn = field(line, 'turn');
    if (turn === 'over') break;
    if (turn === 'roundover' || /roundend|matchend/.test(line)) {
      await page.waitForTimeout(700); await shot('round-card-' + (++rounds));
      if (/matchend/.test(latest('ReferenceDomino') || '') || field(latest('ReferenceDomino'), 'winner') !== '-1') {
        marker = messages.length; await click(360, H / 2 + 225); await page.waitForTimeout(1200); await shot('end-screen'); break;
      }
      marker = messages.length; await click(360, H / 2 + 225);
      await waitLog(l => l.includes('ReferenceDomino nextround'), marker, 5000).catch(() => {});
      await page.waitForTimeout(800); continue;
    }
    if (turn === 'bot') {
      if (!botShot) { await page.waitForTimeout(250); await shot('bot-turn'); botShot = true; }
      await page.waitForTimeout(300); continue;
    }
    if (turn !== 'you' || !/ReferenceDomino (turn|open)/.test(line)) { await page.waitForTimeout(200); continue; }
    // Find a playable hand tile: tap until a selection is logged.
    const n = Number(field(line, 'hand'));
    const unit = Math.min(74, 680 / Math.max(1, n) - 8), pitch = unit + 8;
    let selected = false;
    for (let i = 0; i < n && !selected; i++) {
      marker = messages.length;
      const x = 360 + (i - (n - 1) / 2) * pitch;
      await click(x, H - 232);
      selected = !!(await waitLog(l => l.includes('ReferenceDomino select='), marker, 450).catch(() => null));
      if (selected) {
        await page.waitForTimeout(250);
        if (plays === 0) await shot('selected-spots');
        marker = messages.length;
        await click(x, H - 232 - 26);           // second tap on the lifted tile plays its first spot
        const played = await waitLog(l => l.includes('ReferenceDomino play points='), marker, 3000).catch(() => null);
        if (played) {
          plays++;
          const pts = Number(field(played, 'points'));
          if (plays === 1) { await page.waitForTimeout(200); await shot('tile-flying'); }
          if (pts > 0 && !scoredShot) { await page.waitForTimeout(450); await shot('score-points-' + pts); scoredShot = true; }
        }
      }
    }
    await page.waitForTimeout(400);
  }
  return { plays, rounds, scoredShot, botShot };
}

// ---- Pool ----
function poolGeometry(H) {
  const k = Math.min((720 - 24 - 72 - 10) / 21, (H - 262 - 36) / 38.6);
  const tableW = 21 * k, left = (720 - 72 - 10 - tableW) / 2;
  return { k, cx: left + tableW / 2, cy: 262 + (H - 262 - 36) / 2 };
}
async function drag(points, frames) {
  const first = await toScreen(points[0][0], points[0][1]);
  await page.mouse.move(first[0], first[1]); await page.mouse.down();
  for (let i = 1; i < points.length; i++) { const p = await toScreen(points[i][0], points[i][1]); await page.mouse.move(p[0], p[1], { steps: 6 }); await page.waitForTimeout(40); }
  if (frames) await frames();
  await page.mouse.up();
}
async function pool() {
  const { height: H } = await geometry();
  let marker = messages.length;
  await play(true);
  await waitLog(l => l.includes('ReferencePool open'), marker, 10000);
  await page.waitForTimeout(900); await shot('table-start');
  const g = poolGeometry(H);
  let shotsTaken = 0, potShot = false, botShot = false;
  while (Date.now() - started < budget && shotsTaken < 14) {
    const line = latest('ReferencePool');
    if (field(line, 'turn') === 'over' || /ReferencePool result/.test(line)) { await page.waitForTimeout(1600); await shot('end-screen'); break; }
    if (field(line, 'turn') === 'bot') { if (!botShot) { await page.waitForTimeout(500); await shot('bot-turn'); botShot = true; } await page.waitForTimeout(300); continue; }
    if (!/ReferencePool (turn|open)/.test(line)) { await page.waitForTimeout(200); continue; }
    // Read the white ball position from the shot log is not available: aim from the cue spot area.
    const cueX = g.cx, cueY = g.cy + 8.864 * g.k;
    const angle = shotsTaken === 0 ? 0 : (shotsTaken % 2 ? .25 : -.2);
    marker = messages.length;
    await drag([[cueX + Math.sin(angle) * 80, cueY + 80], [cueX + Math.sin(angle) * 140, cueY + 160], [cueX + Math.sin(angle) * 220, cueY + 300]], async () => {
      if (shotsTaken === 0) await shot('aiming-classic');
    });
    const fired = await waitLog(l => l.includes('ReferencePool shot'), marker, 2000).catch(() => null);
    if (!fired) { await page.waitForTimeout(300); continue; }
    shotsTaken++;
    if (shotsTaken === 1) for (const t of [120, 260, 500]) { await page.waitForTimeout(t === 120 ? 120 : t - 120); await shot('break-' + t + 'ms'); }
    const resolved = await waitLog(l => l.includes('ReferencePool resolved'), marker, 20000).catch(() => null);
    if (resolved && !potShot && /event=potted/.test(resolved)) { await shot('after-pot'); potShot = true; }
    if (resolved && /event=foul/.test(resolved)) { await page.waitForTimeout(150); await shot('foul-banner'); }
    await page.waitForTimeout(500);
  }
  return { shotsTaken, potShot, botShot };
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
  await waitLog(l => l.includes('VideoReview screen=launcher games=' + GAMES), 0, 240000);
  await page.waitForTimeout(3500);
  const id = game === 'pool' ? '3_POOL' : '107_DOMINO';
  const index = order.indexOf(id);
  assert(index >= 0, 'Not in launcher order: ' + id);
  await enterCard(index);
  await waitLog(l => l.includes('ReferenceLobby id=' + id), 0, 6000).catch(() => {});
  await page.waitForTimeout(600); await shot('setup');
  await setDifficulty(1, game === 'pool'); await shot('setup-medium');
  const result = game === 'pool' ? await pool() : await domino();
  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, game, capturedUtc: new Date().toISOString(), result, shots, errors,
    lines: messages.filter(l => l.includes('Reference' + (game === 'pool' ? 'Pool' : 'Domino'))).slice(-80),
    note: 'Actual WebGL review-build captures through pointer input. Not original-app frames.' }, null, 2));
  console.log('DONE ' + game + ' ' + JSON.stringify(result) + ' ' + shots.length + ' frames in ' + out + (errors.length ? ' errors: ' + errors.slice(0, 3).join(' / ') : ', zero browser errors'));
  await browser.close();
})().catch(async error => { console.error(error); console.error(messages.slice(-10).join('\n')); if (browser) await browser.close().catch(() => {}); process.exit(1); });
