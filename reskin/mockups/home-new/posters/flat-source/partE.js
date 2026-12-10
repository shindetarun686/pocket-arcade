// part E: rework of Chess, Ludo, Sand Fall and Pointers so each looks like its game screen.
// Loaded after partD; replaces the earlier versions with the same ids.
['66_CHESS2', '70_LUDO', '121_SANDFALL', '141_ARROWS'].forEach(id => { const i = P.findIndex(p => p.id === id); if (i >= 0) P.splice(i, 1); });
const S6 = `stroke="${INK}" stroke-width="6" stroke-linejoin="round" stroke-linecap="round"`;

// Chess: close-up of the wooden board in play, white and dark pieces, a selected pawn and move dots.
P.push({ id: '66_CHESS2', name: 'Chess', bg: '#2F5E5B', title: '#F3E3C3', art: (() => {
  const cs = 124, x0 = 150, y0 = 262;
  const base = (cx, cy, f) => `<rect x="${cx - 36}" y="${cy + 26}" width="72" height="20" rx="8" fill="${f}" ${S6}/>`;
  const pawn = (cx, cy, f) => `<path d="M${cx - 22} ${cy + 30} Q${cx - 16} ${cy - 2} ${cx} ${cy - 6} Q${cx + 16} ${cy - 2} ${cx + 22} ${cy + 30}Z" fill="${f}" ${S6}/><circle cx="${cx}" cy="${cy - 22}" r="17" fill="${f}" ${S6}/>` + base(cx, cy, f);
  const rook = (cx, cy, f) => `<path d="M${cx - 28} ${cy - 40} L${cx - 28} ${cy - 22} L${cx - 22} ${cy - 14} L${cx - 22} ${cy + 30} L${cx + 22} ${cy + 30} L${cx + 22} ${cy - 14} L${cx + 28} ${cy - 22} L${cx + 28} ${cy - 40} L${cx + 14} ${cy - 40} L${cx + 14} ${cy - 30} L${cx + 6} ${cy - 30} L${cx + 6} ${cy - 40} L${cx - 6} ${cy - 40} L${cx - 6} ${cy - 30} L${cx - 14} ${cy - 30} L${cx - 14} ${cy - 40}Z" fill="${f}" ${S6}/>` + base(cx, cy, f);
  const bishop = (cx, cy, f, o) => `<path d="M${cx - 20} ${cy + 30} Q${cx - 30} ${cy - 10} ${cx} ${cy - 40} Q${cx + 30} ${cy - 10} ${cx + 20} ${cy + 30}Z" fill="${f}" ${S6}/><path d="M${cx + 2} ${cy - 22} L${cx + 12} ${cy - 8}" stroke="${o}" stroke-width="6" stroke-linecap="round"/><circle cx="${cx}" cy="${cy - 46}" r="8" fill="${f}" ${S6}/>` + base(cx, cy, f);
  const knight = (cx, cy, f, o) => `<path d="M${cx - 22} ${cy + 30} L${cx - 18} ${cy + 2} Q${cx - 10} ${cy - 10} ${cx - 8} ${cy - 14} L${cx - 30} ${cy - 4} Q${cx - 40} ${cy - 16} ${cx - 28} ${cy - 28} Q${cx - 10} ${cy - 46} ${cx + 6} ${cy - 48} Q${cx + 34} ${cy - 40} ${cx + 30} ${cy + 30}Z" fill="${f}" ${S6}/><circle cx="${cx - 8}" cy="${cy - 30}" r="5" fill="${o}"/>` + base(cx, cy, f);
  const queen = (cx, cy, f) => `<path d="M${cx - 26} ${cy + 30} L${cx - 34} ${cy - 30} L${cx - 16} ${cy - 10} L${cx} ${cy - 40} L${cx + 16} ${cy - 10} L${cx + 34} ${cy - 30} L${cx + 26} ${cy + 30}Z" fill="${f}" ${S6}/>` + [-34, 0, 34].map(d => `<circle cx="${cx + d}" cy="${cy + (d ? -36 : -46)}" r="7" fill="${f}" ${S6}/>`).join('') + base(cx, cy, f);
  const king = (cx, cy, f) => `<path d="M${cx} ${cy - 66} L${cx} ${cy - 40} M${cx - 12} ${cy - 54} L${cx + 12} ${cy - 54}" ${S6}/><path d="M${cx - 24} ${cy + 30} Q${cx - 40} ${cy - 36} ${cx} ${cy - 38} Q${cx + 40} ${cy - 36} ${cx + 24} ${cy + 30}Z" fill="${f}" ${S6}/>` + base(cx, cy, f);
  const D = '#3A2630', W = CREAM;
  // board rows (top to bottom), 6 columns visible
  const rows = [
    [['r', D], null, ['b', D], ['q', D], ['k', D], null],
    [['p', D], ['p', D], ['p', D], null, ['p', D], ['p', D]],
    [null, null, ['n', D], null, null, ['n', D]],
    [null, ['b', W], null, ['p', D], ['p', W], null],
    [null, null, null, null, null, ['n', W]],
  ];
  let g = `<g transform="rotate(-7 560 620)">${R(x0 - 34, y0 - 34, cs * 6 + 68, cs * 5 + 68, '#7A4A36', 34)}`;
  for (let r = 0; r < 5; r++) for (let c = 0; c < 6; c++) {
    const hi = (r == 2 && c == 5) ? '#E0A43E' : null;
    g += `<rect x="${x0 + c * cs}" y="${y0 + r * cs}" width="${cs}" height="${cs}" fill="${hi || ((r + c) % 2 ? '#C08A5E' : '#F1E4CC')}"/>`;
  }
  g += `<rect x="${x0}" y="${y0}" width="${cs * 6}" height="${cs * 5}" fill="none" ${S}/>`;
  // move dots for the selected white bishop
  [[0, 1], [2, 2], [2, 4]].forEach(([r, c]) => g += `<circle cx="${x0 + c * cs + cs / 2}" cy="${y0 + r * cs + cs / 2}" r="16" fill="${INK}" opacity=".3"/>`);
  g += `<circle cx="${x0 + cs * 1.5}" cy="${y0 + cs * 3.5}" r="56" fill="none" stroke="#A3344E" stroke-width="9"/>`;
  rows.forEach((row, r) => row.forEach((p, c) => {
    if (!p) return; const cx = x0 + c * cs + cs / 2, cy = y0 + r * cs + cs / 2 + 4, o = p[1] === D ? CREAM : INK;
    g += { p: pawn, r: rook, b: bishop, n: knight, q: queen, k: king }[p[0]](cx, cy, p[1], o);
  }));
  return g + '</g>';
})() });

// Ludo: the cross board with four coloured home bases, the track, home columns and centre.
P.push({ id: '70_LUDO', name: 'Ludo', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  const cs = 44, x0 = 150, y0 = 262, red = '#A3344E', yel = '#E0A43E', grn = '#6F9A5B', blu = '#4F7FA8';
  const pawn = (cx, cy, f) => `<path d="M${cx - 20} ${cy + 22} Q${cx - 14} ${cy - 4} ${cx} ${cy - 6} Q${cx + 14} ${cy - 4} ${cx + 20} ${cy + 22}Z" fill="${f}" ${S6}/><circle cx="${cx}" cy="${cy - 18}" r="14" fill="${f}" ${S6}/><rect x="${cx - 28}" y="${cy + 18}" width="56" height="14" rx="7" fill="${f}" ${S6}/>`;
  const X = c => x0 + c * cs, Y = r => y0 + r * cs;
  const pawnL = pawn; const pawnS = (x, y, f) => `<g transform="translate(${x} ${y}) scale(.78) translate(${-x} ${-y})">${pawnL(x, y, f)}</g>`;
  let g = `<g transform="rotate(-8 560 640)">${R(x0 - 22, y0 - 22, cs * 15 + 44, cs * 15 + 44, '#7A4A36', 34)}<rect x="${x0}" y="${y0}" width="${cs * 15}" height="${cs * 15}" fill="${CREAM}"/>`;
  // track cell lines
  for (let i = 0; i <= 15; i++) {
    g += `<line x1="${X(6)}" y1="${Y(i)}" x2="${X(9)}" y2="${Y(i)}" stroke="${INK}" stroke-width="3"/><line x1="${X(i)}" y1="${Y(6)}" x2="${X(i)}" y2="${Y(9)}" stroke="${INK}" stroke-width="3"/>`;
  }
  [6, 7, 8, 9].forEach(i => g += `<line x1="${X(i)}" y1="${Y(0)}" x2="${X(i)}" y2="${Y(15)}" stroke="${INK}" stroke-width="3"/><line x1="${X(0)}" y1="${Y(i)}" x2="${X(15)}" y2="${Y(i)}" stroke="${INK}" stroke-width="3"/>`);
  // coloured home columns and start squares
  const cell = (c, r, f) => `<rect x="${X(c)}" y="${Y(r)}" width="${cs}" height="${cs}" fill="${f}" stroke="${INK}" stroke-width="3"/>`;
  for (let i = 1; i < 6; i++) g += cell(7, i, yel) + cell(i, 7, red) + cell(14 - i, 7, blu) + cell(7, 14 - i, grn);
  g += cell(8, 1, yel) + cell(1, 6, red) + cell(13, 8, blu) + cell(6, 13, grn);
  // four home bases
  [[0, 0, red], [9, 0, yel], [0, 9, grn], [9, 9, blu]].forEach(([c, r, f]) => {
    g += `<rect x="${X(c)}" y="${Y(r)}" width="${cs * 6}" height="${cs * 6}" fill="${f}" ${S}/>` + R(X(c) + cs, Y(r) + cs, cs * 4, cs * 4, CREAM, 24);
    [[1, 1], [3, 1], [1, 3], [3, 3]].forEach(([a, b]) => g += `<circle cx="${X(c) + cs + a * cs}" cy="${Y(r) + cs + b * cs}" r="30" fill="#E9D6B4" stroke="${INK}" stroke-width="4"/>`);
  });
  // centre triangles
  const cx = X(7.5), cy = Y(7.5);
  [[yel, X(6), Y(6), X(9), Y(6)], [blu, X(9), Y(6), X(9), Y(9)], [grn, X(9), Y(9), X(6), Y(9)], [red, X(6), Y(9), X(6), Y(6)]].forEach(([f, ax, ay, bx, by]) => g += `<path d="M${ax} ${ay} L${bx} ${by} L${cx} ${cy}Z" fill="${f}" ${S6}/>`);
  g += `<rect x="${x0}" y="${y0}" width="${cs * 15}" height="${cs * 15}" fill="none" ${S}/>`;
  // pawns: some at home, some on the track
  const slot = (c, r, a, b) => [X(c) + cs + a * cs, Y(r) + cs + b * cs - 4];
  [[1, 1], [3, 1], [1, 3], [3, 3]].forEach(([a, b]) => g += pawnS(...slot(0, 0, a, b), red));
  [[1, 1], [3, 1], [1, 3]].forEach(([a, b]) => g += pawnS(...slot(9, 0, a, b), yel));
  [[1, 1], [3, 1]].forEach(([a, b]) => g += pawnS(...slot(0, 9, a, b), grn));
  g += pawnS(X(7.5), Y(3.5) - 4, yel) + pawnS(X(3.5), Y(6.5) - 4, red) + pawnS(X(11.5), Y(7.5) - 4, blu) + pawnS(X(7.5), Y(10.5) - 4, grn);
  g += `<circle cx="${X(7.5)}" cy="${Y(10.5)}" r="30" fill="none" stroke="${CREAM}" stroke-width="7" stroke-dasharray="12 9"/>`;
  g += '</g>';
  return g + die(640, 640, 150, 6, 12);
})() });

// Sand Fall: a falling sand block over a hill of coloured sand layers, made of little grains.
P.push({ id: '121_SANDFALL', name: 'Sand Fall', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const id = 'p121b_clip', px = 20, bx = 130, by = 240, bw = 760, bh = 760;
  const shades = { r: ['#A3344E', '#B8475F', '#8E2A42'], y: ['#E0A43E', '#ECB959', '#C98F2E'], b: ['#4F7FA8', '#6290B8', '#426E95'], g: ['#6F9A5B', '#82AD6C', '#5E874C'] };
  let seed = 7; const rnd = () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
  const surf = x => 650 - 120 * Math.exp(-(((x - 520) / 170) ** 2)) - 50 * Math.exp(-(((x - 860) / 70) ** 2));
  const bands = ['r', 'y', 'b', 'g', 'y', 'r'];
  let g = `<g transform="rotate(-5 520 640)"><clipPath id="${id}"><rect x="${bx}" y="${by}" width="${bw}" height="${bh}" rx="28"/></clipPath>`;
  g += `<rect x="${bx}" y="${by}" width="${bw}" height="${bh}" rx="28" fill="${CREAM}"/><g clip-path="url(#${id})">`;
  for (let x = bx; x < bx + bw; x += 80) g += `<rect x="${x}" y="${by}" width="40" height="${bh}" fill="#F1E4CC"/>`;
  for (let x = bx; x < bx + bw; x += px) {
    const top = Math.round(surf(x + px / 2) / px) * px;
    for (let y = top; y < by + bh; y += px) {
      const t = y - (600 + 22 * Math.sin((x + 40) / 110)), band = bands[Math.min(5, t < 0 ? 0 : 1 + Math.floor(t / 48))];
      const sh = shades[band][Math.floor(rnd() * 3)];
      g += `<rect x="${x}" y="${y}" width="${px}" height="${px}" fill="${sh}"/>`;
    }
  }
  // trickle of grains under the block
  [[492, 486], [530, 498], [474, 506], [512, 512]].forEach(([x, y]) => g += `<rect x="${x}" y="${y}" width="14" height="14" fill="#4F7FA8"/>`);
  g += `</g><rect x="${bx}" y="${by}" width="${bw}" height="${bh}" rx="28" fill="none" ${S}/>`;
  // falling T block, also made of grains
  const tb = [];
  for (let x = 400; x < 640; x += px) for (let y = 330; y < 390; y += px) tb.push([x, y]);
  for (let x = 480; x < 560; x += px) for (let y = 390; y < 470; y += px) tb.push([x, y]);
  tb.forEach(([x, y]) => g += `<rect x="${x}" y="${y}" width="${px}" height="${px}" fill="${shades.b[Math.floor(rnd() * 3)]}"/>`);
  g += `<path d="M400 330 L640 330 L640 390 L560 390 L560 470 L480 470 L480 390 L400 390Z" fill="none" ${S6}/>`;
  g += `<path d="M520 268 L520 318" stroke="#4F7FA8" stroke-width="6" stroke-dasharray="10 10" stroke-linecap="round"/>`;
  return g + '</g>';
})() });

// Pointers: bent coloured arrows on a dotted board, as in the game.
P.push({ id: '141_ARROWS', name: 'Pointers', bg: '#8FA67A', title: '#23331C', art: (() => {
  const st = 84, gx = 176, gy = 300, X = c => gx + c * st, Y = r => gy + r * st;
  const arrow = (pts, col) => {
    const p = pts.map(([c, r]) => [X(c), Y(r)]); const [ax, ay] = p[p.length - 1], [bx, by] = p[p.length - 2];
    const dx = Math.sign(ax - bx), dy = Math.sign(ay - by), tipX = ax + dx * 34, tipY = ay + dy * 34;
    const line = p.map(([x, y], i) => `${i ? 'L' : 'M'}${x} ${y}`).join(' ');
    const head = `M${tipX} ${tipY} L${ax - dx * 4 + dy * 30} ${ay - dy * 4 + dx * 30} L${ax - dx * 4 - dy * 30} ${ay - dy * 4 - dx * 30}Z`;
    return `<path d="${line}" fill="none" stroke="${INK}" stroke-width="32" stroke-linecap="round" stroke-linejoin="round"/><path d="${head}" fill="${col}" ${S6}/><path d="${line}" fill="none" stroke="${col}" stroke-width="18" stroke-linecap="round" stroke-linejoin="round"/>`;
  };
  let g = `<g transform="rotate(-7 520 640)">${R(X(-0.6), Y(-0.6), st * 9, st * 9.4, CREAM, 34)}`;
  for (let c = 0; c < 9; c++) for (let r = 0; r < 9; r++) g += `<circle cx="${X(c - 0.1)}" cy="${Y(r - 0.1)}" r="5" fill="#D98C86"/>`;
  g += arrow([[0, 0], [0, 3], [2, 3], [2, 1.3]], '#A3344E');
  g += arrow([[1.4, 0], [4, 0], [4, 1.7]], '#4F7FA8');
  g += arrow([[5, 0.8], [5, 2], [7.5, 2], [7.5, 0.4]], '#6F9A5B');
  g += arrow([[3, 1.2], [3, 4.6]], '#7A2238');
  g += arrow([[0, 4.5], [0, 6.5], [2.6, 6.5]], INK);
  g += arrow([[4.2, 3.2], [6.2, 3.2], [6.2, 5.4]], '#C8643F');
  g += arrow([[1.4, 8.4], [1.4, 5.2], [4, 5.2], [4, 7.6]], '#E0A43E');
  g += arrow([[7.6, 3.4], [7.6, 7.2], [5.6, 7.2]], '#D98C86');
  return g + '</g>';
})() });
