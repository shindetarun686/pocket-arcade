'use strict';

// Nuts and Bolts hint + bolt-through-hole review (2026-11-27). Plays Easy
// Level 1 in the web review build through real pointer input: one manual move
// captured frame by frame (shaft visible through the landing nut's hole), then
// taps Hint repeatedly and checks each hint plays one correct move by itself
// until the level is solved.
// Usage: node Tests/Capture-NutsHint.cjs [outputFolder]
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const out = path.resolve(process.argv[2] || path.join(__dirname, '../UIReview/nuts-hint-20261127'));
const messages = [], errors = [], shots = [];
let page, browser;
const TOP_INSET = 80; // PocketArcadeApp.RecordedTopInset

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
  while (Date.now() < end) { const match = messages.slice(start).find(predicate); if (match) return match; await page.waitForTimeout(40); }
  throw new Error('Expected Unity log was not emitted: ' + predicate);
}
async function shot(name) {
  const file = path.join(out, String(shots.length).padStart(2, '0') + '-' + name + '.png');
  await page.locator('canvas').screenshot({ path: file }); shots.push(path.basename(file));
}
function latestNuts() {
  const line = [...messages].reverse().find(l => l.includes('ReferenceNuts level='));
  const get = key => new RegExp(key + '=([^ ]*)').exec(line)[1];
  return { line, level: Number(get('level')), tubes: Number(get('tubes')), height: Number(get('height')), moves: Number(get('moves')),
    board: get('board').split('|').map(t => ({ locked: t.endsWith('L'), nuts: t.replace('L', '').split('').filter(Boolean).map(Number) })) };
}
function layout(state) {
  const [spacing, topY, boltHeight, rowDistance] = /geometry=([\d,]+)/.exec(state.line)[1].split(',').map(Number);
  const top = Math.floor(state.tubes / 2), bottom = state.tubes - top;
  return tube => {
    const row = tube < top ? 0 : 1, col = row ? tube - top : tube, inRow = row ? bottom : top;
    return { x: (720 - inRow * spacing) / 2 + col * spacing + spacing / 2, y: topY + row * rowDistance + boltHeight * .6 };
  };
}
// Breadth-first solve with whole-run moves (same rule as the model).
function solve(state) {
  const cap = state.height, usable = state.board.map((t, i) => t.locked ? -1 : i).filter(i => i >= 0);
  const start = state.board.map(t => t.nuts.slice());
  const key = s => s.map(t => t.join('')).join('|');
  const solved = s => s.every(t => t.length === 0 || (t.length === cap && t.every(c => c === t[0])));
  const queue = [[start, []]], seen = new Set([key(start)]);
  while (queue.length) {
    const [s, path] = queue.shift();
    if (solved(s)) return path;
    for (const a of usable) for (const b of usable) {
      if (a === b || !s[a].length || s[b].length >= cap) continue;
      const color = s[a][s[a].length - 1];
      if (s[b].length && s[b][s[b].length - 1] !== color) continue;
      const n = s.map(t => t.slice());
      while (n[a].length && n[a][n[a].length - 1] === color && n[b].length < cap) n[b].push(n[a].pop());
      const k = key(n); if (seen.has(k)) continue; seen.add(k); queue.push([n, path.concat([[a, b, s[a].length - n[a].length]])]);
    }
  }
  return null;
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const f of fs.readdirSync(out)) if (f.endsWith('.png')) fs.unlinkSync(path.join(out, f));
  browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const [vw, vh] = (process.env.NUTS_VIEW || '540x1209').split('x').map(Number);
  const context = await browser.newContext({ viewport: { width: vw, height: vh }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(l => l.includes('VideoReview screen=launcher games=43'), 0, 240000);
  await page.waitForTimeout(3500);
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(140);
  let marker = messages.length;
  await click(12 + 339 / 2, 252 + 339 * 800 / 624 / 2);
  await waitLog(l => l.includes('screen=setup') || l.includes('Setup'), marker, 6000).catch(() => {});
  await page.waitForTimeout(700);
  const { height } = await geometry();
  await click(90, 1009.5 * height / 1612); await page.waitForTimeout(250); // Easy stop
  marker = messages.length;
  await click(360, 1247 * height / 1612 + 68 * Math.max(.72, Math.min(1.12, height / 1612)));
  await waitLog(l => l.includes('ReferenceNuts level='), marker, 10000);
  await page.waitForTimeout(2600); // intro drop-in + praise cover
  let state = latestNuts();
  await shot('start');
  const at = layout(state), plan = solve(state);
  assert(plan && plan.length >= 2, 'Need a level with at least two moves: ' + state.line);
  // 1) Manual first move, frames through the screw-down.
  const [from, to] = plan[0];
  marker = messages.length;
  await click(at(from).x, at(from).y);
  await waitLog(l => l.includes('ReferenceNuts') && l.includes('selected=' + from + ' '), marker);
  await page.waitForTimeout(320); await shot('selected');
  marker = messages.length;
  await click(at(to).x, at(to).y);
  for (let f = 0; f < 10; f++) { await page.waitForTimeout(45); await shot('screw-down-' + String(f).padStart(2, '0')); }
  await waitLog(l => l.includes('ReferenceNuts') && l.includes('moves=1 ') && l.includes('busy=False'), marker, 6000);
  // 2) Hint until solved: each tap must log one hint and exactly one more move.
  const hintX = 410 + 53;
  let hintsUsed = 0;
  for (let i = 0; i < 40; i++) {
    state = latestNuts();
    if (state.level !== 1) break;
    const hintY = height - 188 + 53;
    marker = messages.length;
    await click(hintX, hintY);
    const hintLine = await waitLog(l => l.includes('ReferenceNuts hint from='), marker, 8000);
    hintsUsed++;
    if (hintsUsed === 1) { for (const t of [60, 160, 260, 360, 460, 600]) { await page.waitForTimeout(t === 60 ? 60 : 100 + (t === 600 ? 40 : 0)); await shot('hint1-' + String(t).padStart(3, '0') + 'ms'); } }
    const before = state.moves;
    const moved = await waitLog(l => l.includes('ReferenceNuts level=1 ') && l.includes('moves=' + (before + 1) + ' '), marker, 8000);
    const solvedNow = /board=/.test(moved) && latestNuts().board.every(t => t.nuts.length === 0 || (t.nuts.length === latestNuts().height && t.nuts.every(c => c === t.nuts[0])));
    if (solvedNow) { await page.waitForTimeout(900); await shot('hint-solved'); break; }
    await waitLog(l => l.includes('ReferenceNuts level=1 ') && l.includes('moves=' + (before + 1) + ' ') && l.includes('busy=False'), marker, 8000);
  }
  await waitLog(l => l.includes('ReferenceNuts level=2 '), 0, 10000);
  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, capturedUtc: new Date().toISOString(), firstMove: plan[0], hintsUsed, shots, errors,
    hintLines: messages.filter(l => l.includes('ReferenceNuts hint')),
    note: 'Actual WebGL review-build captures through pointer input. Not original-app frames.' }, null, 2));
  console.log('PASS: manual move + ' + hintsUsed + ' hint taps solved Level 1 (each hint = one automatic move). ' + shots.length + ' frames in ' + out + (errors.length ? ' errors: ' + errors.join(' / ') : ', zero browser errors'));
  await browser.close();
})().catch(async error => { console.error(error); console.error(messages.slice(-8).join('\n')); if (browser) await browser.close().catch(() => {}); process.exit(1); });
