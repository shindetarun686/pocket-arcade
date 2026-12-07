'use strict';

// Opens Pointers (Medium, the recorded tier) in the web review build, then
// captures: start, a hinted pointer, its rainbow exit, and a blocked tap
// (red bump + heart loss). Actual WebGL captures, not original frames.
// Usage: node Tests/Capture-PointersFlow.cjs [outputFolder]
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const out = path.resolve(process.argv[2] || path.join(__dirname, '../UIReview/howto-complete-proposal/in-game'));
const messages = [], errors = [], shots = [];
let page, browser;

function decode(png) {
  let width, height, channels; const chunks = [];
  for (let at = 8; at < png.length;) {
    const length = png.readUInt32BE(at), type = png.toString('ascii', at + 4, at + 8), data = png.subarray(at + 8, at + 8 + length);
    if (type === 'IHDR') { width = data.readUInt32BE(0); height = data.readUInt32BE(4); channels = data[9] === 6 ? 4 : 3; }
    if (type === 'IDAT') chunks.push(data); at += length + 12;
  }
  const raw = zlib.inflateSync(Buffer.concat(chunks)), stride = width * channels, px = Buffer.alloc(height * stride);
  const paeth = (a, b, c) => { const p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c); return pa <= pb && pa <= pc ? a : pb <= pc ? b : c; };
  for (let y = 0; y < height; y++) for (let x = 0; x < stride; x++) {
    const f = raw[y * (stride + 1)], i = y * stride + x, a = x >= channels ? px[i - channels] : 0, b = y ? px[i - stride] : 0, c = y && x >= channels ? px[i - stride - channels] : 0;
    px[i] = (raw[y * (stride + 1) + x + 1] + (f === 0 ? 0 : f === 1 ? a : f === 2 ? b : f === 3 ? (a + b) >> 1 : paeth(a, b, c))) & 255;
  }
  return { width, height, channels, px };
}
async function geometry() { const bounds = await page.locator('canvas').boundingBox(); return { bounds, height: 720 * bounds.height / bounds.width }; }
async function click(x, y) { const { bounds } = await geometry(); await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + y * bounds.width / 720); }
async function waitLog(predicate, start = 0, timeout = 8000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { const m = messages.slice(start).find(predicate); if (m) return m; await page.waitForTimeout(40); }
  throw new Error('Expected Unity log was not emitted');
}
async function shot(name) {
  const file = path.join(out, String(shots.length).padStart(2, '0') + '-' + name + '.png');
  const png = await page.locator('canvas').screenshot({ path: file }); shots.push(path.basename(file)); return decode(png);
}
// Centroid (in 720-wide units) of pixels close to a colour inside the board area.
function find(image, rgb, tolerance, top) {
  let sx = 0, sy = 0, n = 0; const scale = 720 / image.width;
  for (let y = Math.floor(top / scale); y < image.height * .85; y += 1) for (let x = 0; x < image.width; x += 1) {
    const i = (y * image.width + x) * image.channels;
    if (Math.abs(image.px[i] - rgb[0]) + Math.abs(image.px[i + 1] - rgb[1]) + Math.abs(image.px[i + 2] - rgb[2]) < tolerance) { sx += x; sy += y; n++; }
  }
  return n ? { x: sx / n * scale, y: sy / n * scale, n } : null;
}
function samples(image, rgb, tolerance, top) {
  const list = [], scale = 720 / image.width;
  for (let y = Math.floor(top / scale); y < image.height * .85; y += 3) for (let x = 0; x < image.width; x += 3) {
    const i = (y * image.width + x) * image.channels;
    if (Math.abs(image.px[i] - rgb[0]) + Math.abs(image.px[i + 1] - rgb[1]) + Math.abs(image.px[i + 2] - rgb[2]) < tolerance) list.push({ x: x * scale, y: y * scale });
  }
  return list;
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const f of fs.readdirSync(out)) if (f.endsWith('.png')) fs.unlinkSync(path.join(out, f));
  browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  page = await (await browser.newContext({ viewport: { width: 700, height: 1000 }, deviceScaleFactor: 1 })).newPage();
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { messages.push(m.type() + ': ' + m.text()); if (m.type() === 'error') errors.push(m.text()); });
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(l => l.includes('VideoReview screen=launcher games=20'), 0, 240000);
  await page.waitForTimeout(3500);
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(140);
  const cardHeight = 339 * 800 / 624;
  await click(12 + 339 / 2, 252 + cardHeight + 18 + cardHeight / 2); await page.waitForTimeout(600);
  const { height } = await geometry(), scale = Math.max(.72, Math.min(1.5, height / 1612));
  await click(45 + 60 * scale, height * .591 + 60 * scale); await page.waitForTimeout(250);   // Easy
  // "?" help on the setup screen, right of Play.
  await click(652, height * .773 + 69 * scale); await page.waitForTimeout(700);
  await shot('howto-page1');
  const fit = Math.min(1, (height - 40) / 1242), top = (height - 1242 * fit) / 2, left = 6 + 708 * (1 - fit) / 2;
  await click(left + 594 * fit, top + 1155 * fit); await page.waitForTimeout(400);
  await shot('howto-page2');
  await click(left + 354 * fit, top + 1165 * fit); await page.waitForTimeout(400);
  let marker = messages.length;
  await click(360, height * .773 + 69 * scale);
  await waitLog(l => l.includes('ReferencePointers level='), marker, 10000);
  await page.waitForTimeout(800);
  let praised = false;
  for (let k = 0; k < 90 && !praised; k++) {
    await click(650, height - 212); await page.waitForTimeout(250);
    const img = await shot('solve-' + k);
    fs.unlinkSync(path.join(out, shots.pop()));
    const blue = samples(img, [30, 140, 230], 60, 360);
    if (!blue.length) { await page.waitForTimeout(900); const done = await shot('level-complete-a'); praised = true; await page.waitForTimeout(500); await shot('level-complete-b'); break; }
    const t = blue[Math.floor(blue.length / 2)];
    await click(t.x, t.y); await page.waitForTimeout(1150);
    const check = await shot('check-' + k);
    const probe = (Math.floor(check.height * .27) * check.width + 6) * check.channels;
    if (check.px[probe + 1] < 200) { praised = true; fs.renameSync(path.join(out, shots[shots.length - 1]), path.join(out, 'level-complete.png')); shots[shots.length - 1] = 'level-complete.png'; break; }
    fs.unlinkSync(path.join(out, shots.pop()));
  }
  console.log('Captured ' + shots.join(', ') + (errors.length ? ' errors: ' + errors.join(' / ') : ' zero browser errors'));
  await browser.close();
})().catch(async error => { console.error(error); if (browser) await browser.close().catch(() => {}); process.exit(1); });
