const { chromium } = require('../../Demo/node_modules/playwright-core');
const path = require('path');
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true });
  const page = await browser.newPage({ viewport: { width: 720, height: 1612 } });
  const base = require('url').pathToFileURL(path.resolve(__dirname, 'mock.html')).href;
  const jobs = [['proposed-howto-pointers', '?m=howto&g=pointers'], ['proposed-howto-nuts', '?m=howto&g=nuts'],
    ['proposed-complete-pointers', '?m=done&g=pointers&img=pointers-board.png&w=GREAT!&c=%23FFC82E&s=%23964A08']];
  for (const [name, query] of jobs) { await page.goto(base + query); await page.waitForTimeout(300); await page.screenshot({ path: path.join(__dirname, name + '.png') }); }
  await browser.close(); console.log('rendered');
})();
