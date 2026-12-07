'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const project = path.resolve(__dirname, '..');
const root = path.dirname(project);
const evidence = path.join(root, 'analysis-input/reference/resources/original-posters-20261126-smallbatch');
const manifest = JSON.parse(fs.readFileSync(path.join(evidence, 'manifest.json'), 'utf8'));
const hash = file => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
const catalog = fs.readFileSync(path.join(project, 'Assets/Scripts/PocketArcadeApp.Catalog.cs'), 'utf8');
const ids = [...catalog.matchAll(/new PlayableGame\("([^"]+)"/g)].map(match => match[1]).sort();
// Games added 2026-11-27 use our own drawn launcher art (no original poster).
const ownArt = ['107_DOMINO', '3_POOL', '87_BACKGAMMON', '70_LUDO', '71_YAZY', '66_CHESS2', '23_DAMA', '82_SOCCERSTARS', '112_ARCHERY2', '75_WORDFINDER', '95_WATERMELON', '72_FLAPPYDUNK', '84_BATTLESHIP', '121_SANDFALL', '128_ANIMALTOWER', '136_SNAKES', '145_GUESS_THE_PERSON'];
assert(ownArt.every(id => ids.includes(id)), 'Own-art games missing from the catalog');
assert(!manifest.posters.some(p => ownArt.includes(p.game_id)), 'Own-art games must not map to original posters');
const posterIds = ids.filter(id => !ownArt.includes(id));
assert.equal(posterIds.length, 43);
assert.deepEqual(manifest.posters.map(p => p.game_id).sort(), posterIds);
assert.equal(manifest.errors.length, 0);
for (const poster of manifest.posters) {
  const source = path.join(evidence, poster.output);
  const imported = path.join(project, 'Assets/Resources/ReferencePosters', poster.game_id + '.png');
  assert.equal(hash(source), poster.output_sha256, 'Evidence identity: ' + poster.game_id);
  assert.equal(hash(imported), poster.output_sha256, 'Imported exact poster: ' + poster.game_id);
  const header = fs.readFileSync(imported);
  assert.equal(header.readUInt32BE(16), 624, 'Original width: ' + poster.game_id);
  assert.equal(header.readUInt32BE(20), 800, 'Original height: ' + poster.game_id);
  assert.equal(poster.game_icon_pointer.target.path_id, poster.path_id);
  assert.equal(poster.game_icon_pointer.target.file, poster.serialized_file);
}
const font = manifest.fonts.find(f => f.name === '15-Brother1816-Black');
assert.equal(hash(path.join(project, 'Assets/Resources/Fonts/ReferenceMenu.otf')), font.output_sha256);
const uiEvidence = path.join(root, 'analysis-input/reference/resources/water-ui-bindings-20261121');
const uiManifest = JSON.parse(fs.readFileSync(path.join(uiEvidence, 'manifest.json'), 'utf8'));
for (const name of ['Undo','Hint','RestartIcon','PowerButtonFrame']) {
  const item = uiManifest.exports.find(item => item.name === name);
  assert(item && item.selection_bases.some(b => b.kind === 'bound-validated-Image.m_Sprite'), 'Bound original control: ' + name);
  assert.equal(hash(path.join(project, 'Assets/Resources/ReferenceUI', name + '.png')), item.output_sha256, 'Imported original control identity: ' + name);
}
const report = {passed:true,checkedUtc:new Date().toISOString(),count:43,ownArtCount:ownArt.length,checks:['43 poster-backed executable IDs plus 17 explicitly poster-free own-art IDs','Exact GameInfo poster pointers, including explicitly recorded Spider poster sharing','PNG source/import SHA-256 equality','624x800 geometry','Original font identity','4 exact bound original UI assets'],originalParityVerified:false};
const output = path.join(project, 'UIReview/reference-implementation-20261121');
fs.mkdirSync(output,{recursive:true});
fs.writeFileSync(path.join(output, 'asset-checks.json'), JSON.stringify(report,null,2));
console.log('PASS: 43 exact original poster mappings, dimensions and hashes; reference font identity. Not a runtime/parity test.');
