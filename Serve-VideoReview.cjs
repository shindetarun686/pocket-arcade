'use strict';
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const root = path.join(__dirname, 'Builds/VideoReviewWeb');
const mime = { '.html':'text/html; charset=utf-8', '.js':'application/javascript', '.wasm':'application/wasm', '.json':'application/json', '.data':'application/octet-stream', '.png':'image/png' };
http.createServer((req,res) => {
  let name;
  try { name = decodeURIComponent(new URL(req.url, 'http://localhost').pathname); } catch { res.writeHead(400).end(); return; }
  const file = path.resolve(root, '.' + (name === '/' ? '/index.html' : name));
  if (!file.startsWith(root + path.sep) || !['GET','HEAD'].includes(req.method)) { res.writeHead(403).end(); return; }
  fs.stat(file,(err,stat) => {
    if (err || !stat.isFile()) { res.writeHead(404).end('Demo is building. Please reload shortly.'); return; }
    res.writeHead(200,{'Content-Type':mime[path.extname(file)] || 'application/octet-stream','Content-Length':stat.size,'Cache-Control':'no-store','X-Content-Type-Options':'nosniff'});
    if (req.method === 'HEAD') res.end(); else fs.createReadStream(file).on('error',()=>res.destroy()).pipe(res);
  });
}).listen(4176, '127.0.0.1',()=>console.log('Video reference demo: http://127.0.0.1:4176'));
