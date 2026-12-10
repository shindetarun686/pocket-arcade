// Flat, hand-made posters: solid colour, title + bar top-left, one big cropped illustration.
const INK = '#2A1A22', CREAM = '#FBF3E4', S = `stroke="${INK}" stroke-width="8" stroke-linejoin="round" stroke-linecap="round"`;
const R = (x, y, w, h, f, r = 18, extra = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${f}" ${S} ${extra}/>`;
const C = (x, y, r, f, extra = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${S} ${extra}/>`;
const T = (x, y, s, f, t, extra = '') => `<text x="${x}" y="${y}" font-size="${s}" fill="${f}" font-family="Menu" text-anchor="middle" ${extra}>${t}</text>`;
const heart = (x, y, k, f) => `<path transform="translate(${x} ${y}) scale(${k})" d="M0 12 C-14 -6 -40 -2 -40 20 C-40 40 -14 54 0 70 C14 54 40 40 40 20 C40 -2 14 -6 0 12Z" fill="${f}"/>`;
const spade = (x, y, k, f) => `<path transform="translate(${x} ${y}) scale(${k})" d="M0 -40 C-16 -18 -42 -6 -42 16 C-42 34 -20 40 -6 28 L-14 52 L14 52 L6 28 C20 40 42 34 42 16 C42 -6 16 -18 0 -40Z" fill="${f}"/>`;
const pips = (cx, cy, s, n, f) => {
  const p = { 1: [[0, 0]], 2: [[-1, -1], [1, 1]], 3: [[-1, -1], [0, 0], [1, 1]], 4: [[-1, -1], [1, -1], [-1, 1], [1, 1]],
    5: [[-1, -1], [1, -1], [0, 0], [-1, 1], [1, 1]], 6: [[-1, -1], [1, -1], [-1, 0], [1, 0], [-1, 1], [1, 1]] }[n];
  return p.map(([a, b]) => `<circle cx="${cx + a * s}" cy="${cy + b * s}" r="${s * .42}" fill="${f}"/>`).join('');
};
const die = (x, y, w, n, rot, f = CREAM, dot = INK) => `<g transform="rotate(${rot} ${x + w / 2} ${y + w / 2})">${R(x, y, w, w, f, w * .2)}${pips(x + w / 2, y + w / 2, w * .26, n, dot)}</g>`;

const P = [];
// 1 Sudoku
P.push({ id: '59_SUDOKU', name: 'Sudoku', bg: '#E9D6B4', title: '#7A2238', art: (() => {
  let g = `<g transform="rotate(-12 560 560)">${R(170, 230, 720, 720, CREAM, 26)}`;
  const d = [['', 2, '', 5], [9, 7, 6, ''], ['', 3, 1, 9], [3, 8, '', 2]];
  for (let i = 1; i < 4; i++) g += `<line x1="${170 + i * 180}" y1="230" x2="${170 + i * 180}" y2="950" stroke="${INK}" stroke-width="${i == 2 ? 10 : 4}"/><line x1="170" y1="${230 + i * 180}" x2="890" y2="${230 + i * 180}" stroke="${INK}" stroke-width="${i == 2 ? 10 : 4}"/>`;
  d.forEach((row, r) => row.forEach((v, c) => { if (v !== '') g += T(260 + c * 180, 360 + r * 180, 120, r == 2 && c == 1 ? '#A3344E' : INK, v); }));
  return g + '</g>';
})() });
// 2 Hearts
P.push({ id: '98_HEARTS', name: 'Hearts', bg: '#D98C86', title: '#4A1726', art: (() => {
  const card = (x, y, rot, rank) => `<g transform="rotate(${rot} ${x + 160} ${y + 220})">${R(x, y, 320, 440, CREAM, 30)}${T(x + 70, y + 110, 100, '#A3344E', rank)}${heart(x + 70, y + 130, .8, '#A3344E')}${heart(x + 175, y + 220, 2.2, '#A3344E')}</g>`;
  return card(150, 330, -16, '10') + card(290, 270, -2, 'Q') + card(430, 300, 13, 'A');
})() });
// 3 Reversi
P.push({ id: '117_REVERSI', name: 'Reversi', bg: '#2F5E5B', title: '#F3E3C3', art: (() => {
  let g = `<g transform="rotate(-10 560 600)">${R(140, 260, 760, 760, '#7A9E5E', 26)}`;
  for (let i = 1; i < 6; i++) g += `<line x1="${140 + i * 126}" y1="260" x2="${140 + i * 126}" y2="1020" stroke="${INK}" stroke-width="4" opacity=".6"/><line x1="140" y1="${260 + i * 126}" x2="900" y2="${260 + i * 126}" stroke="${INK}" stroke-width="4" opacity=".6"/>`;
  const b = [[2, 2], [3, 3], [1, 3], [4, 1], [4, 4]], w = [[2, 3], [3, 2], [2, 4], [3, 4], [1, 4]];
  b.forEach(([c, r]) => g += C(203 + c * 126, 323 + r * 126, 46, '#2A1A22'));
  w.forEach(([c, r]) => g += C(203 + c * 126, 323 + r * 126, 46, CREAM));
  return g + '</g>';
})() });
// 4 Tap Match
P.push({ id: '64_TAPMATCH', name: 'Tap Match', bg: '#E0A43E', title: '#4A2A10', art: (() => {
  const cherry = (x, y) => `<path d="M${x - 20} ${y - 10} Q${x} ${y - 70} ${x + 30} ${y - 70} Q${x + 10} ${y - 40} ${x + 22} ${y - 6}" fill="none" ${S}/>${C(x - 24, y + 14, 30, '#A3344E')}${C(x + 26, y + 20, 30, '#A3344E')}`;
  const lemon = (x, y) => `<ellipse cx="${x}" cy="${y}" rx="58" ry="42" fill="#F2C94C" ${S}/><path d="M${x - 20} ${y - 8} q20 -14 40 0" fill="none" stroke="${INK}" stroke-width="5" stroke-linecap="round"/>`;
  const leaf = (x, y) => `<path d="M${x - 50} ${y + 30} Q${x - 40} ${y - 50} ${x + 50} ${y - 40} Q${x + 40} ${y + 40} ${x - 50} ${y + 30}Z" fill="#6F9A5B" ${S}/><path d="M${x - 40} ${y + 22} L${x + 36} ${y - 30}" stroke="${INK}" stroke-width="5"/>`;
  const tile = (x, y, rot, f, shade = CREAM) => `<g transform="rotate(${rot} ${x + 100} ${y + 100}) translate(${x + 100} ${y + 100}) scale(1.25) translate(${-x - 100} ${-y - 100})">${R(x, y + 14, 200, 200, '#C98B2E', 30)}${R(x, y, 200, 200, shade, 30)}${f(x + 100, y + 100)}</g>`;
  return tile(130, 300, -10, cherry) + tile(400, 290, 8, lemon) + tile(230, 560, 4, leaf) + tile(510, 560, -6, cherry) + tile(660, 330, 12, leaf);
})() });
// 5 Darts
P.push({ id: '105_DARTS', name: 'Darts', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const cx = 540, cy = 660; let g = `<circle cx="${cx}" cy="${cy}" r="400" fill="${INK}"/>`;
  const wedge = (r0, r1, i, f) => { const a = (i - .5) * Math.PI / 10, b = (i + .5) * Math.PI / 10, p = (r, t) => `${cx + r * Math.cos(t)} ${cy + r * Math.sin(t)}`;
    return `<path d="M${p(r0, a)} L${p(r1, a)} A${r1} ${r1} 0 0 1 ${p(r1, b)} L${p(r0, b)} A${r0} ${r0} 0 0 0 ${p(r0, a)}Z" fill="${f}"/>`; };
  for (let i = 0; i < 20; i++) { const even = i % 2 == 0;
    g += wedge(40, 330, i, even ? CREAM : INK) + wedge(300, 330, i, even ? '#A3344E' : '#6F9A5B') + wedge(180, 205, i, even ? '#A3344E' : '#6F9A5B'); }
  g += `<circle cx="${cx}" cy="${cy}" r="330" fill="none" stroke="${INK}" stroke-width="8"/>` + C(cx, cy, 44, '#6F9A5B') + C(cx, cy, 20, '#A3344E');
  g += `<g transform="rotate(-35 ${cx + 60} ${cy - 120})"><rect x="${cx + 60}" y="${cy - 134}" width="230" height="28" rx="14" fill="#F2C766" ${S}/><path d="M${cx + 60} ${cy - 120} L${cx + 10} ${cy - 120}" ${S}/><path d="M${cx + 290} ${cy - 120} L${cx + 370} ${cy - 175} L${cx + 350} ${cy - 120} L${cx + 370} ${cy - 65}Z" fill="#A3344E" ${S}/></g>`;
  return g;
})() });
// 6 Yatzy
P.push({ id: '71_YAZY', name: 'Yatzy', bg: '#7A4A36', title: '#F6D9A8', art: (() => {
  let g = `<g transform="rotate(-14 560 600)">${R(220, 280, 640, 760, CREAM, 24)}`;
  for (let i = 0; i < 5; i++) g += `<line x1="220" y1="${400 + i * 120}" x2="860" y2="${400 + i * 120}" stroke="${INK}" stroke-width="4" opacity=".35"/>`;
  g += T(640, 480, 90, '#A3344E', '6') + T(640, 600, 90, '#A3344E', '12') + T(760, 720, 90, INK, '9') + '</g>';
  g += die(100, 420, 180, 1, -8) + die(120, 640, 180, 2, 6) + die(260, 820, 180, 5, -4);
  g += `<g transform="rotate(32 640 380)"><rect x="600" y="140" width="80" height="380" rx="14" fill="#F2C766" ${S}/><path d="M600 520 L640 600 L680 520Z" fill="#E9C49A" ${S}/><rect x="600" y="140" width="80" height="50" rx="14" fill="#D98C86" ${S}/></g>`;
  return g;
})() });
// 7 Water Sort
P.push({ id: '99_WATERSORT', name: 'Water Sort', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  const tube = (x, layers) => { let g = '', y = 860; layers.forEach(c => { g += `<rect x="${x + 8}" y="${y - 110}" width="124" height="110" fill="${c}"/>`; y -= 110; });
    return `<g><clipPath id="t${x}"><rect x="${x}" y="300" width="140" height="640" rx="70"/></clipPath><g clip-path="url(#t${x})">${g}</g><path d="M${x} 300 L${x} 870 A70 70 0 0 0 ${x + 140} 870 L${x + 140} 300" fill="none" ${S}/><rect x="${x - 20}" y="282" width="180" height="30" rx="15" fill="${CREAM}" ${S}/></g>`; };
  return tube(150, ['#E0A43E', '#6F9A5B', '#D98C86', '#E0A43E']) + tube(380, ['#6F9A5B', '#4F7FA8', '#4F7FA8']) + tube(610, ['#D98C86', '#E0A43E', '#6F9A5B', '#D98C86']);
})() });
// 8 Dominoes
P.push({ id: '107_DOMINO', name: 'Dominoes', bg: '#5E6B34', title: '#F4E6C4', art: (() => {
  const dom = (x, y, rot, a, b) => `<g transform="rotate(${rot} ${x + 110} ${y + 220})">${R(x, y, 220, 440, CREAM, 30)}<line x1="${x + 30}" y1="${y + 220}" x2="${x + 190}" y2="${y + 220}" stroke="${INK}" stroke-width="8"/>${pips(x + 110, y + 110, 50, a, INK)}${pips(x + 110, y + 330, 50, b, INK)}</g>`;
  return dom(120, 400, -18, 2, 4) + dom(330, 330, -2, 3, 5) + dom(540, 360, 16, 6, 1);
})() });
// 9 Hangman
P.push({ id: '76_HANGMAN', name: 'Hangman', bg: '#C8643F', title: '#3A1A14', art: (() => {
  let g = `<path d="M170 980 L170 290 L520 290 L520 380" fill="none" stroke="${INK}" stroke-width="34" stroke-linecap="round" stroke-linejoin="round"/>`;
  g += `<path d="M170 980 L170 290 L520 290 L520 380" fill="none" stroke="#8A5A3C" stroke-width="18" stroke-linecap="round" stroke-linejoin="round"/>`;
  g += C(520, 450, 64, CREAM) + `<path d="M520 514 L520 700 M520 560 L440 640 M520 560 L600 640 M520 700 L450 820 M520 700 L590 820" fill="none" stroke="${INK}" stroke-width="14" stroke-linecap="round"/>`;
  g += `<circle cx="498" cy="440" r="7" fill="${INK}"/><circle cx="542" cy="440" r="7" fill="${INK}"/><path d="M496 476 q24 18 48 0" fill="none" stroke="${INK}" stroke-width="6" stroke-linecap="round"/>`;
  const tile = (x, y, rot, l) => `<g transform="rotate(${rot} ${x + 60} ${y + 60})">${R(x, y, 120, 120, CREAM, 20)}${T(x + 60, y + 92, 84, INK, l)}</g>`;
  return g + tile(640, 380, 10, 'A') + tile(660, 640, -8, 'Z') + tile(300, 880, 6, 'W') + tile(470, 900, -6, 'O');
})() });
// 10 Snake
P.push({ id: '79_SNAKE2', name: 'Snake', bg: '#8FA67A', title: '#23331C', art: (() => {
  let g = '';
  for (let x = 0; x < 9; x++) for (let y = 0; y < 7; y++) if ((x + y) % 2) g += `<rect x="${x * 100}" y="${260 + y * 100}" width="100" height="100" fill="#000" opacity=".05"/>`;
  const path = [[150, 910], [250, 910], [350, 910], [450, 910], [450, 810], [450, 710], [550, 710], [650, 710], [650, 610], [650, 510]];
  path.forEach(([x, y], i) => g += `<rect x="${x - 46}" y="${y - 46}" width="92" height="92" rx="30" fill="${i % 2 ? '#2F5E5B' : '#3B7470'}" ${S}/>`);
  g += `<circle cx="630" cy="490" r="12" fill="${CREAM}" stroke="${INK}" stroke-width="5"/><circle cx="672" cy="490" r="12" fill="${CREAM}" stroke="${INK}" stroke-width="5"/>`;
  g += C(650, 330, 46, '#A3344E') + `<path d="M650 284 Q670 250 700 252" fill="none" ${S}/>`;
  return g;
})() });
// 11 Chess
P.push({ id: '66_CHESS2', name: 'Chess', bg: '#F1E4CC', title: '#7A2238', art: (() => {
  let g = `<g transform="rotate(-6 560 800)">`;
  for (let x = -1; x < 7; x++) for (let y = 0; y < 3; y++) g += `<rect x="${100 + x * 140}" y="${700 + y * 140}" width="140" height="140" fill="${(x + y) % 2 ? '#7A2238' : '#E9C49A'}"/>`;
  g += '</g>';
  const knight = `<path d="M360 840 L360 760 Q330 740 340 700 L420 560 Q380 520 330 540 Q300 500 360 440 Q460 400 520 480 Q580 580 560 760 L580 840Z" fill="${CREAM}" ${S}/><circle cx="420" cy="500" r="10" fill="${INK}"/>${R(320, 830, 300, 60, CREAM, 20)}`;
  const king = `<path d="M690 300 L690 250 M665 275 L715 275" ${S}/>${R(640, 310, 100, 70, INK, 30)}<path d="M650 380 L620 800 L760 800 L730 380Z" fill="${INK}" ${S}/>${R(590, 790, 200, 60, INK, 20)}`;
  return g + king + knight;
})() });
// 12 Ludo
P.push({ id: '70_LUDO', name: 'Ludo', bg: '#2F5E5B', title: '#F2C766', art: (() => {
  let g = `<g transform="rotate(-10 560 640)">${R(120, 260, 760, 760, CREAM, 30)}`;
  [['#A3344E', 120, 260], ['#E0A43E', 580, 260], ['#4F7FA8', 120, 720], ['#6F9A5B', 580, 720]].forEach(([c, x, y]) => g += `<rect x="${x}" y="${y}" width="300" height="300" rx="26" fill="${c}" ${S}/>${C(x + 150, y + 150, 90, CREAM)}`);
  g += '</g>';
  const pawn = (x, y, c) => `<path d="M${x - 44} ${y + 80} Q${x - 30} ${y + 10} ${x - 14} ${y} L${x + 14} ${y} Q${x + 30} ${y + 10} ${x + 44} ${y + 80}Z" fill="${c}" ${S}/>${C(x, y - 20, 34, c)}`;
  return g + pawn(270, 380, '#A3344E') + pawn(730, 400, '#E0A43E') + die(400, 470, 190, 5, 14);
})() });

function svg(p) {
  const words = p.name.toUpperCase();
  // Short names: one line at 78. Longer names: two lines at 64, split at the space nearest the middle.
  let lines = [words], size = 78;
  if (words.length > 11 && words.includes(' ')) {
    const sp = [...words].map((c, i) => c === ' ' ? i : -1).filter(i => i > 0);
    const cut = sp.reduce((a, b) => Math.abs(b - words.length / 2) < Math.abs(a - words.length / 2) ? b : a);
    lines = [words.slice(0, cut), words.slice(cut + 1)]; size = 64;
  } else if (words.length > 11) size = 64;
  const text = lines.map((l, i) => `<text x="64" y="${118 + i * (size + 4)}" font-family="Menu" font-size="${size}" letter-spacing="2" fill="${p.title}">${l}</text>`).join('');
  const barY = 118 + (lines.length - 1) * (size + 4) + 26;
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 800" width="800" height="800">
  <rect width="800" height="800" fill="${p.bg}"/>${p.art}${text}
  <rect x="64" y="${barY}" width="170" height="16" rx="8" fill="${p.title}"/></svg>`;
}
