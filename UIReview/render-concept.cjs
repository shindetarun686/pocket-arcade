// Render the standalone vector design study; does not serve or modify the game.
const { chromium } = require('../Demo/node_modules/playwright-core');
const { pathToFileURL } = require('node:url');
const path = require('node:path');
(async () => {
  const browser = await chromium.launch({
    executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true, args: ['--allow-file-access-from-files']
  });
  try {
    const page = await browser.newPage({ viewport: { width: 1040, height: 960 }, deviceScaleFactor: 1 });
    await page.goto(pathToFileURL(path.join(__dirname, 'main-menu-concept.svg')).href);
    await page.waitForTimeout(1000);
    await page.screenshot({ path: path.join(__dirname, 'main-menu-concept.png') });
    console.log('Rendered reference-only concept. Unity Assets were not changed.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
