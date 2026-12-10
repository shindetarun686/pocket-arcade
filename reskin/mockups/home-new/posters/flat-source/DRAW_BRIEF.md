# Poster drawing brief (flat, hand-drawn style)

Folder: C:\Users\DELL\AppData\Local\Temp\claude\s\390680718061\scratchpad\flat
- posters.js: shared helpers (INK, CREAM, S stroke attrs, R rect, C circle, T text, heart, spade, pips, die) and 12 finished posters. READ IT FIRST and copy its style exactly. Do not edit posters.js.
- Your file: partX.js (given in your task). Write only that file. It runs after posters.js in the same page, so use the helpers directly and add posters with
  P.push({ id: '<ID>', name: '<Name>', bg: '<hex>', title: '<hex>', art: `...svg markup...` });
  (art may be an IIFE string like the samples). Unique ids inside clipPath/defs: prefix with your poster id.
- Canvas is 800 x 800 (viewBox). Title is drawn by svg() at top-left (x 64, baseline ~118; long names wrap to 2 lines, bar ends ~y 200). Keep the top-left 520 x 220 area clear of busy art (art may pass behind the right half of the title area).
- Style rules (must): one solid background colour; flat fills only; dark ink outline (use S = 8px INK stroke) on main objects; CREAM for white things; illustration big, about 60-75% of the poster, slightly rotated or cropped off the right/bottom edge like a close-up; no gradients, no glow, no sparkles, no light rays, no shadows except a flat offset copy of a shape (like the Tap Match tiles); simple, friendly, readable at 180 px.
- Palette (bg / title): wine #7A2238 / #F6D9A8; rose #D98C86 / #4A1726; sand #E9D6B4 / #7A2238; terracotta #C8643F / #3A1A14; mustard #E0A43E / #4A2A10; sage #8FA67A / #23331C; olive #5E6B34 / #F4E6C4; teal #2F5E5B / #F3E3C3 (or #F2C766); ink blue #2C3E55 / #F2C766; cocoa #7A4A36 / #F6D9A8; cream #F1E4CC / #7A2238. Object colours: burgundy #A3344E, mustard #E0A43E/#F2C94C, sage #6F9A5B, blue #4F7FA8, rose #D98C86, cream, ink. Avoid purple. Vary backgrounds so neighbours differ; do not use the same bg for more than 2 of your 12.
- Each picture must clearly show the game (what you see when you play it), using the game description given.
- Check your work: render with Edge headless, one at a time:
  "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --window-size=1960,1100 --force-device-scale-factor=1 --screenshot="C:\\Users\\DELL\\AppData\\Local\\Temp\\claude\\s\\390680718061\\scratchpad\\flat\\checkX.png" "file:///C:/Users/DELL/AppData/Local/Temp/claude/s/390680718061/scratchpad/flat/all.html?only=ID1,ID2,..."
  then Read the PNG and fix anything broken, cramped, unclear, off-centre or overlapping the title. Iterate at least twice. Other parts may be empty or in progress; ignore them. If a JS error breaks the page, check your syntax with: node -e "require('fs');new Function(require('fs').readFileSync('partX.js','utf8'))"
- Report: one line per poster (what it shows, bg colour) and anything you are unhappy with.
