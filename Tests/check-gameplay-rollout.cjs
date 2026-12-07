// Evidence joins for the approved presentation-only rollout, not original parity.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '..');
const read = file => fs.readFileSync(path.join(root, file), 'utf8');
const hash = file => crypto.createHash('sha256').update(fs.readFileSync(path.join(root, file))).digest('hex');
const baseline = JSON.parse(read('UIReview/gameplay-audit/capture-manifest.json'));
const capture = JSON.parse(read('UIReview/gameplay-delivery/capture-manifest.json'));
const models = JSON.parse(read('Logs/models/results.json'));
const build = JSON.parse(read('Builds/WebPreview/build-summary.json'));
const web = JSON.parse(read('Logs/web-preview/result.json'));
const ui = read('Logs/unity-ui-integration.log');
const ids = [...read('Assets/Scripts/PocketArcadeApp.Catalog.cs').matchAll(/new PlayableGame\("([^"]+)"/g)].map(m => m[1]);
assert.equal(ids.length, 20);
assert.deepEqual(capture.games.map(g => g.id), ids);
assert.equal(capture.errors.length, 0);
for (const source of capture.sources) assert.equal(hash('Assets/Scripts/' + source.name), source.sha256, 'Captured source changed: ' + source.name);
const unchanged = baseline.sources.filter(s => s.name.endsWith('Models.cs') || ['SaveStore.cs', 'PocketArcadeApp.Catalog.cs'].includes(s.name));
for (const source of unchanged) assert.equal(hash('Assets/Scripts/' + source.name), source.sha256, 'Protected source changed: ' + source.name);
assert.equal(models.passed, true); assert.equal(models.totalAssertions, 1508632);
for (const source of models.modelSources) assert.equal(hash('Assets/Scripts/' + source.file), source.sha256);
const skinChecks = [...ui.matchAll(/PASS: gameplay skin and non-intercepting graphics: ([A-Z0-9_]+)/g)].map(m => m[1]);
assert.deepEqual([...new Set(skinChecks)].sort(), [...ids].sort());
assert(ui.includes('PASS: Unity runtime launcher, 20 playable modules'));
assert.equal(build.result, 'Succeeded'); assert.equal(build.originalParityVerified, false);
for (const source of capture.sources) assert(Date.parse(build.finishedUtc) >= fs.statSync(path.join(root, 'Assets/Scripts', source.name)).mtimeMs, 'Stale build: ' + source.name);
assert.equal(web.passed, true);
assert(Date.parse(web.checkedAtUtc) >= Date.parse(build.finishedUtc), 'Stale browser checks');
assert(Date.parse(capture.capturedUtc) >= Date.parse(build.finishedUtc), 'Stale captures');
for (const game of capture.games) assert.equal(hash('UIReview/gameplay-delivery/' + game.capture), game.sha256);
const report = { passed: true, checkedUtc: new Date().toISOString(), implementedModules: ids.length,
  modelAssertions: models.totalAssertions, protectedFilesUnchanged: unchanged.map(s => s.name),
  unitySkinChecks: skinChecks, editorStartupWarning: ui.includes('Separate Editor infrastructure issue:'),
  webBuild: build, browserChecks: web.checks, captureManifest: 'UIReview/gameplay-delivery/capture-manifest.json',
  originalParityVerified: false, limitations: ['Not exhaustive gameplay or terminal-state playthroughs',
    'Original runtime gameplay screens unavailable', 'No Android device/accessibility certification', 'No refreshed Windows player or APK'] };
fs.writeFileSync(path.join(root, 'Logs/gameplay-rollout.json'), JSON.stringify(report, null, 2));
console.log('PASS: 20 redesigned Unity games; fresh build/captures/browser checks; 1,508,632 model assertions; protected models/catalog/save store unchanged.');
