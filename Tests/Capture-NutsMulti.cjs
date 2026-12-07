'use strict';

// Plays Nuts and Bolts Easy Level 1 in the web review build through real
// pointer input and saves timed captures of the move, bolt-complete, win and
// next-level stages for side-by-side review with the user's recording.
// Usage: node Tests/Capture-NutsFlow.cjs [outputFolder]
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const out = path.resolve(process.argv[2] || path.join(__dirname, '../UIReview/nuts-multi-move-20261126'));
const messages = [], errors = [], shots = [];
let page, browser;

async function geometry() {
  const bounds = await page.locator('canvas').boundingBox();
  return { bounds, height: 720 * bounds.height / bounds.width };
}
async function click(x, y) {
  const { bounds } = await geometry();
  await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + y * bounds.width / 720);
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
  browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const [vw, vh] = (process.env.NUTS_VIEW || '700x1000').split('x').map(Number);
  const context = await browser.newContext({ viewport: { width: vw, height: vh }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(l => l.includes('VideoReview screen=launcher games=43'), 0, 240000);
  await page.waitForTimeout(3500);
  // Nuts and Bolts is the first launcher card.
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(140);
  await click(12 + 339 / 2, 252 + 339 * 800 / 624 / 2); await page.waitForTimeout(500);
  let { height } = await geometry(); const scale = Math.max(.72, Math.min(1.5, height / 1612));
  await click(90, 1009.5 * height / 1612); await page.waitForTimeout(250); // Easy stop (5-stop slider)
  let marker = messages.length;
  await click(360, 1247 * height / 1612 + 68 * Math.max(.72, Math.min(1.12, height / 1612)));
  await waitLog(l => l.includes('ReferenceNuts level='), marker);
  await page.waitForTimeout(600);
  let state = latestNuts();
  assert(state.moves === 0, 'Level 1 must start fresh for this capture (moves=' + state.moves + ')');
  await shot('level1-start');
  const at = layout(state), plan = solve(state);
  assert(plan && plan.length, 'No solution found for ' + state.line);
  let capturedMulti = false;
  for (let i = 0; i < plan.length; i++) {
    const [from, to, amount] = plan[i], last = i === plan.length - 1;
    marker = messages.length;
    await click(at(from).x, at(from).y);
    await waitLog(l => l.includes('ReferenceNuts') && l.includes('selected=' + from + ' '), marker);
    await page.waitForTimeout(260);
    if (i === 0) await shot('selected-lift');
    const moveAt = messages.length;
    await click(at(to).x, at(to).y);
    if (amount > 1 && !capturedMulti) { capturedMulti = true; for (let f = 0; f < 12; f++) { await page.waitForTimeout(90); await shot('multi-' + amount + '-nuts-' + String(f).padStart(2, '0')); } }
    else { await page.waitForTimeout(300); if (i === 0) await shot('single-flight'); }
    // After the final move the screen stays busy for the celebration.
    await waitLog(l => l.includes('ReferenceNuts') && l.includes('moves=' + (i + 1) + ' ') && (last || l.includes('busy=False')), moveAt);
    const now = latestNuts(), done = now.board[to].nuts.length === now.height && now.board[to].nuts.every(c => c === now.board[to].nuts[0]);
    if (last) {
      let previous = 0;
      for (const t of [80, 400, 750, 1000, 1250, 1500, 1800, 2150, 2450, 2750, 3050, 3400, 3800, 4300]) {
        await page.waitForTimeout(t - previous); previous = t;
        await shot('win-' + String(t).padStart(4, '0') + 'ms');
      }
    } else if (done) {
      await page.waitForTimeout(60); await shot('bolt-complete-a'); await page.waitForTimeout(260); await shot('bolt-complete-b');
    }
  }
  await waitLog(l => l.includes('ReferenceNuts level=2 '), 0, 8000);
  state = latestNuts();
  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, capturedUtc: new Date().toISOString(), plan, level2: state.line, shots, errors,
    note: 'Actual WebGL review-build captures through pointer input. Not original-app frames.' }, null, 2));
  console.log('Captured ' + shots.length + ' frames to ' + out + (errors.length ? ' with errors: ' + errors.join(' / ') : ' with zero browser errors'));
  await browser.close();
})().catch(async error => { console.error(error); if (browser) await browser.close().catch(() => {}); process.exit(1); });
