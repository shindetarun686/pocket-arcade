'use strict';
const { chromium } = require('../Demo/node_modules/playwright-core');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

(async () => {
  const directory = path.resolve(__dirname, '../Logs/web-preview');
  fs.mkdirSync(directory, { recursive: true });
  fs.writeFileSync(path.join(directory, 'result.json'), JSON.stringify({ passed: false, status: 'Running; no current success is certified', checkedAtUtc: new Date().toISOString() }, null, 2));
  const browser = await chromium.launch({
    executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true,
    args: ['--enable-unsafe-swiftshader']
  });
  const errors = [], messages = [];
  try {
    // A separate context avoids modifying the user's real browser saves.
    const page = await browser.newPage({ viewport: { width: 1100, height: 1000 } });
    page.on('pageerror', error => errors.push(error.message));
    page.on('console', message => {
      messages.push(message.type() + ': ' + message.text());
      if (message.type() === 'error') errors.push(message.text());
    });
    const response = await page.goto('http://127.0.0.1:4174', { timeout: 60000 });
    assert.equal(response.status(), 200);
    await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
    await page.waitForTimeout(2000);
    assert(messages.some(message => message.includes('20 playable modules')));
    const bounds = await page.locator('canvas').boundingBox();
    assert(bounds.width > 100 && bounds.height > 100);
    assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false);
    await page.screenshot({ path: path.join(directory, 'launcher.png'), fullPage: true });
    const catalog = fs.readFileSync(path.join(__dirname, '../Assets/Scripts/PocketArcadeApp.Catalog.cs'), 'utf8');
    const games = [...catalog.matchAll(/new PlayableGame\("([^"]+)", "([^"]+)"/g)].map(match => ({ id: match[1], title: match[2] }));
    assert.equal(games.length, 20);
    const height = 1080 * bounds.height / bounds.width;
    const viewportHeight = height - 194 - 168;
    const cardWidth = (1080 - 36 - 92 - 16 - 28) / 2;
    const cardHeight = cardWidth * 800 / 624;
    const rowStep = cardHeight + 28;
    const contentHeight = 10 * cardHeight + 9 * 28 + 30;
    const range = contentHeight - viewportHeight;
    const pageStep = viewportHeight * .85;
    const click = async (x, y) => page.mouse.click(bounds.x + bounds.width * x / 1080, bounds.y + bounds.height * y / height);
    const back = async () => { await click(83, 115); await page.waitForTimeout(200); };
    let finalCenter;
    for (let index = 0; index < games.length; index++) {
      await page.keyboard.press('Home', { delay: 80 });
      await page.waitForTimeout(120);
      const row = Math.floor(index / 2);
      let steps = Math.floor(row * rowStep / pageStep);
      let y = 204 + row * rowStep + cardHeight / 2 - Math.min(range, steps * pageStep);
      if (y > 194 + viewportHeight - 20) {
        steps++;
        y = 204 + row * rowStep + cardHeight / 2 - Math.min(range, steps * pageStep);
      }
      // Visible paging buttons are the single-pointer alternative to dragging.
      for (let step = 0; step < steps; step++) { await click(840, height - 74); await page.waitForTimeout(100); }
      const x = 44 + (index % 2) * (cardWidth + 28) + cardWidth / 2;
      const before = messages.length;
      await click(x, y);
      await page.waitForTimeout(250);
      assert(messages.slice(before).some(message => message.includes('PocketArcade menu open: ' + games[index].id)), 'Canvas route did not open: ' + games[index].title);
      if (index === 0) await page.screenshot({ path: path.join(directory, 'cross-sums.png'), fullPage: true });
      if (index === games.length - 1) {
        finalCenter = { x, y };
        await page.screenshot({ path: path.join(directory, 'last-game.png'), fullPage: true });
      }
      await back();
    }
    await page.screenshot({ path: path.join(directory, 'launcher-bottom.png'), fullPage: true });
    // No paging/reset here: the final card must remain under the same pointer on return.
    const beforeReturn = messages.length;
    await click(finalCenter.x, finalCenter.y);
    await page.waitForTimeout(250);
    assert(messages.slice(beforeReturn).some(message => message.includes('PocketArcade menu open: 158_SHIKAKU')), 'Menu return lost its scroll position');
    await back();
    await page.keyboard.press('Home', { delay: 80 });
    await page.waitForTimeout(200);
    await page.setViewportSize({ width: 375, height: 812 });
    await page.waitForTimeout(500);
    assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false);
    await page.screenshot({ path: path.join(directory, 'launcher-small-phone.png'), fullPage: true });
    assert.equal(errors.length, 0, 'Browser errors: ' + [...new Set(errors)].slice(0, 5).join('\n'));
    fs.writeFileSync(path.join(directory, 'result.json'), JSON.stringify({
      passed: true, checkedAtUtc: new Date().toISOString(),
      checks: ['HTTP 200', 'Unity WebAssembly startup', 'Runtime reports twenty modules', 'All twenty game routes opened with canvas pointer input', 'Visible paging buttons and keyboard Home', 'Scroll position preserved when returning from final game', 'Small-phone wrapper without horizontal overflow', 'No page or console errors'],
      routes: games,
      limitations: ['Route checks are not complete gameplay playthroughs', 'No original-app parity comparison', 'No Android device accessibility certification'],
      messages
    }, null, 2));
    console.log('PASS: twenty-module Unity Web player starts; screenshots captured. Original parity is not verified.');
  } finally {
    fs.writeFileSync(path.join(directory, 'console.log'), messages.join('\n'));
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
