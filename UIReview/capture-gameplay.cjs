// Audit only: capture the existing Unity build in a disposable browser context.
const { chromium } = require('../Demo/node_modules/playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
(async () => {
  const out = path.resolve(__dirname, process.argv[2] || 'gameplay-audit');
  if (fs.existsSync(path.join(out, 'capture-manifest.json'))) throw new Error('Refusing to replace an existing capture manifest; choose a new output directory.');
  fs.mkdirSync(out, { recursive: true });
  const sourceDir = path.join(__dirname, '../Assets/Scripts');
  const sources = fs.readdirSync(sourceDir).filter(n => n.endsWith('.cs')).map(name => ({ name,
    sha256: crypto.createHash('sha256').update(fs.readFileSync(path.join(sourceDir, name))).digest('hex') }));
  const catalog = fs.readFileSync(path.join(sourceDir, 'PocketArcadeApp.Catalog.cs'), 'utf8');
  const games = [...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(m => ({ id: m[1], title: m[2] }));
  assert.equal(games.length, 20);
  const browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true, args: ['--enable-unsafe-swiftshader'] });
  const messages = [], errors = [];
  try {
    const page = await browser.newPage({ viewport: { width: 1100, height: 1000 } });
    page.on('console', m => { messages.push(m.text()); if (m.type() === 'error') errors.push(m.text()); });
    page.on('pageerror', e => errors.push(e.message));
    assert.equal((await page.goto('http://127.0.0.1:4174')).status(), 200);
    await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
    await page.waitForTimeout(2000);
    const canvas = page.locator('canvas'), b = await canvas.boundingBox();
    const height = 1080 * b.height / b.width, vh = height - 362;
    const cw = 454, ch = cw * 800 / 624, step = ch + 28, range = 10 * ch + 9 * 28 + 30 - vh;
    const click = (x, y) => page.mouse.click(b.x + b.width * x / 1080, b.y + b.height * y / height);
    for (let i = 0; i < games.length; i++) {
      await page.keyboard.press('Home', { delay: 80 }); await page.waitForTimeout(150);
      let pages = Math.floor(Math.floor(i / 2) * step / (vh * .85));
      let y = 204 + Math.floor(i / 2) * step + ch / 2 - Math.min(range, pages * vh * .85);
      if (y > 194 + vh - 20) { pages++; y = 204 + Math.floor(i / 2) * step + ch / 2 - Math.min(range, pages * vh * .85); }
      for (let j = 0; j < pages; j++) { await click(840, height - 74); await page.waitForTimeout(100); }
      const before = messages.length;
      await click(44 + i % 2 * (cw + 28) + cw / 2, y); await page.waitForTimeout(400);
      assert(messages.slice(before).some(m => m.includes('PocketArcade menu open: ' + games[i].id)), games[i].title);
      games[i].capture = games[i].id + '.png';
      await canvas.screenshot({ path: path.join(out, games[i].capture) });
      games[i].sha256 = crypto.createHash('sha256').update(fs.readFileSync(path.join(out, games[i].capture))).digest('hex');
      if (i === 0 || i === 10) {
        await click(i === 0 ? 274 : 240, i === 0 ? 414 : 575); await page.waitForTimeout(150);
        games[i].selectedCapture = games[i].id + '-selected.png';
        await canvas.screenshot({ path: path.join(out, games[i].selectedCapture) });
      }
      await click(83, 115); await page.waitForTimeout(200);
    }
    fs.writeFileSync(path.join(out, 'browser-log.json'), JSON.stringify({ messages, errors }, null, 2));
    assert.equal(errors.length, 0, errors.join('\n'));
    fs.writeFileSync(path.join(out, 'capture-manifest.json'), JSON.stringify({ capturedUtc: new Date().toISOString(),
      kind: 'Actual existing Unity Web build; isolated browser saves', viewport: b, games, sources,
      buildSummary: JSON.parse(fs.readFileSync(path.join(__dirname, '../Builds/WebPreview/build-summary.json'), 'utf8')),
      limitations: ['Opening-state captures, not complete playthroughs', 'No original app runtime captures', 'No Unity sources changed'], errors }, null, 2));
    console.log('Captured all 20 actual Unity gameplay screens; no console/page errors.');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });
