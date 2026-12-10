// part C
const faceC = (x, y, k = 1) => `<circle cx="${x - 18 * k}" cy="${y}" r="${7 * k}" fill="${INK}"/><circle cx="${x + 18 * k}" cy="${y}" r="${7 * k}" fill="${INK}"/><path d="M${x - 14 * k} ${y + 18 * k} q${14 * k} ${12 * k} ${28 * k} 0" fill="none" stroke="${INK}" stroke-width="${5 * k}" stroke-linecap="round"/>`;
const cardC = (x, y, w, h, rank, f, rot = 0, cx = x + w / 2, cy = y + h / 2) => `<g transform="rotate(${rot} ${cx} ${cy})">${R(x, y, w, h, CREAM, 24)}${T(x + 48, y + 66, 60, f, rank)}${f === INK ? spade(x + 48 + (rank.length > 1 ? 70 : 52), y + 44, .42, f) : heart(x + 48 + (rank.length > 1 ? 70 : 52), y + 22, .45, f)}</g>`;

// Fruit Merge
P.push({ id: '95_WATERMELON', name: 'Fruit Merge', bg: '#2F5E5B', title: '#F3E3C3', art: (() => {
  let g = `<g transform="rotate(-5 470 600)"><path d="M150 300 L150 900 L790 900 L790 300" fill="#3B7470" ${S}/>`;
  g += C(320, 690, 160, '#6F9A5B') + `<ellipse cx="320" cy="690" rx="60" ry="150" fill="none" stroke="#3F6B3A" stroke-width="14"/><ellipse cx="320" cy="690" rx="125" ry="150" fill="none" stroke="#3F6B3A" stroke-width="14"/>` + `<circle cx="320" cy="690" r="160" fill="none" ${S}/>` + `<ellipse cx="320" cy="650" rx="62" ry="40" fill="#6F9A5B"/>` + faceC(320, 645, 1.3);
  g += C(625, 715, 125, '#C9CF7A') + `<path d="M548 620 Q600 715 548 810 M625 592 L625 838 M702 620 Q650 715 702 810" fill="none" stroke="#8A9A4A" stroke-width="7"/>` + `<circle cx="625" cy="715" r="125" fill="none" ${S}/>` + `<ellipse cx="625" cy="688" rx="52" ry="34" fill="#C9CF7A"/>` + faceC(625, 684, 1.1);
  const orange = (x, y, r) => C(x, y, r, '#E0A43E') + `<path d="M${x} ${y - r} q8 -26 30 -30" fill="none" ${S}/>` + faceC(x, y + 4, .9);
  g += orange(452, 470, 76) + orange(602, 500, 76);
  g += `<path d="M232 436 Q260 362 300 358 Q286 392 298 442" fill="none" ${S}/>` + C(228, 460, 36, '#A3344E') + C(300, 466, 36, '#A3344E');
  g += `<rect x="130" y="282" width="680" height="34" rx="17" fill="${CREAM}" ${S}/></g>`;
  g += `<path d="M620 186 Q630 136 670 126" fill="none" ${S}/>` + C(620, 218, 40, '#A3344E') + `<path d="M556 150 L556 200 M684 170 L684 220" stroke="${CREAM}" stroke-width="8" stroke-linecap="round"/>`;
  return g;
})() });

// Color Cards
P.push({ id: '102_CARDPARTY', name: 'Color Cards', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const card = (rot, f, n) => `<g transform="rotate(${rot} 500 1080)">${R(350, 370, 300, 430, f, 30)}<rect x="384" y="404" width="232" height="362" rx="22" fill="none" stroke="${CREAM}" stroke-width="8"/>${C(500, 585, 104, CREAM)}${T(500, 635, 140, f, n)}${T(398, 456, 50, CREAM, n)}<g transform="rotate(180 602 714)">${T(602, 732, 50, CREAM, n)}</g></g>`;
  return card(-26, '#6F9A5B', '3') + card(-9, '#4F7FA8', '8') + card(8, '#E0A43E', '1') + card(25, '#A3344E', '7');
})() });

// Block Fill
P.push({ id: '108_FILL', name: 'Block Fill', bg: '#E9D6B4', title: '#7A2238', art: (() => {
  const s = 110, x0 = 180, y0 = 268;
  const path = [[0, 0], [1, 0], [2, 0], [3, 0], [4, 0], [4, 1], [3, 1], [2, 1], [1, 1], [0, 1], [0, 2], [1, 2], [2, 2], [3, 2], [4, 2], [4, 3], [3, 3]];
  const on = new Set(path.map(p => p.join()));
  let g = `<g transform="rotate(-7 520 620)">${R(x0 - 22, y0 - 22, 5 * s + 44, 5 * s + 44, '#7A4A36', 34)}`;
  for (let c = 0; c < 5; c++) for (let r = 0; r < 5; r++) g += R(x0 + c * s + 8, y0 + r * s + 8, s - 16, s - 16, on.has(c + ',' + r) ? '#F2C94C' : CREAM, 18);
  const d = path.map(([c, r], i) => `${i ? 'L' : 'M'}${x0 + c * s + s / 2} ${y0 + r * s + s / 2}`).join(' ');
  g += `<path d="${d}" fill="none" stroke="${INK}" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/><path d="${d}" fill="none" stroke="#A3344E" stroke-width="18" stroke-linecap="round" stroke-linejoin="round"/>`;
  g += C(x0 + s / 2, y0 + s / 2, 30, '#A3344E') + C(x0 + s / 2, y0 + s / 2, 10, CREAM, 'stroke-width="0"');
  const hx = x0 + 3 * s + s / 2, hy = y0 + 3 * s + s / 2;
  g += C(hx, hy, 30, CREAM) + `<path d="M${hx + 8} ${hy - 16} L${hx - 12} ${hy} L${hx + 8} ${hy + 16}" fill="none" stroke="${INK}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`;
  return g + '</g>';
})() });

// Multi-Color Fill
P.push({ id: '108_FILL2', name: 'Multi-Color Fill', bg: '#7A4A36', title: '#F6D9A8', art: (() => {
  const s = 110, x0 = 172, y0 = 272;
  const lines = [
    ['#A3344E', [[0, 0], [1, 0], [2, 0], [3, 0], [4, 0], [4, 1]], 1],
    ['#E0A43E', [[0, 1], [1, 1], [2, 1], [2, 2]], 1],
    ['#6F9A5B', [[3, 1], [3, 2], [4, 2], [4, 3], [4, 4]], 1],
    ['#4F7FA8', [[1, 2], [0, 2], [0, 3], [0, 4], [1, 4], [2, 4]], 1],
    ['#D98C86', [[1, 3], [2, 3], [3, 3], [3, 4]], 0.66]];
  let g = `<g transform="rotate(6 520 640)">${R(x0 - 22, y0 - 22, 5 * s + 44, 5 * s + 44, INK, 34)}`;
  const tint = {};
  lines.forEach(([f, p, done]) => p.slice(0, done < 1 ? 2 : p.length).forEach(([c, r]) => tint[c + ',' + r] = f));
  for (let c = 0; c < 5; c++) for (let r = 0; r < 5; r++) g += `<rect x="${x0 + c * s + 6}" y="${y0 + r * s + 6}" width="${s - 12}" height="${s - 12}" rx="16" fill="${CREAM}"/>`;
  lines.forEach(([f, p, done]) => {
    const q = done < 1 ? p.slice(0, 2) : p;
    const d = q.map(([c, r], i) => `${i ? 'L' : 'M'}${x0 + c * s + s / 2} ${y0 + r * s + s / 2}`).join(' ');
    g += `<path d="${d}" fill="none" stroke="${INK}" stroke-width="44" stroke-linecap="round" stroke-linejoin="round"/><path d="${d}" fill="none" stroke="${f}" stroke-width="28" stroke-linecap="round" stroke-linejoin="round"/>`;
    [p[0], p[p.length - 1]].forEach(([c, r]) => g += C(x0 + c * s + s / 2, y0 + r * s + s / 2, 36, f));
  });
  return g + '</g>';
})() });

// Spiderette
P.push({ id: '109_SPIDERETTE', name: 'Spiderette', bg: '#8FA67A', title: '#23331C', art: (() => {
  let g = `<g transform="rotate(-7 420 700)">`;
  ['10', '9', '8', '7'].forEach((r, i) => g += cardC(200, 290 + i * 92, 320, 450, r, INK));
  g += spade(360, 720, 1.5, INK) + '</g>';
  // spider on a thread
  const sx = 660, sy = 500;
  g += `<path d="M${sx} -10 L${sx} ${sy - 50}" stroke="${CREAM}" stroke-width="5"/>`;
  [-1, 1].forEach(k => [-34, -12, 12, 34].forEach((a, i) => g += `<path d="M${sx + k * 30} ${sy + a * .6} Q${sx + k * (80 + i * 4)} ${sy + a - 40} ${sx + k * (100 + i * 6)} ${sy + a * 1.6 + 20}" fill="none" stroke="${INK}" stroke-width="9" stroke-linecap="round"/>`));
  g += C(sx, sy + 6, 56, INK) + `<circle cx="${sx - 20}" cy="${sy - 4}" r="16" fill="${CREAM}"/><circle cx="${sx + 20}" cy="${sy - 4}" r="16" fill="${CREAM}"/><circle cx="${sx - 17}" cy="${sy}" r="7" fill="${INK}"/><circle cx="${sx + 23}" cy="${sy}" r="7" fill="${INK}"/><path d="M${sx - 16} ${sy + 28} q16 14 32 0" fill="none" stroke="${CREAM}" stroke-width="6" stroke-linecap="round"/>`;
  return g;
})() });

// Spider Solitaire
P.push({ id: '109_SPIDERSOLITAIRE', name: 'Spider Solitaire', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  // web in the top-right corner
  let g = '', cx = 800, cy = 0;
  const ang = [95, 115, 135, 155, 175].map(a => a * Math.PI / 180);
  ang.forEach(a => g += `<line x1="${cx}" y1="${cy}" x2="${cx + 340 * Math.cos(a)}" y2="${cy + 340 * Math.sin(a)}" stroke="#F6D9A8" stroke-width="5" stroke-linecap="round"/>`);
  [90, 160, 230, 300].forEach(r => g += `<path d="${ang.map((a, i) => `${i ? 'Q' + (cx + (r - 18) * Math.cos(a - .175)) + ' ' + (cy + (r - 18) * Math.sin(a - .175)) + ' ' : 'M'}${cx + r * Math.cos(a)} ${cy + r * Math.sin(a)}`).join(' ')}" fill="none" stroke="#F6D9A8" stroke-width="5" stroke-linecap="round"/>`);
  g += `<line x1="600" y1="180" x2="600" y2="250" stroke="#F6D9A8" stroke-width="4"/>` + C(600, 270, 24, INK, 'stroke-width="0"');
  [-1, 1].forEach(k => [-10, 4, 18].forEach(a => g += `<path d="M${600 + k * 18} ${270 + a * .4} Q${600 + k * 40} ${255 + a} ${600 + k * 50} ${280 + a * 1.4}" fill="none" stroke="${INK}" stroke-width="6" stroke-linecap="round"/>`));
  g += `<circle cx="592" cy="266" r="5" fill="${CREAM}"/><circle cx="608" cy="266" r="5" fill="${CREAM}"/>`;
  // two long runs K..7 and 6..A
  g += `<g transform="rotate(-6 400 700)">`;
  ['K', 'Q', 'J', '10', '9', '8', '7'].forEach((r, i) => g += cardC(110, 290 + i * 64, 270, 380, r, INK));
  g += '</g><g transform="rotate(5 560 700)">';
  ['6', '5', '4', '3', '2', 'A'].forEach((r, i) => g += cardC(420, 340 + i * 64, 270, 380, r, INK));
  g += spade(555, 780, 1.2, INK) + '</g>';
  return g;
})() });

// Escape
P.push({ id: '110_UNBLOCKME', name: 'Escape', bg: '#E0A43E', title: '#4A2A10', art: (() => {
  const s = 100, x0 = 120, y0 = 280;
  let g = `<g transform="rotate(-5 450 620)">${R(x0 - 20, y0 - 20, 6 * s + 40, 6 * s + 40, '#7A4A36', 30)}<rect x="${x0}" y="${y0}" width="${6 * s}" height="${6 * s}" rx="10" fill="${CREAM}"/>`;
  for (let i = 1; i < 6; i++) g += `<line x1="${x0 + i * s}" y1="${y0}" x2="${x0 + i * s}" y2="${y0 + 6 * s}" stroke="${INK}" stroke-width="3" opacity=".2"/><line x1="${x0}" y1="${y0 + i * s}" x2="${x0 + 6 * s}" y2="${y0 + i * s}" stroke="${INK}" stroke-width="3" opacity=".2"/>`;
  // exit gap on the right of row 2
  g += `<rect x="${x0 + 6 * s - 2}" y="${y0 + 2 * s + 6}" width="25" height="${s - 12}" fill="${CREAM}"/>`;
  const car = (c, r, len, h, f) => {
    const x = x0 + c * s + 9, y = y0 + r * s + 9, w = (h ? len : 1) * s - 18, hh = (h ? 1 : len) * s - 18;
    const win = h ? `<rect x="${x + w - 64}" y="${y + 16}" width="34" height="${hh - 32}" rx="10" fill="${CREAM}" opacity=".85"/>` : `<rect x="${x + 16}" y="${y + 24}" width="${w - 32}" height="34" rx="10" fill="${CREAM}" opacity=".85"/>`;
    return R(x, y, w, hh, f, 24) + win;
  };
  g += car(0, 0, 3, 1, '#4F7FA8') + car(4, 0, 2, 0, '#6F9A5B') + car(3, 1, 3, 0, '#F2C94C') + car(0, 3, 2, 0, '#D98C86') + car(4, 3, 2, 1, '#E0A43E') + car(1, 4, 3, 1, '#4F7FA8') + car(5, 4, 2, 0, '#6F9A5B') + car(1, 5, 2, 1, '#D98C86');
  // red car with a face
  g += car(1, 2, 2, 1, '#A3344E') + faceC(x0 + 1 * s + 74, y0 + 2 * s + 48, .9);
  g += `<path d="M${x0 + 6 * s + 34} ${y0 + 2 * s + 30} l26 26 l-26 26" fill="none" stroke="${INK}" stroke-width="12" stroke-linecap="round" stroke-linejoin="round"/>`;
  return g + '</g>';
})() });

// Cross Sums
P.push({ id: '111_NUMBERSUMS', name: 'Cross Sums', bg: '#D98C86', title: '#4A1726', art: (() => {
  const s = 118, x0 = 270, y0 = 362;
  const n = [[3, 7, 2, 5], [6, 1, 4, 8], [9, 2, 5, 3], [4, 6, 1, 7]];
  const keep = [[1, 0, 1, 1], [0, 1, 1, 0], [1, 0, 0, 1], [0, 1, 1, 0]];
  const st = [['o', 'x', 'o', ''], ['x', '', 'o', 'x'], ['o', 'x', '', ''], ['', 'o', '', 'x']];
  let g = `<g transform="rotate(-6 520 650)">${R(x0 - 110, y0 - 110, 4 * s + 130, 4 * s + 130, CREAM, 30)}`;
  for (let i = 0; i <= 4; i++) g += `<line x1="${x0 + i * s}" y1="${y0}" x2="${x0 + i * s}" y2="${y0 + 4 * s}" stroke="${INK}" stroke-width="4" opacity=".4"/><line x1="${x0}" y1="${y0 + i * s}" x2="${x0 + 4 * s}" y2="${y0 + i * s}" stroke="${INK}" stroke-width="4" opacity=".4"/>`;
  for (let i = 0; i < 4; i++) {
    const rs = n[i].reduce((a, v, c) => a + v * keep[i][c], 0), cs = n.reduce((a, row, r) => a + row[i] * keep[r][i], 0);
    g += R(x0 - 96, y0 + i * s + 22, 84, s - 44, '#A3344E', 18) + T(x0 - 54, y0 + i * s + s / 2 + 20, 54, CREAM, rs);
    g += R(x0 + i * s + 22, y0 - 96, s - 44, 84, '#A3344E', 18) + T(x0 + i * s + s / 2, y0 - 34, 54, CREAM, cs);
  }
  n.forEach((row, r) => row.forEach((v, c) => {
    const cx = x0 + c * s + s / 2, cy = y0 + r * s + s / 2, m = st[r][c];
    if (m === 'o') g += `<circle cx="${cx}" cy="${cy}" r="44" fill="#F2C94C" ${S}/>`;
    g += T(cx, cy + 28, 80, m === 'x' ? '#D2C2A8' : INK, v);
    if (m === 'x') g += `<path d="M${cx - 32} ${cy - 32} L${cx + 32} ${cy + 32} M${cx + 32} ${cy - 32} L${cx - 32} ${cy + 32}" stroke="#A3344E" stroke-width="9" stroke-linecap="round"/>`;
  }));
  return g + '</g>';
})() });

// Archery
P.push({ id: '112_ARCHERY2', name: 'Archery', bg: '#5E6B34', title: '#F4E6C4', art: (() => {
  const cx = 540, cy = 540;
  let g = `<path d="M${cx - 150} ${cy + 200} L${cx - 230} 1000 M${cx + 150} ${cy + 200} L${cx + 230} 1000" stroke="${INK}" stroke-width="44" stroke-linecap="round"/><path d="M${cx - 150} ${cy + 200} L${cx - 230} 1000 M${cx + 150} ${cy + 200} L${cx + 230} 1000" stroke="#7A4A36" stroke-width="28" stroke-linecap="round"/>`;
  [[290, CREAM], [232, '#4F7FA8'], [174, '#A3344E'], [116, '#F2C94C'], [58, '#E0A43E']].forEach(([r, f]) => g += C(cx, cy, r, f));
  const arrow = (x, y, dx, dy) => {
    const l = Math.hypot(dx, dy), ux = dx / l, uy = dy / l, ex = x + dx, ey = y + dy, px = -uy, py = ux;
    const fl = (o, k) => `<path d="M${ex - ux * o} ${ey - uy * o} L${ex - ux * (o - 50) + px * 34 * k} ${ey - uy * (o - 50) + py * 34 * k} L${ex + px * 34 * k} ${ey + py * 34 * k} L${ex - ux * (o - 50)} ${ey - uy * (o - 50)}Z" fill="#D98C86" ${S}/>`;
    return `<line x1="${x}" y1="${y}" x2="${ex}" y2="${ey}" stroke="${INK}" stroke-width="22" stroke-linecap="round"/><line x1="${x}" y1="${y}" x2="${ex}" y2="${ey}" stroke="#F2C94C" stroke-width="8" stroke-linecap="round"/>` + fl(60, 1) + fl(60, -1) + C(x, y, 10, INK, 'stroke-width="0"');
  };
  g += arrow(552, 528, 180, 150) + arrow(460, 610, 150, 210) + arrow(650, 450, 170, 90);
  // bow at bottom left
  g += `<line x1="70" y1="380" x2="70" y2="840" stroke="${CREAM}" stroke-width="6"/><path d="M70 380 Q300 610 70 840" fill="none" stroke="${INK}" stroke-width="40" stroke-linecap="round"/><path d="M70 380 Q300 610 70 840" fill="none" stroke="#A3344E" stroke-width="24" stroke-linecap="round"/>` + R(160, 570, 44, 80, '#7A4A36', 12);
  return g;
})() });

// Number Merge
P.push({ id: '115_NUMBERDROP', name: 'Number Merge', bg: '#C8643F', title: '#3A1A14', art: (() => {
  const w = 130, x0 = 160, yb = 640;
  const col = { 2: CREAM, 4: '#D98C86', 8: '#F2C94C', 16: '#6F9A5B', 32: '#4F7FA8', 64: '#A3344E' };
  const blk = (x, y, v) => R(x + 8, y + 8, w - 16, w - 16, col[v], 22) + T(x + w / 2, y + w / 2 + 24, v > 9 ? 62 : 76, v === 2 || v === 8 || v === 4 ? INK : CREAM, v);
  let g = `<g transform="rotate(-5 480 640)">${R(x0 - 20, 262, 5 * w + 40, 760, INK, 30)}`;
  for (let i = 1; i < 5; i++) g += `<line x1="${x0 + i * w}" y1="290" x2="${x0 + i * w}" y2="1040" stroke="${CREAM}" stroke-width="3" opacity=".25"/>`;
  [[32, 4, 2], [64, 16], [8], [16, 2, 4], [4, 32]].forEach((st, c) => st.forEach((v, r) => g += blk(x0 + c * w, yb - r * w, v)));
  // falling 8 above the 8
  g += `<path d="M${x0 + 2 * w + 40} 296 L${x0 + 2 * w + 40} 336 M${x0 + 2 * w + 90} 296 L${x0 + 2 * w + 90} 336" stroke="${CREAM}" stroke-width="8" stroke-linecap="round"/>`;
  g += blk(x0 + 2 * w, 350, 8) + `<path d="M${x0 + 2 * w + 45} ${yb - 100} l20 20 l20 -20 M${x0 + 2 * w + 45} ${yb - 60} l20 20 l20 -20" fill="none" stroke="${CREAM}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`;
  return g + '</g>';
})() });

// Color Blocks
P.push({ id: '116_BLOCKBLAST', name: 'Color Blocks', bg: '#F1E4CC', title: '#7A2238', art: (() => {
  const s = 72, x0 = 140, y0 = 272, n = 7;
  const map = ['..BB...', '.MMB.S.', 'R.M..SS', 'XXXXXXX', 'RR.GG.S', '.R.G.MM', 'BBB..M.'];
  const col = { R: '#A3344E', M: '#E0A43E', B: '#4F7FA8', S: '#6F9A5B', G: '#D98C86', X: '#F2C94C' };
  let g = `<g transform="rotate(-5 470 600)">${R(x0 - 18, y0 - 18, n * s + 36, n * s + 36, '#2C3E55', 28)}`;
  map.forEach((row, r) => [...row].forEach((ch, c) => {
    const x = x0 + c * s, y = y0 + r * s;
    g += ch === '.' ? `<rect x="${x + 5}" y="${y + 5}" width="${s - 10}" height="${s - 10}" rx="12" fill="#3D5272"/>` : R(x + 6, y + 6, s - 12, s - 12, col[ch], 14);
  }));
  g += `<rect x="${x0 - 8}" y="${y0 + 3 * s - 7}" width="${n * s + 16}" height="${s + 14}" rx="20" fill="none" stroke="${CREAM}" stroke-width="10"/>`;
  g += '</g>';
  // L piece waiting below
  const L = [[0, 0], [0, 1], [1, 1], [2, 1]];
  g += `<g transform="rotate(-12 760 600)">` + L.map(([c, r]) => R(684 + c * 80, 610 + r * 80, 74, 74, '#6F9A5B', 16)).join('') + '</g>';
  return g;
})() });

// Nuts and Bolts
P.push({ id: '118_RINGSORT', name: 'Nuts and Bolts', bg: '#2F5E5B', title: '#F2C766', art: (() => {
  const nut = (x, y, f) => R(x - 88, y, 176, 62, f, 12) + `<path d="M${x - 34} ${y + 6} L${x - 34} ${y + 56} M${x + 34} ${y + 6} L${x + 34} ${y + 56}" stroke="${INK}" stroke-width="5"/>`;
  const bolt = (x, stack) => {
    let b = `<rect x="${x - 22}" y="320" width="44" height="420" rx="16" fill="#C9B48E" ${S}/>`;
    for (let y = 350; y < 700; y += 34) b += `<line x1="${x - 18}" y1="${y}" x2="${x + 18}" y2="${y + 10}" stroke="${INK}" stroke-width="4" opacity=".45"/>`;
    stack.forEach((f, i) => b += nut(x, 660 - i * 64, f));
    return b;
  };
  let g = `<g transform="rotate(-5 480 650)">${R(70, 722, 780, 200, '#7A4A36', 30)}`;
  g += bolt(230, ['#4F7FA8', '#A3344E', '#4F7FA8', '#E0A43E']) + bolt(470, ['#A3344E', '#A3344E', '#A3344E']) + bolt(710, ['#E0A43E', '#4F7FA8', '#6F9A5B']);
  g += nut(470, 228, '#A3344E') + `<path d="M440 326 L470 296 L500 326" fill="none" stroke="#F2C766" stroke-width="10" stroke-linecap="round" stroke-linejoin="round"/>`;
  return g + '</g>';
})() });
