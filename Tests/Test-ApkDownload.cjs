'use strict';
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const expected = JSON.parse(fs.readFileSync(path.join(__dirname, '../Builds/AndroidPreview/verification.json'), 'utf8').replace(/^\uFEFF/, ''));
const req = http.get('http://127.0.0.1:4175/PocketArcadeOffline.apk', res => {
  if (res.statusCode !== 200 || !/attachment/.test(res.headers['content-disposition'] || '')) throw new Error('Expected an APK attachment response.');
  const hash = crypto.createHash('sha256');
  let size = 0;
  res.on('data', data => { size += data.length; hash.update(data); });
  res.on('end', () => {
    if (size !== expected.sizeBytes || hash.digest('hex') !== expected.sha256) throw new Error('Downloaded APK does not match the verified file.');
    console.log('PASS: HTTP download delivers the verified APK, ' + size + ' bytes.');
  });
  res.on('error', error => { throw error; });
});
req.setTimeout(30000, () => req.destroy(new Error('Download timed out.')));
req.on('error', error => { console.error(error.message); process.exitCode = 1; });
