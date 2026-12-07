'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const project = path.resolve(__dirname, '..');
const registry = fs.readFileSync(path.join(project, 'Assets/Scripts/PocketArcadeApp.Catalog.cs'), 'utf8');
const catalog = JSON.parse(fs.readFileSync(path.join(project, '../analysis-input/reference/resources/catalog-gameinfo-config.json'), 'utf8'));
const progress = JSON.parse(fs.readFileSync(path.join(project, 'reconstruction-progress.json'), 'utf8'));
const declarations = fs.readFileSync(path.resolve(project, progress.target.resourceCatalogPath));
assert.equal(crypto.createHash('sha256').update(declarations).digest('hex'), progress.target.resourceCatalogSha256, 'Pinned original catalog identity changed');
const sources = fs.readdirSync(path.join(project, 'Assets/Scripts')).filter(f => /^PocketArcadeApp.*\.cs$/.test(f))
  .map(f => fs.readFileSync(path.join(project, 'Assets/Scripts', f), 'utf8')).join('\n');
const entries = [...registry.matchAll(/new PlayableGame\("([^"]+)",\s*"([^"]+)",[^\n]*,\s*(\w+)\)/g)]
  .map(([, id, title, handler]) => ({ id, title, handler }));
assert(entries.length > 0, 'No executable game registrations found');
assert.equal(new Set(entries.map(e => e.id)).size, entries.length, 'Duplicate launcher identities');
for (const entry of entries) {
  const original = catalog.games.filter(g => g.declared_asset_name === entry.id);
  assert.equal(original.length, 1, `Missing or ambiguous source declaration: ${entry.id}`);
  assert.equal(entry.title, original[0].static_declarations.title, `Stored title mismatch: ${entry.id}`);
  assert(new RegExp(`\\bvoid\\s+${entry.handler}\\s*\\(`).test(sources), `Missing executable handler: ${entry.handler}`);
  const owners = progress.games.filter(g => g.catalogDeclarations.some(d => d.name === entry.id));
  assert.equal(owners.length, 1, `Ambiguous progress owner: ${entry.id}`);
  assert.notEqual(owners[0].implementation, 'not-started', `Registered module not recorded: ${entry.id}`);
  if (owners[0].uiVerified) {
    assert.equal(owners[0].runtimePresence, 'confirmed', 'Verified UI needs confirmed original reachability');
    assert(owners[0].evidence.length > 0, 'Do not certify original UI without comparison evidence');
  }
}
const registered = new Set(entries.map(e => e.id));
for (const game of progress.games.filter(g => g.implementation === 'prototype'))
  assert(game.catalogDeclarations.some(d => registered.has(d.name)), `Prototype has no executable launcher route: ${game.id}`);
console.log(`PASS: ${entries.length} unique executable launcher modules, source-title joins and progress owners. Original reachability/parity remain unverified.`);
