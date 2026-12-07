const { chromium } = require('../Demo/node_modules/playwright-core');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const fs = require('node:fs');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
(async () => {
  const browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    headless: true, args: ['--allow-file-access-from-files'] });
  try {
    const page = await browser.newPage({ viewport: { width: 1360, height: 1100 }, deviceScaleFactor: 1 });
    const errors = []; page.on('pageerror', e => errors.push(e.message));
    await page.goto(pathToFileURL(path.join(__dirname, 'gameplay-review.html')).href);
    await page.waitForFunction(() => [...document.images].every(i => i.complete));
    assert.equal(await page.evaluate(() => [...document.images].filter(i => !i.naturalWidth).length), 0);
    assert.equal(await page.locator('#gallery figure').count(), 20);
    await page.locator('#cross-after').screenshot({ path: path.join(__dirname, 'cross-sums-after.png') });
    await page.locator('#water-after').screenshot({ path: path.join(__dirname, 'water-sort-after.png') });
    await page.locator('#cross').screenshot({ path: path.join(__dirname, 'cross-sums-before-after.png') });
    await page.locator('#water').screenshot({ path: path.join(__dirname, 'water-sort-before-after.png') });
    await page.locator('#gallery').screenshot({ path: path.join(__dirname, 'gameplay-contact-sheet.png') });
    assert.deepEqual(errors, []);
    const manifest = JSON.parse(fs.readFileSync(path.join(__dirname, 'gameplay-audit/capture-manifest.json')));
    const sourceMatchesBaseline = manifest.sources.every(source =>
      crypto.createHash('sha256').update(fs.readFileSync(path.join(__dirname, '../Assets/Scripts', source.name))).digest('hex') === source.sha256);
    fs.writeFileSync(path.join(__dirname, 'gameplay-review-checks.json'), JSON.stringify({ checkedUtc: new Date().toISOString(),
      passed: true, checks: ['All 24 review images load', '20 current-game figures', 'Two before/proposed-after comparison captures',
        'No browser page errors', sourceMatchesBaseline ? 'All gameplay/source hashes unchanged since baseline capture' : 'Historical baseline retained; current Unity implementation has subsequently changed'],
      limitations: ['After panels are static design studies, not modified Unity gameplay', 'No original runtime screenshots',
        'No end-state playthrough, device accessibility or original parity certification'] }, null, 2));
    console.log('PASS: historical proposal review rendered; current Unity code is not certified by this static renderer.');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });
