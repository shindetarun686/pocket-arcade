'use strict';

// Focused browser verification for the 2026-12-01 original-runtime evidence
// pass. Captures the actual Unity WebGL canvas; these are reconstruction frames,
// not original-APK evidence.
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const url = process.env.POCKET_ARCADE_EVIDENCE_URL || 'http://127.0.0.1:4181/';
const out = path.resolve(__dirname, '../UIReview/runtime-evidence-pass-20261201');
const source = path.resolve(__dirname, '../Assets/Scripts');
const catalog = fs.readFileSync(path.join(source, 'PocketArcadeApp.Catalog.cs'), 'utf8');
const titles = Object.fromEntries([...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(m => [m[1], m[2]]));
const reference = fs.readFileSync(path.join(source, 'PocketArcadeApp.VideoReview.cs'), 'utf8');
const order = [...reference.match(/LauncherOriginalOrder = \{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(m => m[1]).filter(id => titles[id]);
const messages = [], errors = [], shots = [];
const TOP_INSET = 80;
let browser, page;

async function geometry() {
  const bounds = await page.locator('canvas').boundingBox();
  assert(bounds && bounds.width > 200 && bounds.height > 500);
  return { bounds, height: 720 * bounds.height / bounds.width + TOP_INSET };
}
async function click(x, y) {
  const { bounds } = await geometry();
  await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + (y - TOP_INSET) * bounds.width / 720);
}
async function waitLog(predicate, start = 0, timeout = 12000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) {
    const found = messages.slice(start).find(predicate); if (found) return found;
    await page.waitForTimeout(60);
  }
  throw new Error('Expected log not seen; last=' + messages.slice(-8).join(' | '));
}
async function shot(name) {
  const file = path.join(out, name + '.png');
  await page.locator('canvas').screenshot({ path: file }); shots.push(path.basename(file));
}
async function enterCard(id) {
  const index = order.indexOf(id); assert(index >= 0, id + ' missing from launcher');
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(160);
  const { height } = await geometry(), viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const rows = Math.ceil(order.length / 2), range = rows * cardHeight + (rows - 1) * 18 + 64 - viewport;
  const center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) { steps++; y = center - Math.min(range, steps * viewport * .85); assert(steps < 16); }
  for (let n = 0; n < steps; n++) { await page.keyboard.press('PageDown'); await page.waitForTimeout(100); }
  const marker = messages.length;
  await click(12 + index % 2 * 357 + 339 / 2, y);
  await waitLog(line => line.includes('ReferenceLobby id=' + id), marker);
  await page.waitForTimeout(800);
}
async function newPage() {
  const context = await browser.newContext({ viewport: { width: 540, height: 1209 }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(line => line.includes('VideoReview screen=launcher'), 0, 240000);
  await page.waitForTimeout(1800);
  return context;
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });

  let context = await newPage();
  await enterCard('145_GUESS_THE_PERSON');
  await shot('guess-person-setup-after');
  // Opening the verified gear must dismiss/persist the first-use pointer.
  let marker = messages.length; await click(654.5, 160 * (await geometry()).height / 1612);
  await waitLog(line => line.includes('ReferenceGameSettings') || line.includes('VideoReview screen=settings'), marker);
  await page.waitForTimeout(500); await shot('guess-person-settings-after');
  await context.close();

  context = await newPage();
  await enterCard('136_SNAKES');
  await shot('snakes-setup-after');
  const { height } = await geometry(), f = height / 1612, s = Math.max(.72, Math.min(1.12, f));
  marker = messages.length; await click(360, 1247 * f + 68 * s);
  await waitLog(line => line.includes('ReferenceSnakes tier='), marker);
  await page.waitForTimeout(900); await shot('snakes-gameplay-after');
  // Hold a fixed heading until the arena edge or another snake ends the run.
  await page.locator('canvas').focus();
  const end = Date.now() + 30000;
  while (Date.now() < end && !messages.some(line => line.includes('ReferenceSnakes tier=') && line.includes('dead=True'))) {
    await page.keyboard.down('ArrowRight'); await page.waitForTimeout(900); await page.keyboard.up('ArrowRight');
  }
  await waitLog(line => line.includes('ReferenceSnakes tier=') && line.includes('dead=True'), marker, 5000);
  await page.waitForTimeout(1900); await shot('snakes-save-me-after');
  // Save Me resumes the same run; the model log returns to dead=False.
  marker = messages.length; await click(469, 1118 + (height - 1612) * .5);
  await waitLog(line => line.includes('ReferenceSnakes tier=') && line.includes('dead=False'), marker, 5000);
  await page.waitForTimeout(500); await shot('snakes-revived-after');
  await context.close();

  fs.writeFileSync(path.join(out, 'capture-log.json'), JSON.stringify({ url, capturedUtc: new Date().toISOString(), shots, errors: [...new Set(errors)],
    checks: ['Guess setup and settings route rendered', 'Snakes setup and gameplay rendered', 'Snakes death showed Save Me offer', 'Save Me resumed a live non-dead run'],
    note: 'Actual reconstructed WebGL frames. Original reference remains under original-bluestacks-20261201.' }, null, 2));
  assert.equal(errors.length, 0, errors.join('\n'));
  console.log('PASS: runtime evidence pass, ' + shots.length + ' screenshots.');
  await browser.close();
})().catch(async error => { console.error(error); if (browser) await browser.close().catch(() => {}); process.exit(1); });
