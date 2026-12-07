'use strict';
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const apk = path.join(__dirname, 'Builds/AndroidPreview/PocketArcadeOffline-Preview-universal.apk');
const size = fs.statSync(apk).size;
const server = http.createServer((req, res) => {
  const pathname = new URL(req.url, 'http://localhost').pathname;
  if (!['/', '/PocketArcadeOffline.apk'].includes(pathname)) { res.writeHead(404).end(); return; }
  if (!['GET', 'HEAD'].includes(req.method)) { res.writeHead(405, {Allow: 'GET, HEAD'}).end(); return; }
  let start = 0, end = size - 1, status = 200;
  if (req.headers.range) {
    const match = /^bytes=(\d+)-(\d*)$/.exec(req.headers.range);
    if (!match) { res.writeHead(416, {'Content-Range': 'bytes */' + size}).end(); return; }
    start = Number(match[1]);
    end = match[2] ? Math.min(Number(match[2]), size - 1) : size - 1;
    if (!Number.isSafeInteger(start) || start > end) { res.writeHead(416, {'Content-Range': 'bytes */' + size}).end(); return; }
    status = 206;
  }
  const headers = {
    'Content-Type': 'application/vnd.android.package-archive',
    'Content-Disposition': 'attachment; filename="PocketArcadeOffline.apk"',
    'Content-Length': end - start + 1,
    'Accept-Ranges': 'bytes',
    'Cache-Control': 'no-store',
    'X-Content-Type-Options': 'nosniff'
  };
  if (status === 206) headers['Content-Range'] = 'bytes ' + start + '-' + end + '/' + size;
  res.writeHead(status, headers);
  if (req.method === 'HEAD') { res.end(); return; }
  const stream = fs.createReadStream(apk, {start, end});
  stream.on('error', () => res.destroy());
  res.on('close', () => stream.destroy());
  stream.pipe(res);
});
server.on('error', error => { console.error(error.message); process.exit(1); });
server.listen(4175, '127.0.0.1', () => console.log('APK download: http://127.0.0.1:4175/PocketArcadeOffline.apk'));
