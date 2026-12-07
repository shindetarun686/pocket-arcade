const {chromium}=require('../Demo/node_modules/playwright-core');
const fs=require('node:fs');
const path=require('node:path');
const {pathToFileURL}=require('node:url');
(async()=>{
  const out=path.join(__dirname,'approval-2026-11-21');fs.mkdirSync(out,{recursive:true});
  const browser=await chromium.launch({executablePath:'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',headless:true});
  try{
    const page=await browser.newPage({viewport:{width:1240,height:1050},deviceScaleFactor:1});
    for(const screen of ['menu','water']){
      const url=pathToFileURL(path.join(__dirname,'approval-preview.html'));url.searchParams.set('screen',screen);
      await page.goto(url.href);
      await page.locator('img').evaluateAll(images=>Promise.all(images.map(image=>image.decode())));
      await page.locator('article').screenshot({path:path.join(out,`${screen}-original-vs-current.png`)});
    }
    console.log('Saved original/current approval images to '+out);
  }finally{await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1;});
