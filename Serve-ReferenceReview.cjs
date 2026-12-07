'use strict';
// Loopback-only review/download helper. Only these exact artifacts are served.
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const files = new Map([
  ['/PocketArcadeOffline-0.4.1-reference.apk', [path.join(__dirname,'Builds/AndroidReferenceReview/PocketArcadeOffline-0.4.1-reference.apk'),'application/vnd.android.package-archive']],
  ['/menu.png', [path.join(__dirname,'UIReview/reference-implementation-20261121/menu-original-before-after.png'),'image/png']],
  ['/water.png', [path.join(__dirname,'UIReview/reference-implementation-20261121/water-original-before-after.png'),'image/png']],
  ['/pour.png', [path.join(__dirname,'UIReview/reference-implementation-20261121/player-captures/water-sort-pouring.png'),'image/png']],
  ['/verification.json', [path.join(__dirname,'Builds/AndroidReferenceReview/verification.json'),'application/json']],
]);
const html = Buffer.from(`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Pocket Arcade - reference review</title><style>body{margin:0;background:#f3ece7;color:#3c3042;font:16px/1.6 system-ui,sans-serif}main{max-width:1100px;margin:auto;padding:28px 20px}h1{line-height:1.2}p{max-width:850px}a{color:#694879}.download{display:inline-block;background:#714e83;color:#fff;padding:13px 22px;border-radius:12px;text-decoration:none}img{display:block;width:100%;height:auto;margin:18px 0;border-radius:12px}small{color:#756778}figure{margin:32px 0}figcaption{font-weight:650}</style><main><h1>Pocket Arcade: reference review</h1><p>First reference-backed batch: twenty original poster images, recorded launcher/settings treatment and improved Water Sort graphics and motion. Existing rules and save keys are preserved.</p><a class="download" href="/PocketArcadeOffline-0.4.1-reference.apk" download>Download Android reference APK 0.4.1</a><p><small>Android 7.1+ review build. Packaging checks are separate from device testing. Original parity and physical Android execution are not certified. This is an image review/download page, not a browser-playable game.</small></p><figure><figcaption>Original recording / earlier Unity review / updated Unity player</figcaption><img src="/menu.png" alt="Source-labeled original, before and actual updated menu comparison"></figure><figure><figcaption>Water Sort: retain the current board and compare presentation</figcaption><img src="/water.png" alt="Original Medium board versus earlier and updated Unity Easy boards"></figure><p><a href="/pour.png">View actual mid-pour capture</a> · <a href="/verification.json">APK verification report</a></p><p><small>The other nineteen gameplay screens remain working but are not original-reference visual matches yet. Recovered artwork/font redistribution rights remain unverified; this is not a store-release certification.</small></p></main></html>`);
http.createServer((req,res)=>{
  if (!['GET','HEAD'].includes(req.method)) {res.writeHead(405).end();return;}
  let pathname;try{pathname=new URL(req.url,'http://localhost').pathname;}catch{res.writeHead(400).end();return;}
  const headers={'Cache-Control':'no-store','X-Content-Type-Options':'nosniff'};
  if(pathname==='/'){res.writeHead(200,{...headers,'Content-Type':'text/html; charset=utf-8','Content-Length':html.length});res.end(req.method==='HEAD'?undefined:html);return;}
  const entry=files.get(pathname);if(!entry){res.writeHead(404).end();return;}
  fs.stat(entry[0],(error,stat)=>{
    if(error||!stat.isFile()){res.writeHead(404).end('Artifact is not ready.');return;}
    const response={...headers,'Content-Type':entry[1],'Content-Length':stat.size};
    if(pathname.endsWith('.apk'))response['Content-Disposition']='attachment; filename="PocketArcadeOffline-0.4.1-reference.apk"';
    res.writeHead(200,response);if(req.method==='HEAD')res.end();else fs.createReadStream(entry[0]).on('error',()=>res.destroy()).pipe(res);
  });
}).listen(4177,'127.0.0.1',()=>console.log('Reference review/download: http://127.0.0.1:4177'));
