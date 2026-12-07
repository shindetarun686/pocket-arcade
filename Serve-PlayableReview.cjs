'use strict';
// Serve the fresh Unity WebAssembly export, not the APK download/review page.
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const build = process.argv[2] || 'ReferenceReviewWeb';
if (!['ReferenceReviewWeb', 'SetupNutsReviewWeb', 'Setup60ReviewWeb-staging', 'RuntimeEvidenceReviewWeb', 'ThumbnailParityWeb'].includes(build)) throw new Error('Unknown playable export.');
const port = build === 'ThumbnailParityWeb' ? 4182 : build === 'RuntimeEvidenceReviewWeb' ? 4181 : build === 'Setup60ReviewWeb-staging' ? 4180 : build === 'SetupNutsReviewWeb' ? 4179 : 4178;
const root = path.resolve(__dirname, 'Builds', build);
const summary = JSON.parse(fs.readFileSync(path.join(root, 'build-summary.json'), 'utf8'));
if (summary.result !== 'Succeeded' || summary.target !== 'WebGL') throw new Error('A successful reference WebGL build is required.');
const mime = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream', '.json': 'application/json', '.png': 'image/png', '.ico': 'image/x-icon' };
http.createServer((req, res) => {
  if (!['GET', 'HEAD'].includes(req.method)) { res.writeHead(405, { Allow: 'GET, HEAD' }).end(); return; }
  let name;
  try { name = decodeURIComponent(new URL(req.url, 'http://127.0.0.1').pathname); }
  catch { res.writeHead(400).end(); return; }
  const filename = path.resolve(root, '.' + (name === '/' ? '/index.html' : name));
  if (!filename.startsWith(root + path.sep)) { res.writeHead(403).end(); return; }
  fs.stat(filename, (error, stat) => {
    if (error || !stat.isFile()) { res.writeHead(404).end('Not found'); return; }
    res.writeHead(200, {
      'Content-Type': mime[path.extname(filename)] || 'application/octet-stream',
      'Content-Length': stat.size, 'Cache-Control': 'no-store',
      'X-Content-Type-Options': 'nosniff',
      'Cross-Origin-Opener-Policy': 'same-origin',
      'Cross-Origin-Embedder-Policy': 'require-corp'
    });
    if (req.method === 'HEAD') res.end();
    else fs.createReadStream(filename).on('error', () => res.destroy()).pipe(res);
  });
}).listen(port, '127.0.0.1', () => console.log('Playable Unity reference build: http://127.0.0.1:' + port + '/'));
