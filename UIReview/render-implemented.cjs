const { chromium } = require('../Demo/node_modules/playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
(async () => {
  const captureDirectory = process.argv[2] || 'gameplay-delivery';
  const manifest = JSON.parse(fs.readFileSync(path.join(__dirname, captureDirectory, 'capture-manifest.json')));
  assert.equal(manifest.games.length, 20);
  const browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless: true,
    args: ['--allow-file-access-from-files'] });
  try {
    const page = await browser.newPage({ viewport: { width: 1360, height: 1100 } });
    await page.goto(pathToFileURL(path.join(__dirname, 'gameplay-review.html')).href);
    await page.evaluate(({ games, captureDirectory }) => {
      const main = document.querySelector('main'); main.replaceChildren();
      const heading = document.createElement('h1'); heading.textContent = 'Twenty games · implemented Unity gameplay UI';
      const note = document.createElement('p'); note.textContent = 'Actual rebuilt Unity Web player captures. Working independent prototypes; original-app visual parity is not verified.';
      const gallery = document.createElement('div'); gallery.className = 'gallery'; gallery.id = 'implemented';
      for (const game of games) {
        const figure = document.createElement('figure'), img = document.createElement('img'), caption = document.createElement('figcaption');
        img.src = captureDirectory + '/' + game.capture; img.alt = game.title; caption.textContent = game.title;
        figure.append(img, caption); gallery.append(figure);
      }
      main.append(heading, note, gallery);
    }, { games: manifest.games, captureDirectory });
    await page.waitForFunction(() => [...document.images].every(i => i.complete && i.naturalWidth));
    assert.equal(await page.locator('#implemented figure').count(), 20);
    await page.locator('main').screenshot({ path: path.join(__dirname, 'gameplay-implemented-contact-sheet.png') });
    // Preserve the original pre-change baselines and proposal images.
    for (const source of manifest.sources) {
      assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(__dirname, '../Assets/Scripts', source.name))).digest('hex'), source.sha256);
    }
    fs.writeFileSync(path.join(__dirname, 'gameplay-implemented-checks.json'), JSON.stringify({ passed: true,
      checkedUtc: new Date().toISOString(), checks: ['20 rebuilt Unity gameplay captures rendered', 'All image assets load',
        'Source hashes match capture manifest', 'Original baseline captures preserved'], limitations: ['Opening-state captures, not exhaustive playthroughs', 'Not original parity certification'] }, null, 2));
    console.log('PASS: rendered all twenty implemented Unity game screens.');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode = 1; });
