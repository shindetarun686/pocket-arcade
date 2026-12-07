'use strict';

// Pointer-input smoke test for the fresh reference Unity WebAssembly export.
// This opens real games; it is not an original-app parity certification or a
// complete game playthrough. No persistent/user browser profile is used.
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');

const url = process.env.POCKET_ARCADE_REFERENCE_URL || 'http://127.0.0.1:4178/';
const directory = path.resolve(__dirname, '../Logs/reference-web-playtest');
const resultPath = path.join(directory, 'result.json');
const messages = [], errors = [], failures = [], routes = [], checks = [];
let browser, page;
const deadline = setTimeout(() => {
  failures.push('Bounded smoke test exceeded seven minutes.');
  if (browser) browser.close().catch(() => {});
}, 420000);

// Playwright screenshots are lossless 8-bit RGB/RGBA PNGs. Decode locally so a
// changed timer/PNG compression cannot be mistaken for an actual changed board.
function pixels(png) {
  assert.equal(png.subarray(1, 4).toString(), 'PNG');
  let width, height, channels;
  const chunks = [];
  for (let at = 8; at < png.length;) {
    const length = png.readUInt32BE(at), type = png.toString('ascii', at + 4, at + 8);
    const data = png.subarray(at + 8, at + 8 + length);
    if (type === 'IHDR') {
      width = data.readUInt32BE(0); height = data.readUInt32BE(4);
      assert.equal(data[8], 8, 'Expected 8-bit screenshot');
      channels = data[9] === 6 ? 4 : data[9] === 2 ? 3 : 0;
      assert(channels, 'Expected RGB/RGBA screenshot');
      assert.equal(data[12], 0, 'Interlaced screenshot is unsupported');
    }
    if (type === 'IDAT') chunks.push(data);
    at += length + 12;
  }
  const raw = zlib.inflateSync(Buffer.concat(chunks));
  const stride = width * channels, decoded = Buffer.alloc(height * stride);
  const paeth = (a, b, c) => {
    const p = a + b - c, aa = Math.abs(p - a), bb = Math.abs(p - b), cc = Math.abs(p - c);
    return aa <= bb && aa <= cc ? a : bb <= cc ? b : c;
  };
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    assert(filter <= 4, 'Unknown PNG filter');
    for (let x = 0; x < stride; x++) {
      const at = y * stride + x, a = x >= channels ? decoded[at - channels] : 0;
      const b = y ? decoded[at - stride] : 0, c = y && x >= channels ? decoded[at - stride - channels] : 0;
      const predictor = filter === 0 ? 0 : filter === 1 ? a : filter === 2 ? b : filter === 3 ? Math.floor((a + b) / 2) : paeth(a, b, c);
      decoded[at] = (raw[y * (stride + 1) + x + 1] + predictor) & 255;
    }
  }
  return { width, height, channels, data: decoded };
}

function imageStats(image) {
  let sum = 0, square = 0, samples = 0;
  for (let y = Math.floor(image.height * .2); y < image.height * .92; y += 2) {
    for (let x = 0; x < image.width; x += 2) {
      const at = (y * image.width + x) * image.channels;
      const value = (image.data[at] + image.data[at + 1] + image.data[at + 2]) / 3;
      sum += value; square += value * value; samples++;
    }
  }
  const mean = sum / samples;
  return { mean, variance: square / samples - mean * mean };
}

function difference(a, b, top = .2, bottom = .92) {
  assert.equal(a.width, b.width); assert.equal(a.height, b.height);
  let sum = 0, samples = 0;
  for (let y = Math.floor(a.height * top); y < a.height * bottom; y += 2) {
    for (let x = 0; x < a.width; x += 2) for (let c = 0; c < 3; c++) {
      sum += Math.abs(a.data[(y * a.width + x) * a.channels + c] - b.data[(y * b.width + x) * b.channels + c]); samples++;
    }
  }
  return sum / samples;
}

async function capture(name) {
  const png = await page.locator('canvas').screenshot({ path: path.join(directory, name + '.png') });
  const decoded = pixels(png), stats = imageStats(decoded);
  assert(stats.mean > 4 && stats.variance > 50, 'Blank/flat gameplay screenshot: ' + name);
  return decoded;
}

async function geometry() {
  const bounds = await page.locator('canvas').boundingBox();
  assert(bounds && bounds.width > 200 && bounds.height > 500);
  return { bounds, height: 720 * bounds.height / bounds.width };
}

async function click(x, y) {
  const { bounds } = await geometry();
  await page.mouse.click(bounds.x + x * bounds.width / 720, bounds.y + y * bounds.width / 720);
}

async function waitLog(predicate, start = 0, timeout = 5000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) {
    const match = messages.slice(start).find(predicate);
    if (match) return match;
    await page.waitForTimeout(80);
  }
  assert.fail('Expected Unity log was not emitted: ' + String(predicate));
}

async function enterCard(index) {
  await page.locator('canvas').focus();
  await page.keyboard.press('Home');
  await page.waitForTimeout(160);
  const { height } = await geometry();
  const viewport = height - 218, cardHeight = 339 * 800 / 624, rowStep = cardHeight + 18;
  const range = 10 * cardHeight + 9 * 18 + 64 - viewport;
  const center = 252 + Math.floor(index / 2) * rowStep + cardHeight / 2;
  let steps = 0, y = center;
  while (y > height - 30) {
    steps++;
    y = center - Math.min(range, steps * viewport * .85);
    assert(steps < 12, 'Unable to reveal game card');
  }
  assert(y > 238, 'Card center is hidden beneath the menu header');
  for (let step = 0; step < steps; step++) {
    await page.keyboard.press('PageDown');
    await page.waitForTimeout(100);
  }
  await click(12 + (index % 2) * 357 + 339 / 2, y);
  await page.waitForTimeout(550);
}

async function waterInteraction(initial) {
  const { height } = await geometry();
  // Fresh isolated save: Easy level 1, three full mixed tubes, two empties and
  // one locked spare. Top tube 0 -> bottom tube 3 is always a legal pour.
  const firstY = height * .29, tubeHeight = Math.min(306, (height * .73 - 360) / 2);
  const before = messages.length;
  await click(200, firstY + tubeHeight / 2);
  await waitLog(line => line.includes('screen=water') && line.includes('moves=0 selected=0'), before);
  const selected = await capture('water-selected');
  const start = messages.length;
  await click(200, firstY + tubeHeight + 72 + tubeHeight / 2);
  await page.waitForTimeout(500);
  const pouring = await capture('water-pouring');
  assert(difference(selected, pouring) > .2, 'Water tube did not visibly animate');
  await waitLog(line => line.includes('screen=water') && line.includes('moves=1 selected=-1'), start, 6000);
  const poured = await capture('water-after-pour');
  assert(difference(initial, poured) > .2, 'Pour did not visibly change liquid arrangement');
  const undoAt = messages.length;
  await click(93, height - 135);
  await waitLog(line => line.includes('screen=water') && line.includes('moves=0 selected=-1'), undoAt);
  const undo = await capture('water-after-undo');
  assert(difference(initial, undo) < 1.5, 'Undo did not visually restore the Water board');
  checks.push('Actual Water Sort pointer selection, visible pour, one committed move and undo');
}

(async () => {
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(resultPath, JSON.stringify({ passed: false, status: 'Running; no current success is certified', checkedAtUtc: new Date().toISOString(), url }, null, 2));
  const summary = JSON.parse(fs.readFileSync(path.resolve(__dirname, '../Builds/ReferenceReviewWeb/build-summary.json'), 'utf8'));
  assert.equal(summary.result, 'Succeeded'); assert.equal(summary.target, 'WebGL');
  browser = await chromium.launch({
    executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true, args: ['--enable-unsafe-swiftshader']
  });
  const context = await browser.newContext({ viewport: { width: 1100, height: 1000 }, deviceScaleFactor: 1 });
  page = await context.newPage();
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => {
    const line = message.type() + ': ' + message.text(); messages.push(line);
    if (message.type() === 'error') errors.push(message.text());
  });
  page.on('requestfailed', request => errors.push('Request failed: ' + request.url() + ' ' + request.failure().errorText));
  const response = await page.goto(url, { timeout: 60000 });
  assert.equal(response.status(), 200);
  assert.equal(await page.title(), 'Pocket Arcade | Play 20 games');
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  await waitLog(line => line.includes('20 playable modules'));
  await waitLog(line => line.includes('VideoReview screen=launcher games=20'));
  await page.waitForTimeout(1500);
  assert.equal(await page.locator('#loading').isVisible(), false);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false);
  await capture('launcher');
  checks.push('Fresh reference WebGL build served HTTP 200; real Unity WebAssembly startup reports 20 modules');

  const source = path.resolve(__dirname, '../Assets/Scripts');
  const catalog = fs.readFileSync(path.join(source, 'PocketArcadeApp.Catalog.cs'), 'utf8');
  const titles = Object.fromEntries([...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(match => [match[1], match[2]]));
  const reference = fs.readFileSync(path.join(source, 'PocketArcadeApp.VideoReview.cs'), 'utf8');
  const order = [...reference.match(/string\[\] order = \{([^}]+)\}/)[1].matchAll(/"([^"]+)"/g)].map(match => match[1]);
  const skin = fs.readFileSync(path.join(source, 'PocketArcadeApp.GameplaySkin.cs'), 'utf8');
  const help = Object.fromEntries([...skin.matchAll(/case "([^"]+)": return "((?:\\.|[^"\\])*)";/g)].map(match => [match[1], JSON.parse('"' + match[2] + '"')]));
  assert.equal(order.length, 20); assert.equal(new Set(order).size, 20); assert.equal(Object.keys(titles).length, 20);
  for (let index = 0; index < order.length; index++) {
    const id = order[index], title = titles[id];
    assert(title, 'Reference menu game is absent from playable catalog');
    await enterCard(index);
    const lobby = await capture(id + '-lobby');
    const { height } = await geometry();
    await click(360, height - 64);
    await page.waitForTimeout(650);
    if (id !== '99_WATERSORT') {
      // Every ordinary game's first visit opens its real instructions. Compute
      // the GOT IT button from the same existing source text/OverlayCard layout.
      assert(help[id], 'Missing first-visit help text: ' + id);
      const rootHeight = height * 1.5, cardHeight = Math.min(rootHeight - 300, 420 + help[id].length * .62);
      const top = Math.max(200, (rootHeight - cardHeight) / 2);
      await click(360, (top + cardHeight - 90) / 1.5);
      await page.waitForTimeout(400);
    }
    const gameplay = await capture(id + '-gameplay');
    const boardVsLobby = difference(lobby, gameplay);
    assert(boardVsLobby > 3, 'PLAY did not produce a distinct actual game screen: ' + title);
    const route = { id, title, expectedMenuIndex: index, gameplayVsLobbyMeanChannelDifference: boardVsLobby, pointerNavigated: true };
    if (id === '99_WATERSORT') {
      await waitLog(line => line.includes('screen=water level=1 tubes=6 moves=0'));
      await waterInteraction(gameplay);
      route.interaction = 'Selected tube; animated legal pour; move-count log 0 -> 1; undo -> 0; visual restoration';
    }
    if (id === '73_2048') {
      for (const key of ['ArrowLeft', 'ArrowDown', 'ArrowRight', 'ArrowUp']) {
        await page.keyboard.press(key); await page.waitForTimeout(250);
      }
      const moved = await capture('number-slide-after-keyboard-moves');
      assert(difference(gameplay, moved, .25, .85) > .5, 'Number Slide did not visibly respond to arrow keys');
      route.interaction = 'Four arrow-key moves visibly changed the actual tile board';
      checks.push('Number Slide real keyboard input visibly changed its board');
    }
    if (id === '49_MEMORY') {
      // BoardArea top310, one reserved bottom row, max side1000 in1080space.
      const rootHeight = height * 1.5, available = rootHeight - 190 - 310;
      const side = Math.max(420, Math.min(1000, available, 1020));
      const top = 310 + Math.max(0, (available - side) * .35);
      await click(((1080 - side) / 2 + side / 8) / 1.5, (top + side / 8) / 1.5);
      await page.waitForTimeout(450);
      const flipped = await capture('memory-after-card-flip');
      assert(difference(gameplay, flipped, .25, .85) > .5, 'Memory did not visibly flip the selected card');
      route.interaction = 'Actual pointer click flipped a hidden card';
      checks.push('Memory pointer input visibly flipped a card');
    }
    const marker = messages.length;
    await click(id === '99_WATERSORT' ? 67 : 82 / 1.5, id === '99_WATERSORT' ? 159 : 86 / 1.5);
    await page.waitForTimeout(300);
    await click(82 / 1.5, 86 / 1.5);
    await waitLog(line => line.includes('VideoReview screen=launcher games=20'), marker);
    await page.waitForTimeout(180);
    routes.push(route);
    console.log('PASS: pointer menu -> lobby -> actual game -> lobby -> menu: ' + title);
  }
  checks.push('All 20 source-ordered cards opened distinct game boards through real pointer input and returned to the menu');
  await page.locator('canvas').focus(); await page.keyboard.press('Home');
  await page.setViewportSize({ width: 375, height: 812 });
  await page.waitForTimeout(700);
  assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false);
  await capture('launcher-small-phone');
  checks.push('375px phone wrapper renders without horizontal overflow');
  assert.equal(errors.length, 0, 'Browser errors: ' + [...new Set(errors)].slice(0, 6).join('\n'));
  assert.equal(failures.length, 0, failures.join('\n'));
  checks.push('No browser page, console-error or failed-network-request events');
  fs.writeFileSync(resultPath, JSON.stringify({
    passed: true, checkedAtUtc: new Date().toISOString(), url, build: summary, checks, routes,
    limitations: ['These are route/render/input smoke checks, not complete playthroughs of all games.', 'Canvas route identities are source-derived menu positions plus captures, not independent OCR/runtime object inspection.', 'Original-app exact parity and Android APK/device execution are not certified.', 'WebGL is a browser export of the same Unity source, not an APK running inside a browser.'],
    errors, failures
  }, null, 2));
  console.log('PASS: playable current reference Unity Web build; all 20 game boards opened.');
})().catch(async error => {
  failures.push(error.stack || String(error));
  if (page) await page.screenshot({ path: path.join(directory, 'failure.png'), fullPage: true }).catch(() => {});
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(resultPath, JSON.stringify({ passed: false, checkedAtUtc: new Date().toISOString(), url, checks, routes, errors, failures }, null, 2));
  console.error(error); process.exitCode = 1;
}).finally(async () => {
  clearTimeout(deadline);
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(path.join(directory, 'console.log'), messages.join('\n'));
  if (browser) await browser.close().catch(() => {});
});
