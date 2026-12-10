// part A
// 1 Ping Pong
P.push({ id: '1_PINGPONG', name: 'Ping Pong', bg: '#C8643F', title: '#3A1A14', art: (() => {
  let g = `<g transform="rotate(-12 560 620)">${R(150, 330, 800, 580, '#4F7FA8', 22)}`;
  g += `<rect x="178" y="358" width="744" height="524" rx="6" fill="none" stroke="${CREAM}" stroke-width="10"/><line x1="178" y1="620" x2="922" y2="620" stroke="${CREAM}" stroke-width="8"/>`;
  g += `<rect x="530" y="300" width="36" height="640" rx="8" fill="${CREAM}" ${S}/>`;
  for (let y = 330; y < 930; y += 40) g += `<line x1="534" y1="${y}" x2="562" y2="${y}" stroke="${INK}" stroke-width="3" opacity=".5"/>`;
  g += '</g>';
  g += `<g transform="rotate(28 300 640)"><rect x="272" y="700" width="56" height="190" rx="18" fill="#C98B2E" ${S}/>${C(300, 620, 130, '#A3344E')}<path d="M190 620 A110 110 0 0 1 410 620" fill="none" stroke="${INK}" stroke-width="5" opacity=".35"/></g>`;
  g += C(650, 410, 44, CREAM);
  return g;
})() });
// 2 Pool
P.push({ id: '3_POOL', name: 'Pool', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  let g = `<g transform="rotate(-10 560 620)">${R(110, 280, 900, 640, '#8A5A3C', 40)}${R(160, 330, 800, 540, '#6F9A5B', 14)}`;
  g += `<circle cx="168" cy="338" r="30" fill="${INK}"/><circle cx="168" cy="862" r="30" fill="${INK}"/><circle cx="560" cy="330" r="28" fill="${INK}"/><circle cx="560" cy="870" r="28" fill="${INK}"/>`;
  const cols = ['#F2C94C', '#4F7FA8', '#A3344E', '#6F9A5B', '#D98C86', '#C8643F', INK, '#F2C94C', '#4F7FA8', '#A3344E', '#6F9A5B', '#D98C86', '#C8643F', '#4F7FA8', '#F2C94C'];
  let k = 0; const r = 46, ax = 470, ay = 610;
  for (let c = 0; c < 5; c++) for (let i = 0; i <= c; i++) {
    const x = ax + c * r * 1.75, y = ay + (i - c / 2) * r * 2.04, f = cols[k++];
    g += C(x, y, r, f) + (k == 7 ? T(x, y + 15, 40, CREAM, '8') : `<circle cx="${x}" cy="${y}" r="17" fill="${CREAM}"/>`);
  }
  g += C(260, 610, 46, CREAM) + '</g>';
  g += `<g transform="rotate(14 150 600)"><rect x="-200" y="610" width="440" height="30" rx="15" fill="#E9C49A" ${S}/><rect x="-200" y="610" width="200" height="30" rx="15" fill="${INK}" ${S}/><rect x="224" y="610" width="26" height="30" rx="8" fill="#4F7FA8" ${S}/></g>`;
  return g;
})() });
// 3 Tic Tac Toe
P.push({ id: '4_TRIS', name: 'Tic Tac Toe', bg: '#E9D6B4', title: '#7A2238', art: (() => {
  let g = `<g transform="rotate(-8 560 600)">${R(170, 250, 720, 720, CREAM, 26)}`;
  const ln = (x1, y1, x2, y2, w = 16) => `<path d="M${x1} ${y1} L${x2} ${y2}" stroke="${INK}" stroke-width="${w}" stroke-linecap="round"/>`;
  g += ln(410, 290, 410, 930) + ln(650, 290, 650, 930) + ln(210, 490, 850, 490) + ln(210, 730, 850, 730);
  const X = (cx, cy) => `<path d="M${cx - 62} ${cy - 62} L${cx + 62} ${cy + 62} M${cx + 62} ${cy - 62} L${cx - 62} ${cy + 62}" stroke="${INK}" stroke-width="46" stroke-linecap="round"/><path d="M${cx - 62} ${cy - 62} L${cx + 62} ${cy + 62} M${cx + 62} ${cy - 62} L${cx - 62} ${cy + 62}" stroke="#A3344E" stroke-width="28" stroke-linecap="round"/>`;
  const O = (cx, cy) => `<circle cx="${cx}" cy="${cy}" r="66" fill="none" stroke="${INK}" stroke-width="46"/><circle cx="${cx}" cy="${cy}" r="66" fill="none" stroke="#4F7FA8" stroke-width="28"/>`;
  const cx = i => 290 + i * 240, cy = j => 370 + j * 240;
  g += X(cx(0), cy(0)) + O(cx(1), cy(0)) + O(cx(2), cy(0)) + O(cx(0), cy(1)) + X(cx(1), cy(1)) + X(cx(2), cy(2)) + O(cx(0), cy(2));
  g += ln(cx(0) - 40, cy(0) - 40, cx(2) + 50, cy(2) + 50, 14).replace(INK, '#2A1A22');
  return g + '</g>';
})() });
// 4 Checkers
P.push({ id: '23_DAMA', name: 'Checkers', bg: '#D98C86', title: '#4A1726', art: (() => {
  const s = 120, ox = 130, oy = 280;
  let g = `<g transform="rotate(-10 560 640)">${R(ox - 30, oy - 30, s * 7 + 60, s * 6 + 60, '#7A4A36', 26)}`;
  for (let x = 0; x < 7; x++) for (let y = 0; y < 6; y++) g += `<rect x="${ox + x * s}" y="${oy + y * s}" width="${s}" height="${s}" fill="${(x + y) % 2 ? '#A3344E' : '#F1E4CC'}"/>`;
  g += `<rect x="${ox}" y="${oy}" width="${s * 7}" height="${s * 6}" fill="none" stroke="${INK}" stroke-width="8"/>`;
  const piece = (c, r, f, edge) => { const x = ox + c * s + s / 2, y = oy + r * s + s / 2; return C(x, y + 12, 46, edge) + C(x, y, 46, f) + `<circle cx="${x}" cy="${y}" r="28" fill="none" stroke="${INK}" stroke-width="4" opacity=".4"/>`; };
  [[1, 0], [3, 0], [0, 1], [4, 1], [3, 2]].forEach(([c, r]) => g += piece(c, r, INK, '#000'));
  [[1, 4], [5, 4], [4, 5], [6, 5], [0, 5]].forEach(([c, r]) => g += piece(c, r, CREAM, '#C9B79A'));
  // crowned king
  const kx = ox + 1 * s + s / 2, ky = oy + 2 * s + s / 2;
  g += C(kx, ky + 24, 50, '#C9B79A') + C(kx, ky + 10, 50, CREAM) + C(kx, ky - 4, 50, CREAM);
  g += `<path transform="translate(${kx} ${ky}) scale(1.25) translate(${-kx} ${-ky})" d="M${kx - 34} ${ky + 14} L${kx - 38} ${ky - 30} L${kx - 16} ${ky - 10} L${kx} ${ky - 40} L${kx + 16} ${ky - 10} L${kx + 38} ${ky - 30} L${kx + 34} ${ky + 14}Z" fill="#F2C94C" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>`;
  return g + '</g>';
})() });
// 5 Four in a Row
P.push({ id: '44_CONNECT4', name: 'Four in a Row', bg: '#8FA67A', title: '#23331C', art: (() => {
  const sp = 94, ox = 200, oy = 330;
  let holes = '', discs = '';
  const grid = [
    '.......',
    '.......',
    '...y...',
    '..yr.r.',
    '.yrryr.',
    'yrryrry'];
  grid.forEach((row, r) => [...row].forEach((v, c) => {
    const x = ox + c * sp, y = oy + r * sp;
    holes += `<circle cx="${x}" cy="${y}" r="38"/>`;
    if (v != '.') discs += C(x, y, 38, v == 'r' ? '#A3344E' : '#F2C94C') + `<circle cx="${x}" cy="${y}" r="22" fill="none" stroke="${INK}" stroke-width="4" opacity=".35"/>`;
    else discs += `<circle cx="${x}" cy="${y}" r="38" fill="#8FA67A" stroke="${INK}" stroke-width="6"/>`;
  }));
  let g = `<g transform="rotate(-5 560 640)">`;
  g += R(ox - 80, oy - 80, sp * 7 + 60, sp * 6 + 60, '#4F7FA8', 30);
  g += discs;
  g += `<rect x="${ox - 130}" y="${oy + sp * 5 + 40}" width="${sp * 7 + 160}" height="60" rx="20" fill="#2C3E55" ${S}/>`;
  g += C(ox + 4 * sp, oy - 130, 38, '#A3344E') + `<circle cx="${ox + 4 * sp}" cy="${oy - 130}" r="22" fill="none" stroke="${INK}" stroke-width="4" opacity=".35"/>`;
  g += `<path d="M${ox + 4 * sp} ${oy - 76} L${ox + 4 * sp} ${oy - 56}" stroke="${INK}" stroke-width="8" stroke-linecap="round"/>`;
  return g + '</g>';
})() });
// 6 Memory
P.push({ id: '49_MEMORY', name: 'Memory', bg: '#2F5E5B', title: '#F2C766', art: (() => {
  const cherry = (x, y) => `<path d="M${x - 24} ${y - 4} Q${x} ${y - 80} ${x + 36} ${y - 80} Q${x + 12} ${y - 46} ${x + 26} ${y}" fill="none" ${S}/><path d="M${x + 36} ${y - 80} q30 -20 50 4 q-30 14 -50 -4Z" fill="#6F9A5B" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>${C(x - 28, y + 20, 36, '#A3344E')}${C(x + 30, y + 26, 36, '#A3344E')}`;
  const back = (x, y) => R(x, y, 190, 240, '#A3344E', 24) + `<rect x="${x + 24}" y="${y + 24}" width="142" height="192" rx="12" fill="none" stroke="#F2C766" stroke-width="6"/><path d="M${x + 95} ${y + 80} L${x + 135} ${y + 120} L${x + 95} ${y + 160} L${x + 55} ${y + 120}Z" fill="#F2C766"/>`;
  const front = (x, y) => R(x, y, 190, 240, CREAM, 24) + cherry(x + 95, y + 130);
  let g = `<g transform="rotate(-8 560 620)">`;
  const pos = (c, r) => [170 + c * 220, 290 + r * 270];
  const faces = { '1,0': 1, '2,1': 1 };
  for (let r = 0; r < 3; r++) for (let c = 0; c < 4; c++) { const [x, y] = pos(c, r); g += faces[c + ',' + r] ? front(x, y) : back(x, y); }
  return g + '</g>';
})() });
// 7 Dots and Boxes
P.push({ id: '57_DOTSBOXES', name: 'Dots and Boxes', bg: '#F1E4CC', title: '#7A2238', art: (() => {
  const sp = 160, ox = 200, oy = 300;
  const px = c => ox + c * sp, py = r => oy + r * sp;
  let g = `<g transform="rotate(-6 560 620)">`;
  const boxes = [[0, 0, '#A3344E', 'A'], [1, 0, '#A3344E', 'A'], [0, 1, '#4F7FA8', 'B'], [2, 1, '#A3344E', 'A'], [1, 2, '#4F7FA8', 'B']];
  boxes.forEach(([c, r, f, l]) => g += `<rect x="${px(c)}" y="${py(r)}" width="${sp}" height="${sp}" fill="${f}"/>` + T(px(c) + sp / 2, py(r) + sp / 2 + 34, 100, CREAM, l));
  const L = (c1, r1, c2, r2) => `<path d="M${px(c1)} ${py(r1)} L${px(c2)} ${py(r2)}" stroke="${INK}" stroke-width="14" stroke-linecap="round"/>`;
  const segs = [[0, 0, 1, 0], [1, 0, 2, 0], [2, 0, 3, 0], [0, 0, 0, 1], [1, 0, 1, 1], [2, 0, 2, 1], [0, 1, 1, 1], [1, 1, 2, 1], [0, 1, 0, 2], [1, 1, 1, 2], [0, 2, 1, 2], [2, 1, 3, 1], [2, 1, 2, 2], [3, 1, 3, 2], [2, 2, 3, 2], [1, 2, 1, 3], [1, 2, 2, 2], [2, 2, 2, 3], [1, 3, 2, 3], [3, 0, 4, 0], [3, 2, 3, 3], [0, 3, 1, 3]];
  segs.forEach(s => g += L(...s));
  for (let c = 0; c < 5; c++) for (let r = 0; r < 5; r++) g += C(px(c), py(r), 18, INK, 'stroke-width="0"');
  g += '</g>';
  g += `<g transform="rotate(-38 700 690)"><rect x="560" y="664" width="300" height="52" rx="8" fill="#F2C94C" ${S}/><rect x="820" y="664" width="60" height="52" rx="12" fill="#D98C86" ${S}/><path d="M560 664 L500 690 L560 716Z" fill="#E9C49A" ${S}/><path d="M518 682 L500 690 L518 698Z" fill="${INK}"/></g>`;
  return g;
})() });
// 8 Solitaire
P.push({ id: '58_SOLITAIRE', name: 'Solitaire', bg: '#5E6B34', title: '#F4E6C4', art: (() => {
  const w = 170, h = 240;
  const down = (x, y) => R(x, y, w, h, '#A3344E', 20) + `<rect x="${x + 16}" y="${y + 16}" width="${w - 32}" height="${h - 32}" rx="10" fill="none" stroke="#F2C766" stroke-width="5"/>`;
  const sm = (x, y, suit, k) => suit == 'h' ? heart(x, y, k, '#A3344E') : spade(x, y + 40 * k, k, INK);
  const up = (x, y, rank, suit, last) => R(x, y, w, h, CREAM, 20) + T(x + 44, y + 62, 56, suit == 'h' ? '#A3344E' : INK, rank) + sm(x + 120, y + 22, suit, .5) + (last ? sm(x + 85, y + 100, suit, 1.4) : '');
  const colsDef = [
    [0, [['K', 's'], ['Q', 'h'], ['J', 's']]],
    [1, [['9', 'h'], ['8', 's'], ['7', 'h']]],
    [2, [['5', 's'], ['4', 'h']]],
    [3, [['10', 'h'], ['9', 's']]]];
  let g = `<g transform="rotate(-6 560 620)">`;
  colsDef.forEach(([nd, ups], i) => {
    const x = 110 + i * 200; let y = 280 + (i < 2 ? 0 : 0);
    for (let d = 0; d < nd; d++) { g += down(x, y); y += 40; }
    ups.forEach(([rk, st], j) => { g += up(x, y, rk, st, j == ups.length - 1); y += 80; });
  });
  return g + '</g>';
})() });
// 9 Sliding Puzzle
P.push({ id: '60_SLIDINGPUZZLE', name: 'Sliding Puzzle', bg: '#7A4A36', title: '#F6D9A8', art: (() => {
  const t = 150, gap = 12, ox = 190, oy = 290;
  let g = `<g transform="rotate(-8 560 640)">${R(ox - 30, oy - 30, 4 * t + 5 * gap + 36, 4 * t + 5 * gap + 36, '#C98B2E', 30)}`;
  g += `<rect x="${ox - 6}" y="${oy - 6}" width="${4 * t + 5 * gap}" height="${4 * t + 5 * gap}" rx="14" fill="#4A2A10"/>`;
  const order = [1, 2, 3, 4, 5, 6, 0, 7, 9, 10, 11, 8, 13, 14, 15, 12];
  order.forEach((n, i) => {
    if (!n) return;
    let x = ox + gap / 2 + (i % 4) * (t + gap), y = oy + gap / 2 + Math.floor(i / 4) * (t + gap);
    if (n == 7) x -= 60;
    const f = n % 2 ? CREAM : '#F2C94C';
    g += R(x, y, t, t, f, 20) + T(x + t / 2, y + t / 2 + 30, 86, n == 7 ? '#A3344E' : INK, n);
  });
  return g + '</g>';
})() });
// 10 Wooden Blocks
P.push({ id: '62_BLOCKPUZZLE', name: 'Wooden Blocks', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const s = 92, ox = 150, oy = 300, n = 8;
  let g = `<g transform="rotate(-7 560 640)">${R(ox - 26, oy - 26, s * n + 52, s * n + 52, '#7A4A36', 30)}`;
  for (let x = 0; x < n; x++) for (let y = 0; y < n; y++) g += `<rect x="${ox + x * s + 5}" y="${oy + y * s + 5}" width="${s - 10}" height="${s - 10}" rx="10" fill="#5A3426"/>`;
  const blk = (x, y) => `<rect x="${x + 3}" y="${y + 11}" width="${s - 6}" height="${s - 6}" rx="12" fill="#B77A3E" ${S}/><rect x="${x + 3}" y="${y + 3}" width="${s - 6}" height="${s - 6}" rx="12" fill="#E9C49A" ${S}/><path d="M${x + 22} ${y + 30} q20 -10 48 0 M${x + 22} ${y + 56} q20 10 48 0" fill="none" stroke="#B77A3E" stroke-width="5" stroke-linecap="round"/>`;
  const filled = [[0, 7], [1, 7], [2, 7], [4, 7], [5, 7], [6, 7], [7, 7], [0, 6], [1, 6], [5, 6], [6, 6], [0, 5], [6, 5], [6, 4], [7, 4], [2, 3], [3, 3], [3, 2]];
  filled.forEach(([c, r]) => g += blk(ox + c * s, oy + r * s));
  g += '</g>';
  // L piece being dropped
  g += `<g transform="rotate(10 560 520) translate(380 360)">`;
  [[0, 0], [0, 1], [1, 1], [2, 1]].forEach(([c, r]) => g += blk(c * s, r * s).replace(/#E9C49A/g, '#F2C94C').replace(/#B77A3E/g, '#C98B2E'));
  return g + '</g>';
})() });
// 11 Mancala
P.push({ id: '67_MANCALA', name: 'Mancala', bg: '#E0A43E', title: '#4A2A10', art: (() => {
  let g = `<g transform="rotate(-14 560 620)">${R(60, 400, 1060, 460, '#8A5A3C', 200)}`;
  g += `<ellipse cx="200" cy="630" rx="80" ry="170" fill="#5A3426" ${S}/>`;
  const stoneCols = ['#4F7FA8', '#6F9A5B', '#A3344E', CREAM, '#F2C94C'];
  let seed = 3; const rnd = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
  const stones = (cx, cy, n, spread) => { let s = ''; for (let i = 0; i < n; i++) { const a = rnd() * 6.28, d = rnd() * spread; s += `<circle cx="${(cx + Math.cos(a) * d).toFixed(1)}" cy="${(cy + Math.sin(a) * d).toFixed(1)}" r="22" fill="${stoneCols[i % 5]}" stroke="${INK}" stroke-width="5"/>`; } return s; };
  g += stones(200, 630, 9, 80);
  [528, 732].forEach((y, row) => { for (let i = 0; i < 4; i++) { const x = 380 + i * 190; g += `<circle cx="${x}" cy="${y}" r="80" fill="#5A3426" ${S}/>` + stones(x, y, 3 + ((i + row * 2) % 3), 34); } });
  return g + '</g>';
})() });
// 12 Flappy Dunk
P.push({ id: '72_FLAPPYDUNK', name: 'Flappy Jump', bg: '#2F5E5B', title: '#F3E3C3', art: (() => {
  const rx = 470, ry = 610; // rim centre
  let g = `<g transform="translate(420 560) scale(1.22) translate(-470 -560)"><path d="M60 840 Q170 520 330 470" fill="none" stroke="${CREAM}" stroke-width="10" stroke-linecap="round" stroke-dasharray="4 34" opacity=".8"/>`;
  g += R(650, 300, 150, 300, CREAM, 18) + `<rect x="680" y="480" width="70" height="56" rx="6" fill="none" stroke="#A3344E" stroke-width="8"/>`;
  g += `<rect x="580" y="596" width="96" height="24" rx="8" fill="#A3344E" ${S}/>`;
  g += `<path d="M${rx - 120} ${ry} A120 26 0 0 1 ${rx + 120} ${ry}" fill="none" stroke="${INK}" stroke-width="22"/><path d="M${rx - 120} ${ry} A120 26 0 0 1 ${rx + 120} ${ry}" fill="none" stroke="#A3344E" stroke-width="10"/>`;
  // ball with wings
  const bx = 430, by = 490, br = 96;
  g += `<path d="M${bx - 80} ${by - 20} Q${bx - 220} ${by - 130} ${bx - 210} ${by - 10} Q${bx - 190} ${by + 30} ${bx - 90} ${by + 20}Z" fill="${CREAM}" ${S}/><path d="M${bx - 150} ${by - 60} L${bx - 110} ${by - 10} M${bx - 190} ${by - 40} L${bx - 120} ${by + 10}" stroke="${INK}" stroke-width="5" stroke-linecap="round"/>`;
  g += `<path d="M${bx + 80} ${by - 20} Q${bx + 220} ${by - 130} ${bx + 210} ${by - 10} Q${bx + 190} ${by + 30} ${bx + 90} ${by + 20}Z" fill="${CREAM}" ${S}/>`;
  g += C(bx, by, br, '#E0A43E');
  g += `<path d="M${bx - br} ${by} L${bx + br} ${by} M${bx} ${by - br} L${bx} ${by + br} M${bx - 66} ${by - 70} Q${bx - 20} ${by} ${bx - 66} ${by + 70} M${bx + 66} ${by - 70} Q${bx + 20} ${by} ${bx + 66} ${by + 70}" fill="none" stroke="${INK}" stroke-width="6"/>`;
  // net in front
  const net = `M${rx - 116} ${ry + 8} L${rx - 80} ${ry + 180} L${rx + 80} ${ry + 180} L${rx + 116} ${ry + 8}`;
  g += `<path d="${net}" fill="none" ${S}/><path d="${net}" fill="none" stroke="${CREAM}" stroke-width="3"/>`;
  for (let i = 0; i < 5; i++) { const t = -1 + i * .5; g += `<path d="M${rx + t * 116} ${ry + 20} L${rx + t * 80 + (i < 4 ? 40 : -40)} ${ry + 180}" stroke="${CREAM}" stroke-width="8" stroke-linecap="round"/>`; }
  for (let k = 1; k < 4; k++) { const y = ry + k * 45, hw = 116 - k * 9; g += `<path d="M${rx - hw} ${y} Q${rx} ${y + 16} ${rx + hw} ${y}" fill="none" stroke="${CREAM}" stroke-width="8" stroke-linecap="round"/>`; }
  g += `<path d="M${rx - 120} ${ry} A120 26 0 0 0 ${rx + 120} ${ry}" fill="none" stroke="${INK}" stroke-width="22"/><path d="M${rx - 120} ${ry} A120 26 0 0 0 ${rx + 120} ${ry}" fill="none" stroke="#A3344E" stroke-width="10"/>`;
  return g + '</g>';
})() });
