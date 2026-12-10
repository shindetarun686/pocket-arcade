// part B
// 73 Number Slide
P.push({ id: '73_2048', name: 'Number Slide', bg: '#E0A43E', title: '#4A2A10', art: (() => {
  const x0 = 170, y0 = 270, cs = 150, gap = 16;
  let g = `<g transform="rotate(-8 510 610)">${R(x0, y0 + 16, 680, 680, '#B07428', 34)}${R(x0, y0, 680, 680, '#7A4A36', 34)}`;
  const col = { 2: [CREAM, INK], 4: ['#F1E4CC', INK], 8: ['#D98C86', INK], 16: ['#C8643F', CREAM], 32: ['#A3344E', CREAM], 64: ['#6F9A5B', CREAM], 2048: ['#F2C94C', INK] };
  const d = [[2, '', 4, 8], ['', 16, 32, 2], [4, 64, 2048, ''], ['', 2, 8, 4]];
  d.forEach((row, r) => row.forEach((v, c) => {
    const x = x0 + gap + c * (cs + gap), y = y0 + gap + r * (cs + gap);
    if (v === '') { g += `<rect x="${x}" y="${y}" width="${cs}" height="${cs}" rx="20" fill="#946048"/>`; return; }
    const [f, t] = col[v], s = String(v).length > 3 ? 54 : String(v).length > 1 ? 80 : 100;
    g += R(x, y, cs, cs, f, 20) + T(x + cs / 2, y + cs / 2 + s * .36, s, t, v);
  }));
  return g + '</g>';
})() });
// 74 Word Guess
P.push({ id: '74_WORDLE', name: 'Word Guess', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const G = '#A79C8E', Y = '#E0A43E', N = '#6F9A5B';
  const rows = [['CRANE', [G, N, N, G, N]], ['PLATE', [Y, G, N, G, N]], ['GRAPE', [N, N, N, N, N]], ['', []], ['', []]];
  let g = '<g transform="rotate(-7 460 600)">';
  rows.forEach(([w, c], r) => { for (let i = 0; i < 5; i++) {
    const x = 120 + i * 136, y = 270 + r * 136;
    g += w ? R(x, y, 120, 120, c[i], 16) + T(x + 60, y + 90, 84, CREAM, w[i]) : R(x, y, 120, 120, '#3B5170', 16);
  } });
  return g + '</g>';
})() });
// 75 Word Finder
P.push({ id: '75_WORDFINDER', name: 'Word Finder', bg: '#E9D6B4', title: '#7A2238', art: (() => {
  const L = ['QBDWMK', 'PLAYXE', 'ZOTHSN', 'RUJGFI', 'MSEACV', 'WKODLY'];
  const x0 = 150, y0 = 260, cs = 108;
  let g = `<g transform="rotate(-9 480 590)">${R(x0 - 20, y0 - 20, 6 * cs + 40, 6 * cs + 40, CREAM, 30)}`;
  g += `<rect x="${x0 + 6}" y="${y0 + cs + 10}" width="${4 * cs - 12}" height="${cs - 20}" rx="44" fill="#F2C94C" ${S}/>`;
  g += `<rect x="${x0 + 5 * cs + 10}" y="${y0 + 6}" width="${cs - 20}" height="${4 * cs - 12}" rx="44" fill="#D98C86" ${S}/>`;
  L.forEach((row, r) => [...row].forEach((ch, c) => g += T(x0 + c * cs + cs / 2, y0 + r * cs + cs / 2 + 26, 72, INK, ch)));
  g += '</g>';
  // magnifier
  g += `<g transform="translate(600 680) rotate(-35) scale(.9) translate(-560 -650)"><rect x="530" y="760" width="60" height="230" rx="24" fill="#A3344E" ${S}/>${C(560, 650, 120, '#FBF3E4', 'fill-opacity=".45"')}<circle cx="560" cy="650" r="120" fill="none" stroke="#7A4A36" stroke-width="26"/><circle cx="560" cy="650" r="133" fill="none" stroke="${INK}" stroke-width="8"/><circle cx="560" cy="650" r="107" fill="none" stroke="${INK}" stroke-width="6"/></g>`;
  return g;
})() });
// 78 Sound Memory
P.push({ id: '78_SIMON', name: 'Sound Memory', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  const cx = 520, cy = 610, r0 = 128, r1 = 330, gp = 22;
  const pad = (a0, a1, f) => { const p = (r, t) => `${cx + r * Math.cos(t)} ${cy + r * Math.sin(t)}`, rad = d => d * Math.PI / 180;
    const ga = q => rad(gp / 2) * (230 / q);
    const A0 = rad(a0), A1 = rad(a1);
    return `<path d="M${p(r0, A0 + ga(r0))} L${p(r1, A0 + ga(r1))} A${r1} ${r1} 0 0 1 ${p(r1, A1 - ga(r1))} L${p(r0, A1 - ga(r0))} A${r0} ${r0} 0 0 0 ${p(r0, A0 + ga(r0))}Z" fill="${f}" ${S}/>`; };
  let g = C(cx, cy, 360, INK);
  g += pad(180, 270, '#6F9A5B') + pad(270, 360, '#F2C94C') + pad(0, 90, '#4F7FA8') + pad(90, 180, '#D98C86');
  g += C(cx, cy, 100, CREAM);
  const note = (x, y, k) => `<g transform="translate(${x} ${y}) scale(${k})"><path d="M-30 30 L-30 -50 L40 -66 L40 14" fill="none" stroke="${INK}" stroke-width="12" stroke-linejoin="round"/><path d="M-30 -50 L40 -66" stroke="${INK}" stroke-width="22"/><ellipse cx="-44" cy="32" rx="22" ry="17" fill="${INK}" transform="rotate(-20 -44 32)"/><ellipse cx="26" cy="16" rx="22" ry="17" fill="${INK}" transform="rotate(-20 26 16)"/></g>`;
  g += note(cx + 6, cy + 10, 1);
  return g;
})() });
// 80 Minesweeper
P.push({ id: '80_MINESWEEPER', name: 'Minesweeper', bg: '#2F5E5B', title: '#F2C766', art: (() => {
  const m = ['CCCCCC', 'C112CC', 'C1.1FC', 'M1.12C', '21..1C', 'C1..1C'];
  const x0 = 150, y0 = 270, cs = 116, nc = { 1: '#4F7FA8', 2: '#6F9A5B', 3: '#A3344E' };
  let g = `<g transform="rotate(-8 500 620)">${R(x0 - 18, y0 - 18, 6 * cs + 36, 6 * cs + 36, INK, 28)}`;
  m.forEach((row, r) => [...row].forEach((ch, c) => {
    const x = x0 + c * cs, y = y0 + r * cs;
    if (ch === 'C' || ch === 'F') {
      g += `<rect x="${x + 4}" y="${y + 10}" width="${cs - 8}" height="${cs - 8}" rx="16" fill="#4C7A3E"/>${R(x + 4, y + 2, cs - 8, cs - 10, '#8FA67A', 16)}`;
      if (ch === 'F') g += `<path d="M${x + 44} ${y + 90} L${x + 44} ${y + 22}" ${S}/><path d="M${x + 44} ${y + 22} L${x + 92} ${y + 40} L${x + 44} ${y + 60}Z" fill="#A3344E" ${S}/><path d="M${x + 26} ${y + 92} L${x + 64} ${y + 92}" ${S}/>`;
    } else if (ch === 'M') {
      g += R(x + 4, y + 4, cs - 8, cs - 8, '#A3344E', 16);
      const mx = x + cs / 2, my = y + cs / 2;
      g += `<path d="M${mx - 40} ${my} L${mx + 40} ${my} M${mx} ${my - 40} L${mx} ${my + 40} M${mx - 28} ${my - 28} L${mx + 28} ${my + 28} M${mx - 28} ${my + 28} L${mx + 28} ${my - 28}" stroke="${INK}" stroke-width="9" stroke-linecap="round"/><circle cx="${mx}" cy="${my}" r="26" fill="${INK}"/><circle cx="${mx - 9}" cy="${my - 9}" r="7" fill="${CREAM}"/>`;
    } else {
      g += R(x + 4, y + 4, cs - 8, cs - 8, '#E9D6B4', 16);
      if (ch !== '.') g += T(x + cs / 2, y + cs / 2 + 30, 84, nc[ch], ch);
    }
  }));
  return g + '</g>';
})() });
// 81 Chess Puzzles
P.push({ id: '81_CHESSPUZZLE', name: 'Chess Puzzles', bg: '#8FA67A', title: '#23331C', art: (() => {
  const cs = 130, x0 = 80, y0 = 400, sx = c => x0 + c * cs + cs / 2, sy = r => y0 + r * cs + cs / 2;
  let g = '';
  for (let x = 0; x < 5; x++) for (let y = 0; y < 4; y++) g += `<rect x="${x0 + x * cs}" y="${y0 + y * cs}" width="${cs}" height="${cs}" fill="${(x + y) % 2 ? '#7A2238' : '#F1E4CC'}"/>`;
  g += `<rect x="${x0}" y="${y0}" width="${5 * cs}" height="${4 * cs}" fill="none" ${S}/>`;
  g += `<rect x="${x0 + 3 * cs + 10}" y="${y0 + 10}" width="${cs - 20}" height="${cs - 20}" rx="14" fill="none" stroke="#F2C94C" stroke-width="12"/>`;
  const q = (x, b) => `<path d="M${x - 58} ${b - 30} L${x - 70} ${b - 160} L${x - 34} ${b - 110} L${x} ${b - 180} L${x + 34} ${b - 110} L${x + 70} ${b - 160} L${x + 58} ${b - 30}Z" fill="${CREAM}" ${S}/>${C(x - 70, b - 168, 14, CREAM)}${C(x, b - 190, 16, CREAM)}${C(x + 70, b - 168, 14, CREAM)}${R(x - 80, b - 36, 160, 46, CREAM, 18)}`;
  const k = (x, b) => `<path d="M${x} ${b - 250} L${x} ${b - 196} M${x - 24} ${b - 224} L${x + 24} ${b - 224}" ${S}/><path d="M${x - 54} ${b - 30} L${x - 70} ${b - 150} Q${x} ${b - 220} ${x + 70} ${b - 150} L${x + 54} ${b - 30}Z" fill="${INK}" ${S}/>${R(x - 84, b - 36, 168, 46, INK, 18)}`;
  const a0 = [sx(1) + 50, sy(2) - 90], a1 = [sx(3) - 40, sy(0) + 40];
  const arrow = `<path d="M${a0} L${a1}" stroke="${INK}" stroke-width="44" stroke-linecap="round"/><path d="M${a0} L${a1}" stroke="#F2C94C" stroke-width="26" stroke-linecap="round"/><path d="M${sx(3) + 10} ${sy(0) - 10} L${sx(3) - 90} ${sy(0) + 20} L${sx(3) - 20} ${sy(0) + 90}Z" fill="#F2C94C" ${S}/>`;
  return g + k(sx(4), y0 + cs - 14) + q(sx(1), y0 + 3 * cs - 14) + arrow;
})() });
// 82 Soccer Pool
P.push({ id: '82_SOCCERSTARS', name: 'Soccer Pool', bg: '#2C3E55', title: '#F2C766', art: (() => {
  let g = `<g transform="rotate(-8 460 640)">`;
  for (let i = 0; i < 7; i++) g += `<rect x="${80 + i * 100}" y="250" width="100" height="780" fill="${i % 2 ? '#6F9A5B' : '#7FAA68'}"/>`;
  g += `<rect x="80" y="250" width="700" height="780" fill="none" ${S}/>`;
  const W = `stroke="${CREAM}" stroke-width="8" fill="none"`;
  g += `<rect x="110" y="280" width="640" height="720" ${W}/><path d="M110 640 L280 640" ${W}/><circle cx="110" cy="640" r="110" ${W}/>`;
  g += `<rect x="600" y="480" width="150" height="320" ${W}/><rect x="690" y="570" width="60" height="140" ${W}/>`;
  // goal net
  g += `<rect x="750" y="560" width="70" height="160" fill="${CREAM}" ${S}/>`;
  for (let i = 1; i < 4; i++) g += `<path d="M750 ${560 + i * 40} L820 ${560 + i * 40}" stroke="${INK}" stroke-width="3"/><path d="M${750 + i * 18} 560 L${750 + i * 18} 720" stroke="${INK}" stroke-width="3"/>`;
  g += '</g>';
  const disc = (x, y, f, r = 52) => `<circle cx="${x}" cy="${y + 10}" r="${r}" fill="${INK}"/>${C(x, y, r, f)}<circle cx="${x}" cy="${y}" r="${r * .5}" fill="none" stroke="${CREAM}" stroke-width="8"/>`;
  g += `<path d="M300 760 L520 640" stroke="${CREAM}" stroke-width="10" stroke-dasharray="4 22" stroke-linecap="round"/>`;
  g += disc(230, 460, '#E0A43E') + disc(560, 400, '#E0A43E') + disc(640, 830, '#E0A43E');
  g += disc(260, 800, '#A3344E', 60) + disc(420, 560, '#A3344E') + disc(170, 640, '#A3344E');
  // ball
  g += C(560, 620, 34, CREAM) + `<path d="M560 606 L573 616 L568 632 L552 632 L547 616Z" fill="${INK}"/>`;
  return g;
})() });
// 83 Number Connect
P.push({ id: '83_2248', name: 'Number Connect', bg: '#D98C86', title: '#4A1726', art: (() => {
  const cx = c => 190 + c * 170, cy = r => 360 + r * 170;
  const vals = [[8, 4, 32, 2], [4, 16, 8, 64], [2, 2, 4, 8], [16, 8, 2, 4]];
  const col = { 2: [CREAM, INK], 4: ['#F2C94C', INK], 8: ['#6F9A5B', CREAM], 16: ['#4F7FA8', CREAM], 32: ['#A3344E', CREAM], 64: ['#7A4A36', CREAM] };
  const path = [[0, 2], [1, 2], [2, 2], [2, 1], [1, 1]];
  let g = '<g transform="rotate(-7 470 620)">';
  const pts = path.map(([c, r]) => `${cx(c)} ${cy(r)}`).join(' L');
  g += `<path d="M${pts}" fill="none" stroke="${INK}" stroke-width="46" stroke-linecap="round" stroke-linejoin="round"/><path d="M${pts}" fill="none" stroke="${CREAM}" stroke-width="26" stroke-linecap="round" stroke-linejoin="round"/>`;
  vals.forEach((row, r) => row.forEach((v, c) => {
    const on = path.some(([a, b]) => a == c && b == r), rad = on ? 72 : 64, [f, t] = col[v], s = String(v).length > 1 ? 66 : 80;
    g += (on ? `<circle cx="${cx(c)}" cy="${cy(r)}" r="${rad + 12}" fill="${CREAM}" ${S}/>` : '') + C(cx(c), cy(r), rad, f) + T(cx(c), cy(r) + s * .36, s, t, v);
  }));
  return g + '</g>';
})() });
// 84 Sea Battle
P.push({ id: '84_BATTLESHIP', name: 'Sea Battle', bg: '#F1E4CC', title: '#7A2238', art: (() => {
  const x0 = 150, y0 = 260, cs = 118;
  let g = `<g transform="rotate(-7 500 620)">${R(x0 - 16, y0 - 16, 6 * cs + 32, 6 * cs + 32, '#4F7FA8', 28)}`;
  for (let i = 1; i < 6; i++) g += `<path d="M${x0 + i * cs} ${y0} L${x0 + i * cs} ${y0 + 6 * cs} M${x0} ${y0 + i * cs} L${x0 + 6 * cs} ${y0 + i * cs}" stroke="#7FA6C6" stroke-width="5"/>`;
  const ship = (c, r, n, vert) => { const w = vert ? cs - 28 : n * cs - 28, h = vert ? n * cs - 28 : cs - 28, x = x0 + c * cs + 14, y = y0 + r * cs + 14;
    return R(x, y, w, h, '#B9B2A6', 44) + (vert ? '' : `<circle cx="${x + w * .3}" cy="${y + h / 2}" r="12" fill="${INK}"/><circle cx="${x + w * .55}" cy="${y + h / 2}" r="12" fill="${INK}"/>`); };
  g += ship(1, 1, 3, false) + ship(4, 2, 3, true) + ship(0, 3, 2, true) + ship(2, 5, 2, false);
  const hit = (c, r) => { const x = x0 + c * cs + cs / 2, y = y0 + r * cs + cs / 2;
    return C(x, y, 40, '#A3344E') + `<path d="M${x - 18} ${y - 18} L${x + 18} ${y + 18} M${x + 18} ${y - 18} L${x - 18} ${y + 18}" stroke="${CREAM}" stroke-width="10" stroke-linecap="round"/>`; };
  const miss = (c, r) => `<circle cx="${x0 + c * cs + cs / 2}" cy="${y0 + r * cs + cs / 2}" r="16" fill="${CREAM}" stroke="${INK}" stroke-width="5"/>`;
  g += hit(1, 1) + hit(2, 1) + hit(4, 3) + miss(0, 0) + miss(3, 0) + miss(2, 3) + miss(5, 1) + miss(1, 4) + miss(3, 4) + miss(5, 5);
  return g + '</g>';
})() });
// 87 Backgammon
P.push({ id: '87_BACKGAMMON', name: 'Backgammon', bg: '#C8643F', title: '#3A1A14', art: (() => {
  const bx = 90, by = 270, bw = 900, bh = 640, tw = 64, th = 230;
  let g = `<g transform="rotate(-6 500 600)">${R(bx, by, bw, bh, '#7A4A36', 30)}${R(bx + 26, by + 26, bw - 52, bh - 52, '#E9D6B4', 10)}`;
  const px = i => bx + 26 + (i < 6 ? i * tw : 6 * tw + 52 + (i - 6) * tw);
  g += `<rect x="${bx + 26 + 6 * tw}" y="${by + 26}" width="52" height="${bh - 52}" fill="#7A4A36" ${S}/>`;
  for (let i = 0; i < 11; i++) {
    const x = px(i), f = i % 2 ? '#A3344E' : '#F2C94C', f2 = i % 2 ? '#F2C94C' : '#A3344E';
    g += `<path d="M${x} ${by + 26} L${x + tw / 2} ${by + 26 + th} L${x + tw} ${by + 26}Z" fill="${f}" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/>`;
    g += `<path d="M${x} ${by + bh - 26} L${x + tw / 2} ${by + bh - 26 - th} L${x + tw} ${by + bh - 26}Z" fill="${f2}" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/>`;
  }
  const stack = (i, n, f, top) => { let s = ''; for (let k = 0; k < n; k++) { const y = top ? by + 26 + 30 + k * 56 : by + bh - 26 - 30 - k * 56; s += `<circle cx="${px(i) + tw / 2}" cy="${y}" r="28" fill="${f}" stroke="${INK}" stroke-width="6"/>`; } return s; };
  g += stack(0, 5, CREAM, false) + stack(4, 3, INK, false) + stack(7, 2, CREAM, false) + stack(0, 2, INK, true) + stack(5, 4, CREAM, true) + stack(2, 2, INK, true) + stack(8, 3, INK, true);
  g += '</g>';
  return g + die(330, 520, 130, 5, -14) + die(490, 560, 130, 3, 12);
})() });
// 92 Color Connect
P.push({ id: '92_FLOW', name: 'Color Connect', bg: '#7A4A36', title: '#F6D9A8', art: (() => {
  const x0 = 140, y0 = 270, cs = 136, P2 = (c, r) => `${x0 + c * cs + cs / 2} ${y0 + r * cs + cs / 2}`;
  const paths = [['#A3344E', [[0, 0], [1, 0], [2, 0], [2, 1], [2, 2], [1, 2]]], ['#F2C94C', [[3, 0], [4, 0], [4, 1], [4, 2], [4, 3], [4, 4]]],
    ['#6F9A5B', [[1, 1], [0, 1], [0, 2], [0, 3], [0, 4], [1, 4]]], ['#4F7FA8', [[3, 1], [3, 2], [3, 3]]], ['#D98C86', [[1, 3], [2, 3], [2, 4], [3, 4]]]];
  let g = `<g transform="rotate(-7 480 620)">${R(x0 - 16, y0 - 16, 5 * cs + 32, 5 * cs + 32, INK, 28)}`;
  for (let i = 1; i < 5; i++) g += `<path d="M${x0 + i * cs} ${y0} L${x0 + i * cs} ${y0 + 5 * cs} M${x0} ${y0 + i * cs} L${x0 + 5 * cs} ${y0 + i * cs}" stroke="#4A3540" stroke-width="4"/>`;
  paths.forEach(([f, p], j) => {
    const shown = j == 4 ? p.slice(0, 3) : p; // last one still being drawn
    g += `<path d="M${shown.map(([c, r]) => P2(c, r)).join(' L')}" fill="none" stroke="${f}" stroke-width="46" stroke-linecap="round" stroke-linejoin="round"/>`;
    [p[0], p[p.length - 1]].forEach(([c, r]) => { const [x, y] = P2(c, r).split(' '); g += `<circle cx="${x}" cy="${y}" r="44" fill="${f}" stroke="${CREAM}" stroke-width="6"/>`; });
  });
  return g + '</g>';
})() });
// 93 Freecell
P.push({ id: '93_FREECELL', name: 'Freecell', bg: '#5E6B34', title: '#F4E6C4', art: (() => {
  const W = 140, H = 196, xs = [100, 266, 432, 598, 764];
  const diamond = (x, y, k, f) => `<path transform="translate(${x} ${y}) scale(${k})" d="M0 -40 L32 10 L0 60 L-32 10Z" fill="${f}"/>`;
  const club = (x, y, k, f) => `<g transform="translate(${x} ${y}) scale(${k})" fill="${f}"><circle cx="0" cy="-18" r="20"/><circle cx="-22" cy="14" r="20"/><circle cx="22" cy="14" r="20"/><path d="M-6 10 L-14 52 L14 52 L6 10Z"/></g>`;
  const suit = { h: [heart, '#A3344E', 0], d: [diamond, '#A3344E', -6], s: [spade, INK, 4], c: [club, INK, 4] };
  const card = (x, y, rank, s, face) => { const [fn, f, dy] = suit[s];
    return R(x, y, W, H, CREAM, 18) + T(x + 36, y + 54, 46, f, rank) + fn(x + 104, y + 26 + dy * .4, .42, f) + (face ? fn(x + W / 2, y + 96 + dy, 1.2, f) : ''); };
  let g = '<g transform="rotate(-4 450 600)">';
  // free cells: three empty, one holding a card
  xs.slice(0, 4).forEach((x, i) => g += i == 2 ? card(x, 250, 'K', 's', true) : `<rect x="${x}" y="250" width="${W}" height="${H}" rx="18" fill="#4E5A2A" stroke="#F4E6C4" stroke-width="6" stroke-dasharray="18 14"/>`);
  const cols = [[['9', 'c'], ['7', 'h'], ['4', 's'], ['8', 'd']], [['Q', 'd'], ['J', 's'], ['10', 'h']], [['3', 'h'], ['6', 'c'], ['5', 'd'], ['2', 's']], [['A', 's'], ['10', 'c'], ['9', 'h']], [['5', 'h'], ['8', 's'], ['7', 'd']]];
  cols.forEach((cl, i) => cl.forEach(([r, s], k) => g += card(xs[i], 500 + k * 72, r, s, k == cl.length - 1)));
  return g + '</g>';
})() });
