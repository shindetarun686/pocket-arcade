'use strict';
// Captures the launcher top and bottom (all poster wallpapers). Actual WebGL capture.
const { chromium } = require('../Demo/node_modules/playwright-core');
const path = require('node:path');
const out = path.resolve(process.argv[2] || path.join(__dirname, '../UIReview/launcher-25'));
const url = process.argv[3] || 'http://127.0.0.1:4179/';
const frames = Number(process.argv[4] || 6);
require('node:fs').mkdirSync(out, { recursive: true });
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true, args: ['--enable-unsafe-swiftshader'] });
  const page = await (await browser.newContext({ viewport: { width: 700, height: 1000 } })).newPage();
  const logs = []; page.on('console', m => logs.push(m.text()));
  await page.goto(url, { timeout: 60000 });
  await page.waitForFunction(() => !!window.pocketArcadeUnity, null, { timeout: 240000 });
  for (let i = 0; i < 400 && !logs.some(l => l.includes('screen=launcher')); i++) await page.waitForTimeout(250);
  await page.waitForTimeout(3500);
  await page.locator('canvas').focus();
  for (let k = 0; k < frames; k++) { await page.locator('canvas').screenshot({ path: path.join(out, 'launcher-' + k + '.png') }); await page.keyboard.press('PageDown'); await page.waitForTimeout(500); }
  await browser.close(); console.log('captured to ' + out);
})();
