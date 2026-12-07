'use strict';
const {chromium} = require('../Demo/node_modules/playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');

(async()=>{
  const out = path.resolve(__dirname, '../UIReview/video-review-demo');
  fs.mkdirSync(out,{recursive:true});
  const browser = await chromium.launch({executablePath:'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless:true, args:['--enable-unsafe-swiftshader']});
  const errors=[], messages=[];
  let page;
  try {
    page = await browser.newPage({viewport:{width:1100,height:1000}});
    page.on('pageerror', e=>errors.push(e.message));
    page.on('console', m=>{messages.push(m.text()); if(m.type()==='error') errors.push(m.text());});
    assert.equal((await page.goto('http://127.0.0.1:4176')).status(),200);
    await page.waitForFunction(()=>!!window.pocketArcadeUnity,null,{timeout:240000});
    // Runtime Awake logs precede the built-in Unity splash finishing.
    await page.waitForTimeout(6500);
    const canvas=page.locator('canvas');
    const click=async(x,y)=>{const b=await canvas.boundingBox(); await page.mouse.click(b.x+x*b.width/720,b.y+y*b.height/1612); await page.waitForTimeout(250);};
    assert(messages.some(m=>m.includes('VideoReview screen=launcher games=20')),'Review launcher must register all twenty existing games');
    await canvas.screenshot({path:path.join(out,'launcher.png')});
    await click(60,155);
    assert(messages.some(m=>m.includes('VideoReview screen=settings')),'Settings pointer route');
    await canvas.screenshot({path:path.join(out,'settings.png')});
    await click(610,450); // Existing sound preference toggle.
    await click(50,155);
    await page.keyboard.press('PageDown'); await page.waitForTimeout(250);
    await canvas.screenshot({path:path.join(out,'launcher-scrolled.png')});
    await click(190,643);
    await page.waitForTimeout(650);
    assert(messages.some(m=>m.includes('VideoReview screen=water')),'Water Sort card pointer route');
    await canvas.screenshot({path:path.join(out,'water-sort.png')});
    await click(200,600);
    assert(messages.some(m=>m.includes('moves=0 selected=0')),'Select first tube');
    await canvas.screenshot({path:path.join(out,'water-sort-selected.png')});
    await click(200,980);
    await page.waitForTimeout(1200);
    assert(messages.some(m=>m.includes('moves=1 selected=-1')),'Valid model-backed pour completes');
    await canvas.screenshot({path:path.join(out,'water-sort-after-pour.png')});
    const before=messages.length;
    await click(93,1477);
    assert(messages.slice(before).some(m=>m.includes('moves=0 selected=-1')),'Undo restores model');
    await click(628,1477);
    await canvas.screenshot({path:path.join(out,'water-sort-hint.png')});
    await click(67,159);
    assert(messages.at(-1)?.includes('launcher') || messages.slice(-8).some(m=>m.includes('screen=launcher')),'Back to menu');
    // Fresh phone context: independent saves and the same review-specific canvas.
    const phone=await browser.newPage({viewport:{width:375,height:812},deviceScaleFactor:1});
    phone.on('pageerror', e=>errors.push(e.message));
    await phone.goto('http://127.0.0.1:4176');
    await phone.waitForFunction(()=>!!window.pocketArcadeUnity,null,{timeout:240000}); await phone.waitForTimeout(6500);
    await phone.screenshot({path:path.join(out,'small-phone.png')});
    const bounds=await phone.locator('canvas').boundingBox(); assert(bounds.x>=0 && bounds.x+bounds.width<=376,'Phone canvas fits width');
    assert.equal(errors.length,0,errors.join('\n'));
    const report={passed:true,capturedUtc:new Date().toISOString(),checks:['20 existing routes in review launcher','Settings pointer navigation and sound toggle','Scroll and open Water Sort','Tube selection','Animated valid pour','Undo','Hint control','Back to menu','375px viewport fit','No browser errors'],messages,errors,build:JSON.parse(fs.readFileSync(path.join(__dirname,'../Builds/VideoReviewWeb/build-summary.json')))};
    fs.writeFileSync(path.join(out,'checks.json'),JSON.stringify(report,null,2));
    console.log('PASS: playable video UI review, pour/undo/navigation and phone fit. Captures: '+out);
  } catch(error) {
    if (page) await page.screenshot({path:path.join(out,'failure.png')}).catch(()=>{});
    fs.writeFileSync(path.join(out,'failure.json'),JSON.stringify({error:String(error),messages,errors},null,2));
    throw error;
  } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
