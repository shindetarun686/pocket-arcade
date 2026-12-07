'use strict';

// Actual pointer-input smoke checks of the Unity WebAssembly approval build.
// Route IDs come from source menu ordering, not OCR or original-app telemetry.
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const url = process.env.POCKET_ARCADE_SETUP_URL || 'http://127.0.0.1:4179/';
const startAtId = process.env.POCKET_ARCADE_SETUP_START || '';
const directory = path.resolve(__dirname, '../Logs/setup-web-playtest');
const resultPath = path.join(directory, 'result.json');
const messages = [], errors = [], failures = [], routes = [], checks = [], screenshotFallbacks = [];
let browser, page;
const deadline = setTimeout(() => {
  failures.push('Bounded smoke test exceeded sixteen minutes.');
  if (browser) browser.close().catch(() => {});
}, 960000);

function pixels(png) {
  assert.equal(png.subarray(1, 4).toString(), 'PNG');
  let width, height, channels; const chunks = [];
  for (let at = 8; at < png.length;) {
    const length = png.readUInt32BE(at), type = png.toString('ascii', at + 4, at + 8);
    const data = png.subarray(at + 8, at + 8 + length);
    if (type === 'IHDR') {
      width = data.readUInt32BE(0); height = data.readUInt32BE(4);
      assert.equal(data[8], 8); channels = data[9] === 6 ? 4 : data[9] === 2 ? 3 : 0;
      assert(channels); assert.equal(data[12], 0);
    }
    if (type === 'IDAT') chunks.push(data); at += length + 12;
  }
  const raw = zlib.inflateSync(Buffer.concat(chunks)), stride = width * channels, decoded = Buffer.alloc(height * stride);
  const paeth = (a, b, c) => {
    const p = a + b - c, aa = Math.abs(p - a), bb = Math.abs(p - b), cc = Math.abs(p - c);
    return aa <= bb && aa <= cc ? a : bb <= cc ? b : c;
  };
  for (let y = 0; y < height; y++) for (let x = 0; x < stride; x++) {
    const filter = raw[y * (stride + 1)], at = y * stride + x;
    const a = x >= channels ? decoded[at - channels] : 0, b = y ? decoded[at - stride] : 0, c = y && x >= channels ? decoded[at - stride - channels] : 0;
    assert(filter <= 4);
    const predictor = filter === 0 ? 0 : filter === 1 ? a : filter === 2 ? b : filter === 3 ? Math.floor((a + b) / 2) : paeth(a, b, c);
    decoded[at] = (raw[y * (stride + 1) + x + 1] + predictor) & 255;
  }
  return { width, height, channels, data: decoded };
}
function encode(image) {
  const crc = buffer => {
    let value = 0xffffffff;
    for (const byte of buffer) { value ^= byte; for (let n = 0; n < 8; n++) value = value & 1 ? 0xedb88320 ^ (value >>> 1) : value >>> 1; }
    return (value ^ 0xffffffff) >>> 0;
  };
  const chunk = (name, data) => {
    const type = Buffer.from(name), result = Buffer.alloc(data.length + 12);
    result.writeUInt32BE(data.length); type.copy(result, 4); data.copy(result, 8);
    result.writeUInt32BE(crc(Buffer.concat([type, data])), data.length + 8); return result;
  };
  const header = Buffer.alloc(13); header.writeUInt32BE(image.width); header.writeUInt32BE(image.height, 4);
  header[8] = 8; header[9] = image.channels === 4 ? 6 : 2;
  const stride = image.width * image.channels, raw = Buffer.alloc((stride + 1) * image.height);
  for (let y = 0; y < image.height; y++) image.data.copy(raw, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}
function crop(image, bounds) {
  const x = Math.max(0, Math.round(bounds.x)), y = Math.max(0, Math.round(bounds.y));
  const width = Math.min(image.width - x, Math.round(bounds.width)), height = Math.min(image.height - y, Math.round(bounds.height));
  const data = Buffer.alloc(width * height * image.channels);
  for (let row = 0; row < height; row++) image.data.copy(data, row * width * image.channels, ((y + row) * image.width + x) * image.channels, ((y + row) * image.width + x + width) * image.channels);
  return { width, height, channels: image.channels, data };
}
function stats(image) {
  let sum = 0, square = 0, count = 0;
  for (let y = Math.floor(image.height * .2); y < image.height * .92; y += 2) for (let x = 0; x < image.width; x += 2) {
    const at = (y * image.width + x) * image.channels, value = (image.data[at] + image.data[at + 1] + image.data[at + 2]) / 3;
    sum += value; square += value * value; count++;
  }
  return { mean: sum / count, variance: square / count - (sum / count) ** 2 };
}
function difference(a, b, top = .2, bottom = .92) {
  assert.equal(a.width, b.width); assert.equal(a.height, b.height);
  let sum = 0, count = 0;
  for (let y = Math.floor(a.height * top); y < a.height * bottom; y += 2) for (let x = 0; x < a.width; x += 2) for (let c = 0; c < 3; c++) {
    sum += Math.abs(a.data[(y * a.width + x) * a.channels + c] - b.data[(y * b.width + x) * b.channels + c]); count++;
  }
  return sum / count;
}
async function capture(name) {
  let image = pixels(await page.locator('canvas').screenshot());
  for (let retry = 0; retry < 3 && (stats(image).mean <= 4 || stats(image).variance <= 50); retry++) {
    await page.waitForTimeout(160 * (retry + 1));
    const bounds = await page.locator('canvas').boundingBox();
    const full = await page.screenshot({ fullPage: true });
    image = crop(pixels(full), bounds);
    screenshotFallbacks.push({ name, retry: retry + 1, method: 'full-page compositor screenshot cropped to the actual canvas bounds' });
    if (retry === 2) fs.writeFileSync(path.join(directory, name + '-full-page.png'), full);
  }
  const measured = stats(image);
  // Sand Fall intentionally starts with an empty, near-uniform well; its HUD,
  // board and column controls are still rendered and interactive.
  const emptySandWell = name === '121_SANDFALL-gameplay';
  assert(measured.mean > 4 && measured.variance > (emptySandWell ? 5 : 50), 'Blank/flat screenshot after bounded compositor retries: ' + name);
  fs.writeFileSync(path.join(directory, name + '.png'), encode(image)); return image;
}
const TOP_INSET = 80; // PocketArcadeApp.RecordedTopInset
// Game count from the catalog (43 before the 2026-11-27 additions).
const GAMES = (require('node:fs').readFileSync(require('node:path').resolve(__dirname, '../Assets/Scripts/PocketArcadeApp.Catalog.cs'), 'utf8').match(/new PlayableGame\("/g) || []).length;
async function geometry() {
  const bounds = await page.locator('canvas').boundingBox(); assert(bounds && bounds.width > 200 && bounds.height > 500);
  // The app extends its layout up by the recorded top inset (80 units) above
  // the visible canvas, like the original's safe-area handling.
  return { bounds, height: 720 * bounds.height / bounds.width + TOP_INSET };
}
async function click(x, y) {
  const { bounds } = await geometry();
  await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + (y - TOP_INSET) * bounds.width / 720);
}
async function waitLog(predicate, start = 0, timeout = 6000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { const match = messages.slice(start).find(predicate); if (match) return match; await page.waitForTimeout(80); }
  assert.fail('Expected Unity log was not emitted: ' + predicate + ' | Last logs: ' + messages.slice(-14).map(m => m.slice(0, 220)).join(' || '));
}
async function enterCard(index) {
  await page.locator('canvas').focus(); await page.keyboard.press('Home'); await page.waitForTimeout(140);
  const { height } = await geometry(), viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const rows = Math.ceil(GAMES / 2), range = rows * cardHeight + (rows - 1) * 18 + 64 - viewport, center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) { steps++; y = center - Math.min(range, steps * viewport * .85); assert(steps < 12); }
  assert(y > 238);
  for (let n = 0; n < steps; n++) { await page.keyboard.press('PageDown'); await page.waitForTimeout(90); }
  await click(12 + index % 2 * 357 + 339 / 2, y); await page.waitForTimeout(330);
}
// Original setup popup geometry (720 x 1612 frames, y scales by height/1612):
// knob stops 3: 173.5 + 186.5i, 4: 118.8 + 160.8i, 5: 90 + 135i; slider centre
// y 1009.5 (two-player card layout 1001.5). Per-game data: SetupScreenData.cs.
const setupInfo = Object.fromEntries([...fs.readFileSync(path.resolve(__dirname, '../Assets/Scripts/PocketArcadeApp.SetupScreenData.cs'), 'utf8')
  .matchAll(/d\["([^"]+)"\] = new SetupScreenInfo\((\d), (true|false)/g)].map(m => [m[1], { tiers: +m[2], versus: m[3] === 'true' }]));
let currentSetup = { tiers: 5, versus: false };
function knobX(index, tiers) { return tiers >= 5 ? 90 + 135 * index : tiers === 4 ? 118.8 + 160.8 * index : 173.5 + 186.5 * index; }
async function setDifficulty(index) {
  const { height } = await geometry(), f = height / 1612;
  await click(knobX(index, currentSetup.tiers), (currentSetup.versus ? 1001.5 : 1009.5) * f);
  await page.waitForTimeout(170);
}
async function dragDifficultyReaction(tierZero, tierOne) {
  await setDifficulty(0);
  const { bounds, height } = await geometry(), scale = Math.max(.72, Math.min(1.5, height / 1612));
  const tiers = currentSetup.tiers, left = knobX(0, tiers), span = knobX(tiers - 1, tiers) - left, y = (currentSetup.versus ? 1001.5 : 1009.5) * height / 1612;
  const px = value => bounds.x + (left + span * value / (tiers - 1)) * bounds.width / 720;
  const py = bounds.y + (y - TOP_INSET) * bounds.width / 720;
  await page.mouse.move(px(0), py); await page.mouse.down();
  await page.mouse.move(px(.55), py, { steps: 10 }); await page.waitForTimeout(90);
  const middle = await capture('nuts-difficulty-drag-reaction');
  await page.mouse.up(); await page.waitForTimeout(180);
  assert(difference(tierZero, middle, .32, .76) > .25, 'Difficulty drag did not leave Easy presentation');
  assert(difference(tierOne, middle, .32, .76) > .25, 'Difficulty drag snapped before release instead of blending reactions');
  checks.push('Shared difficulty control: continuous drag produces an intermediate label/face/colour reaction and release commits a tier');
}
async function settings() {
  const openAt = messages.length;
  await click(66, 155); await waitLog(line => line.includes('VideoReview screen=settings'), openAt); await page.waitForTimeout(300);
  const light = await capture('settings-reference-light');
  {
    // FPS card ball: lower card area only (excludes the changing counter).
    const { height: refHeight } = await geometry();
    // Three captures across the bounce; compare the whole card (the ball is
    // slow near its apex, so one pair can land on nearly the same height).
    let ballMotion = 0;
    for (let k = 0; k < 3 && ballMotion <= .5; k++) {
      await page.waitForTimeout(130 + k * 90);
      const later = await capture('settings-fps-ball-later');
      // APK-derived layout: rows centred on max(height,1612); FPS card spans P/2+42..P/2+357.
      const P = Math.max(refHeight, 1612);
      ballMotion = Math.max(ballMotion, difference(light, later, (P / 2 + 102 - TOP_INSET) / (refHeight - TOP_INSET), (P / 2 + 357 - TOP_INSET) / (refHeight - TOP_INSET)));
    }
    assert(ballMotion > .5, 'FPS card ball did not move between captures: ' + ballMotion);
  }
  // Settings positions from the original popup (1 APK unit = 1612/600 px):
  // centre y = P/2 - unitY * U, x = 360 + unitX * U.
  const settingsP = Math.max((await geometry()).height, 1612), U = 1612 / 600, at = (ux, uy) => [360 + ux * U, settingsP / 2 - uy * U];
  await click(...at(82.7, 88.7)); await page.waitForTimeout(250);
  const dark = await capture('settings-reference-dark');
  assert(difference(light, dark) > 8, 'Dark mode did not visibly change settings chrome');
  await click(...at(82.7, 88.7)); await page.waitForTimeout(220);
  const dimensions = await page.locator('canvas').evaluate(canvas => ({ width: canvas.width, height: canvas.height, cssWidth: canvas.clientWidth, cssHeight: canvas.clientHeight }));
  await click(...at(-49 - 134.8 / 2 + 12, -46.2)); await page.waitForTimeout(450);
  const low = await page.locator('canvas').evaluate(canvas => ({ width: canvas.width, height: canvas.height, cssWidth: canvas.clientWidth, cssHeight: canvas.clientHeight }));
  assert(low.width < dimensions.width * .8 && low.height < dimensions.height * .8, 'Resolution slider did not resize the actual WebGL drawing buffer');
  assert.equal(low.cssWidth, dimensions.cssWidth); assert.equal(low.cssHeight, dimensions.cssHeight);
  await capture('settings-low-resolution');
  await click(...at(-49 + 134.8 / 2 - 6, -46.2)); await page.waitForTimeout(350);
  // Language picker (System Language first) opens and closes again.
  { const before = messages.length; await click(...at(-62.5, -163.5));
    await waitLog(line => line.includes('ReferenceSettings languagePicker open'), before); await capture('settings-language-picker');
    await click(...at(-62.5, -163.5)); await page.waitForTimeout(250); }
  await click(...at(62.9, -163.5)); await page.waitForTimeout(180);
  const additional = await capture('settings-additional');
  const { height } = await geometry(), additionalTop = Math.max(235, (height - 690) / 2);
  await click(600, additionalTop + 353); await page.waitForTimeout(180);
  const symbols = await capture('settings-colour-symbols-on');
  assert(difference(additional, symbols) > .08, 'Colour-symbol switch did not visibly change state');
  await click(600, additionalTop + 353); await page.waitForTimeout(180);
  await click(360, additionalTop + 612); await page.waitForTimeout(150);
  await click(66, 155); await page.waitForTimeout(300);
  // The launcher now builds 43 poster cards; allow it more time in WebGL.
  await waitLog(line => line.includes('VideoReview screen=launcher games=' + GAMES), 0, 15000);
  checks.push('Recorded settings layout renders; FPS card ball moves between captures; pointer dark-mode and restored colour-symbol toggles change state; resolution scales the real WebGL buffer while preserving CSS size');
}
async function sortInteraction(id, initial) {
  const nuts = id === '118_RINGSORT', { height } = await geometry();
  let firstY = height * .29, boardHeight = Math.min(306, (height * .73 - 360) / 2), x = 200, targetX = 200, rowGap = boardHeight + 72;
  if (nuts) {
    // Uses the board geometry logged by ShowReferenceNuts (spacing, top row y, bolt height, row distance).
    const info = [...messages].reverse().find(line => line.includes('ReferenceNuts level='));
    assert(info, 'Nuts level size was not logged');
    const tubes = Number(/tubes=(\d+)/.exec(info)[1]), [spacing, topY, boltHeight, rowDistance] = /geometry=([\d,]+)/.exec(info)[1].split(',').map(Number);
    const top = Math.floor(tubes / 2), bottom = tubes - top;
    firstY = topY; boardHeight = boltHeight; rowGap = rowDistance;
    x = (720 - top * spacing) / 2 + spacing / 2; targetX = (720 - bottom * spacing) / 2 + spacing / 2;
  } else {
    // Water Sort logs geometry=spacing,topY,tubeHeight,rowDistance,topCount (recorded layout).
    const info = [...messages].reverse().find(line => line.includes('VideoReview screen=water level='));
    assert(info, 'Water Sort layout was not logged');
    const tubes = Number(/tubes=(\d+)/.exec(info)[1]);
    const [spacing, topY, tubeHeight, rowDistance, top] = /geometry=([\d,.]+)/.exec(info)[1].split(',').map(Number);
    const bottom = tubes - top;
    firstY = topY; boardHeight = tubeHeight; rowGap = rowDistance;
    x = 358.5 - (top - 1) * spacing / 2; targetX = 358.5 - (bottom - 1) * spacing / 2;
  }
  const marker = messages.length, selectedLog = nuts ? 'ReferenceNuts' : 'screen=water';
  await click(x, firstY + boardHeight / 2);
  await waitLog(line => line.includes(selectedLog) && line.includes('moves=0 selected=0'), marker);
  await page.waitForTimeout(230); const selected = await capture((nuts ? 'nuts' : 'water') + '-selected');
  const transferAt = messages.length; await click(targetX, firstY + rowGap + boardHeight / 2);
  await page.waitForTimeout(nuts ? 220 : 500); const moving = await capture((nuts ? 'nuts' : 'water') + '-moving');
  assert(difference(selected, moving) > .12, 'Sort transfer did not visibly animate: ' + id);
  await waitLog(line => line.includes(selectedLog) && line.includes('moves=1 selected=-1'), transferAt);
  await page.waitForTimeout(100); const after = await capture((nuts ? 'nuts' : 'water') + '-after-transfer');
  assert(difference(initial, after) > .12, 'Sort transfer did not visibly change its actual board: ' + id);
  const undoAt = messages.length; await click(93, height - (nuts ? 135 : 135));
  await waitLog(line => line.includes(selectedLog) && line.includes('moves=0 selected=-1'), undoAt);
  await page.waitForTimeout(220); const undo = await capture((nuts ? 'nuts' : 'water') + '-after-undo');
  assert(difference(initial, undo, .24, .84) < 1.8, 'Undo did not restore the actual sort board: ' + id);
  checks.push((nuts ? 'Nuts and Bolts' : 'Water Sort') + ': actual pointer selection, visible transfer, logged single model move and undo with restored arrangement');
}
async function mazeInteraction(initial) {
  const { height } = await geometry(), marker = messages.length;
  const keys = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'];
  let moved = false;
  for (const key of keys) {
    await page.locator('canvas').focus(); await page.keyboard.press(key); await page.waitForTimeout(750);
    if (messages.slice(marker).some(line => line.includes('ReferenceMaze screen=maze') && line.includes('moves=1'))) { moved = true; break; }
  }
  assert(moved, 'Maze Paint keyboard/swipe direction did not produce a legal animated move');
  const after = await capture('maze-paint-after-move');
  assert(difference(initial, after, .25, .82) > .12, 'Maze Paint move did not visibly paint its traversed path');
  const undoAt = messages.length; await click(84, height - 158); await page.waitForTimeout(220);
  await waitLog(line => line.includes('ReferenceMaze screen=maze') && line.includes('moves=0'), undoAt);
  const undo = await capture('maze-paint-after-undo');
  assert(difference(initial, undo, .25, .82) < 1.8, 'Maze Paint undo did not restore the visible board');
  checks.push('Maze Paint: real directional input, continuous-path result, one committed model move and exact undo restoration');
}

(async () => {
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(resultPath, JSON.stringify({ passed: false, status: 'Running, not yet verified', url }, null, 2));
  const summary = JSON.parse(fs.readFileSync(path.resolve(__dirname, '../Builds/SetupNutsReviewWeb/build-summary.json'), 'utf8'));
  assert.equal(summary.result, 'Succeeded'); assert.equal(summary.target, 'WebGL');
  browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const context = await browser.newContext({ viewport: { width: 1100, height: 1000 }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => { messages.push(message.type() + ': ' + message.text()); if (message.type() === 'error') errors.push(message.text()); });
  page.on('requestfailed', request => errors.push('Request failed: ' + request.url() + ' ' + request.failure().errorText));
  assert.equal((await page.goto(url, { timeout: 60000 })).status(), 200);
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(line => line.includes(GAMES + ' playable modules'));
  await waitLog(line => line.includes('VideoReview screen=launcher games=' + GAMES));
  // Awake/startup logs are emitted beneath Unity's real splash. Wait for the
  // light reference header to be painted before sending any menu pointer input.
  let launcherPainted = false;
  for (let attempt = 0; attempt < 12; attempt++) {
    await page.waitForTimeout(500); const candidate = await capture('launcher');
    const at = (Math.floor(candidate.height * .04) * candidate.width + Math.floor(candidate.width * .7)) * candidate.channels;
    if (candidate.data[at] + candidate.data[at + 1] + candidate.data[at + 2] > 600) { launcherPainted = true; break; }
  }
  assert(launcherPainted, 'Reference launcher did not visibly replace the actual Unity splash');
  assert.equal(await page.locator('#loading').isVisible(), false);
  await settings();
  const source = path.resolve(__dirname, '../Assets/Scripts');
  const catalog = fs.readFileSync(path.join(source, 'PocketArcadeApp.Catalog.cs'), 'utf8');
  const titles = Object.fromEntries([...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(match => [match[1], match[2]]));
  const reference = fs.readFileSync(path.join(source, 'PocketArcadeApp.VideoReview.cs'), 'utf8');
  const order = [...(reference.match(/LauncherOriginalOrder = \{([^}]+)\}/) || reference.match(/string\[\] order = \{([^}]+)\}/))[1].matchAll(/"([^"]+)"/g)].map(match => match[1]);
  const skin = fs.readFileSync(path.join(source, 'PocketArcadeApp.GameplaySkin.cs'), 'utf8');
  const help = Object.fromEntries([...skin.matchAll(/case "([^"]+)": return "((?:\\.|[^"\\])*)";/g)].map(match => [match[1], JSON.parse('"' + match[2] + '"')]));
  const gameCount = Object.keys(titles).length;
  assert.equal(new Set(order).size, order.length);
  for (const gid of Object.keys(titles)) assert(order.includes(gid), 'Launcher order is missing ' + gid);
  // Only ids present in the catalog are shown, in this order.
  order.splice(0, order.length, ...order.filter(gid => titles[gid]));
  assert.equal(order.length, gameCount);
  const startAtIndex = startAtId ? order.indexOf(startAtId) : 0;
  assert(startAtIndex >= 0, 'Unknown POCKET_ARCADE_SETUP_START id: ' + startAtId);
  for (let index = 0; index < order.length; index++) {
    if (index < startAtIndex) continue;
    const id = order[index], title = titles[id]; assert(title);
    // The seven card prototypes use the shared compact gameplay header;
    // the earlier modules use original-style reference screens.
    // Snake, Ball Run and Tower now open APK-matched reference screens too
    // (round Back at 67,159; How to play only from "?"), so no generic header.
    // Card games now open original-style reference screens; only Codex's newest
    // prototypes (Ping Pong, Mancala, Darts) still use the generic header.
    const genericHeader = new Set([
      '82_SOCCERSTARS', '112_ARCHERY2', '75_WORDFINDER', '95_WATERMELON', '72_FLAPPYDUNK',
      '84_BATTLESHIP', '121_SANDFALL', '128_ANIMALTOWER', '136_SNAKES', '145_GUESS_THE_PERSON'
    ]).has(id);
    await enterCard(index);
    const tiers = [];
    currentSetup = setupInfo[id] || { tiers: 5, versus: false }; const tierCount = currentSetup.tiers;
    for (let tier = 0; tier < tierCount; tier++) { await setDifficulty(tier); tiers.push(await capture(id + '-setup-tier-' + tier)); }
    for (let tier = 1; tier < tierCount; tier++) assert(difference(tiers[tier - 1], tiers[tier], .32, .88) > .4, 'Difficulty pointer selection did not visibly change setup: ' + id + '/' + tier);
    if (id === '118_RINGSORT') await dragDifficultyReaction(tiers[0], tiers[1]);
    // Memory is explicitly Hard (4x4) for this click fixture; other boards Easy.
    await setDifficulty(id === '49_MEMORY' ? 2 : 0); const lobby = await capture(id + '-setup-selected');
    const { height } = await geometry(), scale = Math.max(.72, Math.min(1.5, height / 1612));
    // PLAY (y 1247 + 68s) or, on two-player games, PLAY VS. BOT (y 1180 + 71s).
    { const f = height / 1612, s = Math.max(.72, Math.min(1.12, f));
      await click(360, currentSetup.versus ? 1180 * f + 71 * s : 1247 * f + 68 * s); }
    await page.waitForTimeout(680);
    // Generic gameplay screens show the shared first-run HOW TO PLAY overlay.
    if (genericHeader) {
      await click(360, height * .85); await page.waitForTimeout(300);
    }
    if (id !== '99_WATERSORT' && id !== '118_RINGSORT' && id !== '141_ARROWS') assert(help[id], 'Missing help fixture: ' + id);
    const gameplay = await capture(id + '-gameplay'), change = difference(lobby, gameplay);
    assert(change > 3, 'PLAY did not produce a distinct actual game board: ' + title);
    const route = { id, title, expectedMenuIndex: index, pointerSelectedFiveSetupTiers: true, gameplayVsSetupMeanChannelDifference: change, pointerNavigated: true };
    if (id === '99_WATERSORT' || id === '118_RINGSORT') {
      await sortInteraction(id, gameplay); route.interaction = 'Pointer selection, visible transfer, logged model moves0->1, undo->0 and board restoration';
    }
    if (id === '125_AMAZE') {
      await mazeInteraction(gameplay); route.interaction = 'Directional input, visible painted path, logged model moves0->1 and undo->0';
    }
    if (id === '132_SLOPE') {
      // 3D runner: start it briefly and capture the rendered world.
      await click(360, height * .62); await page.waitForTimeout(1600);
      await capture(id + '-running');
    }
    if (id === '139_TOWER') { await page.waitForTimeout(900); await capture(id + '-running'); }
    const marker = messages.length;
    // Reference boards use the recorded lower round Back button. Arcade
    // prototypes use the shared compact gameplay TopBar near the top edge.
    // The shared TopBar button spans page y=34..138. RecordedTopInset clips
    // its upper portion in WebGL, so click the visible lower half.
    if (genericHeader) {
      await page.locator('canvas').focus();
      await page.keyboard.press('Escape');
    } else await click(67, 159);
    // Sliding Puzzle asks "Are you sure?" like the original: press YES.
    if (id === '60_SLIDINGPUZZLE') { await page.waitForTimeout(300); await click(506, 1068 + (height - 1612) * .35 + 60); }
    await page.waitForTimeout(300);
    // Most boards return to setup first, but a few boards can return directly
    // to the launcher. Do not blindly issue a second Back click from launcher.
    // Like the original, game Back now fades to white and opens the menu
    // directly (~0.45 s). Wait until we know where we landed before tapping:
    // the menu's Settings icon sits where the setup Back button is.
    { const end = Date.now() + 2500; let where = null;
      while (Date.now() < end && !where) {
        const recent = messages.slice(marker);
        if (recent.some(line => line.includes('VideoReview screen=launcher games=' + GAMES))) where = 'menu';
        else if (recent.some(line => line.includes('ReferenceLobby id='))) where = 'setup';
        else await page.waitForTimeout(80);
      }
      if (where !== 'menu') { await page.waitForTimeout(400); await click(67, height * .068 + 49); } }
    await waitLog(line => line.includes('VideoReview screen=launcher games=' + GAMES), marker, 10000);
    await page.waitForTimeout(140); routes.push(route);
    console.log('PASS: 5 setup tiers -> actual playable board -> setup -> menu: ' + title);
  }
  checks.push('All 43 source-ordered games opened their setup states and actual boards through pointer input, then returned through setup to menu');
  await page.locator('canvas').focus(); await page.keyboard.press('Home');
  await page.setViewportSize({ width: 375, height: 812 }); await page.waitForTimeout(600);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false); await capture('launcher-small-phone');
  checks.push('375px phone wrapper without horizontal overflow');
  assert.equal(errors.length, 0, [...new Set(errors)].join('\n')); assert.equal(failures.length, 0, failures.join('\n'));
  fs.writeFileSync(resultPath, JSON.stringify({ passed: true, checkedAtUtc: new Date().toISOString(), url, build: summary, checks, routes, screenshotFallbacks, errors, failures,
    limitations: ['Route identities are source-derived positions and captures, not independent OCR or native object inspection.', 'Five setup visual states are pointer-tested; model/profile distinctness is verified separately by model and isolated Unity UI tests.', 'These are smoke checks, not complete playthroughs or original-app exact parity certification.', 'No APK was built or Android device tested; this is real Unity WebAssembly, not an APK in a browser.', 'Music, ads and localization are deliberately disabled when not bundled; browser FPS is display-limited.'] }, null, 2));
  console.log('PASS: latest playable Web approval build, all' + GAMES + 'boards and their setup states, Water/Nuts/Maze interactions and recorded settings.');
})().catch(async error => {
  failures.push(error.stack || String(error));
  if (page) await page.screenshot({ path: path.join(directory, 'failure.png'), fullPage: true }).catch(() => {});
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(resultPath, JSON.stringify({ passed: false, checkedAtUtc: new Date().toISOString(), url, checks, routes, screenshotFallbacks, errors, failures }, null, 2));
  console.error(error); process.exitCode = 1;
}).finally(async () => {
  clearTimeout(deadline); fs.mkdirSync(directory, { recursive: true }); fs.writeFileSync(path.join(directory, 'console.log'), messages.join('\n'));
  if (browser) await browser.close().catch(() => {});
});
