// part D
// Sand Fall
P.push({ id: '121_SANDFALL', name: 'Sand Fall', bg: '#2C3E55', title: '#F2C766', art: (() => {
  const id = 'p121_SANDFALL_clip';
  let g = `<g transform="rotate(-6 500 620)"><clipPath id="${id}"><rect x="140" y="250" width="720" height="720" rx="26"/></clipPath>`;
  g += `<rect x="140" y="250" width="720" height="720" rx="26" fill="${CREAM}"/><g clip-path="url(#${id})">`;
  g += `<path d="M100 640 Q260 520 410 600 Q580 500 900 590 L900 1000 L100 1000Z" fill="#4F7FA8" ${S}/>`;
  g += `<path d="M100 720 Q280 630 450 700 Q640 630 900 690 L900 1000 L100 1000Z" fill="#D98C86" ${S}/>`;
  g += `<path d="M100 800 Q330 730 560 790 Q730 750 900 780 L900 1000 L100 1000Z" fill="#6F9A5B" ${S}/>`;
  // fresh mustard heap where the block is dissolving
  g += `<path d="M392 608 Q470 500 548 596 Z" fill="#F2C94C" ${S}/>`;
  const grains = [[476, 478], [504, 494], [456, 500], [522, 512], [486, 524], [444, 530], [510, 540], [470, 552]];
  grains.forEach(([x, y]) => g += `<rect x="${x}" y="${y}" width="18" height="18" rx="4" fill="#F2C94C" stroke="${INK}" stroke-width="4"/>`);
  g += `</g><rect x="140" y="250" width="720" height="720" rx="26" fill="none" ${S}/>`;
  // falling T block
  [[380, 290], [470, 290], [560, 290], [470, 380]].forEach(([x, y]) => g += R(x, y, 90, 90, '#F2C94C', 14));
  return g + '</g>';
})() });

// Maze Paint
P.push({ id: '125_AMAZE', name: 'Maze Paint', bg: '#8FA67A', title: '#23331C', art: (() => {
  const map = ['#######', '#.....#', '#.#.#.#', '#.#...#', '#.###.#', '#.....#', '#######'];
  const painted = ['1,1', '1,2', '1,3', '1,4', '1,5', '2,5', '3,5', '3,5', '3,4'];
  const cs = 100, x0 = 120, y0 = 250;
  let g = `<g transform="rotate(-8 520 620)">${R(x0, y0, cs * 7, cs * 7, '#2F5E5B', 26)}`;
  map.forEach((row, r) => [...row].forEach((ch, c) => {
    if (ch === '#') return;
    const p = painted.includes(`${r},${c}`);
    g += `<rect x="${x0 + c * cs + 4}" y="${y0 + r * cs + 4}" width="${cs - 8}" height="${cs - 8}" rx="12" fill="${p ? '#F2C94C' : CREAM}"/>`;
  }));
  // ball sliding left along the bottom corridor
  const bx = x0 + 3 * cs + cs / 2 + 10, by = y0 + 3 * cs + cs / 2;
  g += `<path d="M${bx + 70} ${by - 22} L${bx + 120} ${by - 22} M${bx + 74} ${by + 22} L${bx + 140} ${by + 22}" ${S}/>`;
  g += C(bx, by, 40, '#A3344E');
  return g + '</g>';
})() });

// Animal Stack
P.push({ id: '128_ANIMALTOWER', name: 'Animal Stack', bg: '#D98C86', title: '#4A1726', art: (() => {
  let g = `<g transform="translate(520 800) scale(1.22) rotate(-3) translate(-470 -800)">`;
  // platform
  g += R(250, 770, 440, 70, '#7A4A36', 20);
  // turtle
    g += R(340, 735, 50, 45, '#9DBF7E', 14) + R(550, 735, 50, 45, '#9DBF7E', 14);
  g += C(650, 715, 36, '#9DBF7E') + `<circle cx="662" cy="706" r="7" fill="${INK}"/>`;
  g += `<path d="M320 750 Q320 640 470 640 Q620 640 620 750 Z" fill="#6F9A5B" ${S}/>`;
  g += `<path d="M380 655 L420 700 L520 700 L560 655 M420 700 L400 750 M520 700 L540 750" fill="none" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/>`;
  // elephant
  g += R(380, 580, 40, 70, '#8E9BB0', 12) + R(530, 580, 40, 70, '#8E9BB0', 12);
  g += R(360, 520, 240, 100, '#8E9BB0', 44);
  g += `<path d="M330 560 Q300 600 320 640 Q332 652 344 640" fill="none" stroke="${INK}" stroke-width="30" stroke-linecap="round"/><path d="M330 560 Q300 600 320 640 Q332 652 344 640" fill="none" stroke="#8E9BB0" stroke-width="16" stroke-linecap="round"/>`;
  g += C(350, 530, 58, '#8E9BB0') + `<ellipse cx="400" cy="530" rx="34" ry="44" fill="#A9B4C4" ${S}/><circle cx="332" cy="520" r="7" fill="${INK}"/>`;
  // cow
  g += R(395, 455, 30, 70, CREAM, 10) + R(525, 455, 30, 70, CREAM, 10);
  g += R(370, 420, 220, 90, CREAM, 36);
  g += `<ellipse cx="430" cy="450" rx="26" ry="18" fill="${INK}"/><ellipse cx="520" cy="478" rx="22" ry="14" fill="${INK}"/>`;
  g += `<path d="M598 372 l-14 -24 M652 372 l14 -24" ${S}/>`;
  g += R(570, 365, 110, 100, CREAM, 36) + `<ellipse cx="625" cy="445" rx="46" ry="26" fill="#E9A8A0" ${S}/><circle cx="600" cy="400" r="7" fill="${INK}"/><circle cx="650" cy="400" r="7" fill="${INK}"/><circle cx="610" cy="446" r="5" fill="${INK}"/><circle cx="640" cy="446" r="5" fill="${INK}"/>`;
  // panda
  g += `<ellipse cx="470" cy="385" rx="76" ry="42" fill="${CREAM}" ${S}/><path d="M408 368 Q396 400 420 410 M532 368 Q544 400 520 410" fill="none" stroke="${INK}" stroke-width="22" stroke-linecap="round"/>`;
  g += C(428, 280, 22, INK) + C(512, 280, 22, INK) + C(470, 320, 60, CREAM);
  g += `<ellipse cx="447" cy="318" rx="15" ry="20" fill="${INK}" transform="rotate(25 447 318)"/><ellipse cx="493" cy="318" rx="15" ry="20" fill="${INK}" transform="rotate(-25 493 318)"/>`;
  g += `<circle cx="449" cy="315" r="5" fill="${CREAM}"/><circle cx="491" cy="315" r="5" fill="${CREAM}"/><ellipse cx="470" cy="344" rx="10" ry="7" fill="${INK}"/>`;
  return g + '</g>';
})() });

// Ball Run
P.push({ id: '132_SLOPE', name: 'Ball Run', bg: '#C8643F', title: '#3A1A14', art: (() => {
  const vy = 270, by = 860, xl = y => 590 + (y - vy) / (by - vy) * (20 - 590), xr = y => 650 + (y - vy) / (by - vy) * (980 - 650);
  let g = `<path d="M${xl(by)} ${by} L${xl(vy)} ${vy} L${xr(vy)} ${vy} L${xr(by)} ${by}Z" fill="${CREAM}" ${S}/>`;
  for (let i = 0; i < 8; i += 2) {
    const a = vy + (by - vy) * (i / 8) ** 2, b = vy + (by - vy) * ((i + 1) / 8) ** 2;
    g += `<path d="M${xl(a)} ${a} L${xr(a)} ${a} L${xr(b)} ${b} L${xl(b)} ${b}Z" fill="#E9C49A"/>`;
  }
  g += `<path d="M${xl(by)} ${by} L${xl(vy)} ${vy} L${xr(vy)} ${vy} L${xr(by)} ${by}" fill="none" ${S}/>`;
  const block = (y, f0, f1, h) => { const w = xr(y) - xl(y), x0 = xl(y) + w * f0, x1 = xl(y) + w * f1, d = h * .35;
    return `<path d="M${x0} ${y - h} L${x0 + d * .3} ${y - h - d} L${x1 - d * .3} ${y - h - d} L${x1} ${y - h}Z" fill="#D98C86" ${S}/>` + R(x0, y - h, x1 - x0, h, '#A3344E', 6); };
  g += block(360, .5, .92, 44) + block(500, .06, .44, 90);
  // ball with a band to show it rolling
  g += C(520, 680, 96, '#F2C94C') + `<path d="M440 630 Q520 690 600 630" fill="none" ${S}/>`;
  g += `<path d="M360 600 L300 600 M370 650 L290 650 M380 700 L320 700" ${S}/>`;
  return g;
})() });

// Spades
P.push({ id: '134_SPADES', name: 'Spades', bg: '#2F5E5B', title: '#F3E3C3', art: (() => {
  const card = (x, y, rot, rank, big) => `<g transform="rotate(${rot} ${x + 160} ${y + 220})">${R(x, y, 320, 440, CREAM, 30)}${T(x + 70, y + 110, 100, INK, rank)}${spade(x + 70, y + 160, .7, INK)}${big ? spade(x + 175, y + 250, 2.6, INK) : spade(x + 175, y + 250, 1.4, INK)}</g>`;
  const back = (x, y, rot) => `<g transform="rotate(${rot} ${x + 160} ${y + 220})">${R(x, y, 320, 440, '#A3344E', 30)}<rect x="${x + 30}" y="${y + 30}" width="260" height="380" rx="18" fill="none" stroke="${CREAM}" stroke-width="8"/><circle cx="${x + 160}" cy="${y + 220}" r="70" fill="none" stroke="${CREAM}" stroke-width="8"/></g>`;
  return back(130, 340, -18) + card(470, 300, 15, 'K') + card(290, 280, -2, 'A', true);
})() });

// Snakes
P.push({ id: '136_SNAKES', name: 'Snakes', bg: '#5E6B34', title: '#F4E6C4', art: (() => {
  const snake = (x0, y0, x1, y1, amp, waves, r, c1, c2) => {
    const len = Math.hypot(x1 - x0, y1 - y0), n = Math.round(len / (r * .75)), ux = (x1 - x0) / len, uy = (y1 - y0) / len, pts = [];
    for (let i = 0; i <= n; i++) { const t = i / n, s = amp * Math.sin(t * Math.PI * 2 * waves); pts.push([x0 + (x1 - x0) * t - uy * s, y0 + (y1 - y0) * t + ux * s]); }
    let g = ''; pts.forEach(([x, y], i) => g += C(x, y, r * (.62 + .38 * i / n), i % 2 ? c1 : c2));
    const [hx, hy] = pts[n], [px, py] = pts[n - 1], d = Math.hypot(hx - px, hy - py), dx = (hx - px) / d, dy = (hy - py) / d;
    [-1, 1].forEach(k => { const ex = hx + dx * r * .3 - dy * r * .45 * k, ey = hy + dy * r * .3 + dx * r * .45 * k;
      g += `<circle cx="${ex}" cy="${ey}" r="${r * .3}" fill="${CREAM}" stroke="${INK}" stroke-width="5"/><circle cx="${ex + dx * r * .1}" cy="${ey + dy * r * .1}" r="${r * .14}" fill="${INK}"/>`; });
    return g;
  };
  let g = '';
  const food = [[300, 330, '#F2C94C'], [640, 290, '#D98C86'], [720, 520, CREAM], [200, 520, '#D98C86'], [420, 760, '#F2C94C'], [560, 470, CREAM], [760, 740, '#F2C94C'], [140, 700, CREAM], [470, 300, '#4F7FA8'], [360, 470, '#F2C94C']];
  food.forEach(([x, y, f]) => g += `<circle cx="${x}" cy="${y}" r="14" fill="${f}" stroke="${INK}" stroke-width="5"/>`);
  g += snake(900, 420, 590, 330, 34, 1, 40, '#4F7FA8', '#7FA6C8');
  g += snake(960, 860, 560, 600, 50, 1.2, 50, '#A3344E', '#D98C86');
  g += snake(60, 900, 430, 500, 70, 1.5, 58, '#E0A43E', '#F2C94C');
  return g;
})() });

// Tower
P.push({ id: '139_TOWER', name: 'Tower', bg: '#E0A43E', title: '#4A2A10', art: (() => {
  const blk = (x, y, f, rot = 0) => {
    let w = '';
    for (let i = 0; i < 4; i++) w += `<rect x="${x + 36 + i * 72}" y="${y + 30}" width="40" height="40" rx="8" fill="${CREAM}" stroke="${INK}" stroke-width="5"/>`;
    return `<g transform="rotate(${rot} ${x + 170} ${y + 50})">${R(x, y, 340, 100, f, 14)}${w}</g>`;
  };
  let g = blk(250, 710, '#4F7FA8') + blk(270, 610, '#A3344E') + blk(236, 510, '#6F9A5B') + blk(262, 410, '#A3344E');
  // swinging block on a rope
  g += `<g transform="rotate(9 640 -40)"><path d="M640 -40 L640 200" ${S}/><path d="M640 200 L560 240 M640 200 L720 240" ${S}/>${blk(470, 236, '#4F7FA8')}</g>`;
  g += `<path d="M846 200 Q872 236 868 276 M804 226 Q822 250 820 276" fill="none" ${S}/>`;
  return g;
})() });

// Pointers
P.push({ id: '141_ARROWS', name: 'Pointers', bg: '#F1E4CC', title: '#7A2238', art: (() => {
  const dirs = [[0, 1, 1, 3, 2], [2, 0, 3, 1, -1], [1, 3, 0, 2, 0], [0, 2, 1, 1, 3], [3, 1, 2, 0, 2]];
  const cs = 118, x0 = 104, y0 = 280;
  const arrow = (cx, cy, d, col) => `<path transform="translate(${cx} ${cy}) rotate(${d * 90})" d="M0 38 L0 -32 M-28 -6 L0 -36 L28 -6" fill="none" stroke="${col}" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"/>`;
  let g = `<g transform="rotate(-8 500 600)">${R(x0 - 16, y0 - 16, cs * 5 + 32, cs * 5 + 32, '#E9C49A', 30)}`;
  dirs.forEach((row, r) => row.forEach((d, c) => {
    const x = x0 + c * cs + 7, y = y0 + r * cs + 7;
    if (d < 0) { g += `<rect x="${x}" y="${y}" width="${cs - 14}" height="${cs - 14}" rx="20" fill="none" stroke="${INK}" stroke-width="5" stroke-dasharray="12 12" opacity=".5"/>`; return; }
    g += R(x, y, cs - 14, cs - 14, '#A3344E', 20) + arrow(x + (cs - 14) / 2, y + (cs - 14) / 2, d, CREAM);
  }));
  // the tile flying off the right edge
  const fx = 724, fy = y0 + cs + 7;
  g += `<path d="M${fx - 96} ${fy + 30} L${fx - 50} ${fy + 30} M${fx - 106} ${fy + 52} L${fx - 36} ${fy + 52} M${fx - 96} ${fy + 74} L${fx - 50} ${fy + 74}" ${S}/>`;
  g += R(fx, fy, cs - 14, cs - 14, '#F2C94C', 20) + arrow(fx + (cs - 14) / 2, fy + (cs - 14) / 2, 1, INK);
  return g + '</g>';
})() });

// Guess The Person
P.push({ id: '145_GUESS_THE_PERSON', name: 'Guess The Person', bg: '#7A4A36', title: '#F6D9A8', art: (() => {
  const face = (x, y, skin, hair, style, shirt, extra = '') => {
    const cx = x + 95, cy = y + 105; let g = R(x, y, 190, 240, CREAM, 22);
    if (style === 'long') g += `<rect x="${cx - 68}" y="${cy - 60}" width="136" height="130" rx="50" fill="${hair}" ${S}/>`;
    g += `<path d="M${cx - 70} ${y + 232} Q${cx - 70} ${cy + 66} ${cx} ${cy + 66} Q${cx + 70} ${cy + 66} ${cx + 70} ${y + 232}Z" fill="${shirt}" ${S}/>`;
    g += C(cx, cy, 54, skin);
    if (style === 'short' || style === 'long') g += `<path d="M${cx - 56} ${cy - 2} A56 56 0 0 1 ${cx + 56} ${cy - 2} Q${cx + 10} ${cy - 34} ${cx - 56} ${cy - 2}Z" fill="${hair}" ${S}/>`;
    if (style === 'hat') g += `<path d="M${cx - 44} ${cy - 30} L${cx - 36} ${cy - 84} L${cx + 36} ${cy - 84} L${cx + 44} ${cy - 30}Z" fill="${hair}" ${S}/><path d="M${cx - 76} ${cy - 30} L${cx + 76} ${cy - 30}" ${S}/>`;
    if (extra === 'beard') g += `<path d="M${cx - 52} ${cy + 14} Q${cx - 44} ${cy + 74} ${cx} ${cy + 76} Q${cx + 44} ${cy + 74} ${cx + 52} ${cy + 14} Q${cx + 30} ${cy + 26} ${cx} ${cy + 24} Q${cx - 30} ${cy + 26} ${cx - 52} ${cy + 14}Z" fill="${hair}" ${S}/>`;
    g += `<circle cx="${cx - 20}" cy="${cy + 6}" r="7" fill="${INK}"/><circle cx="${cx + 20}" cy="${cy + 6}" r="7" fill="${INK}"/><path d="M${cx - 16} ${cy + 30} Q${cx} ${cy + 42} ${cx + 16} ${cy + 30}" fill="none" stroke="${extra === 'beard' ? CREAM : INK}" stroke-width="6" stroke-linecap="round"/>`;
    if (extra === 'glasses') g += `<circle cx="${cx - 20}" cy="${cy + 6}" r="18" fill="none" stroke="${INK}" stroke-width="6"/><circle cx="${cx + 20}" cy="${cy + 6}" r="18" fill="none" stroke="${INK}" stroke-width="6"/>`;
    return g;
  };
  const backCard = (x, y) => R(x, y, 190, 240, '#A3344E', 22) + `<rect x="${x + 22}" y="${y + 22}" width="146" height="196" rx="14" fill="none" stroke="${CREAM}" stroke-width="6"/>`;
  let g = `<g transform="rotate(-6 460 560) translate(455 290) scale(1.1) translate(-455 -290)">`;
  g += face(150, 290, '#E9C49A', '#A3344E', 'long', '#6F9A5B');
  g += face(360, 290, '#C8946A', INK, 'short', '#F2C94C', 'glasses');
  g += backCard(570, 290);
  g += face(150, 550, '#8A5A3C', '#4F7FA8', 'hat', '#D98C86');
  g += face(360, 550, '#F0CFA8', '#7A4A36', 'short', '#4F7FA8', 'beard');
  g += face(570, 550, '#E9C49A', '#E0A43E', 'long', '#A3344E', 'glasses');
  g += '</g>';
  g += C(690, 250, 84, '#F2C94C') + T(690, 298, 140, INK, '?');
  return g;
})() });

// Matching Numbers
P.push({ id: '152_MATCHINGNUMBERS', name: 'Matching Numbers', bg: '#E9D6B4', title: '#7A2238', art: (() => {
  const d = [[1, 9, 4, 6, 2, 8], [5, 5, 3, 7, 9, 1], [8, 2, 6, 4, 4, 3], [7, 3, 9, 1, 5, 6], [2, 8, 6, 5, 7, 4], [4, 1, 3, 9, 2, 8]];
  const done = ['0,0', '0,1', '2,3', '2,4', '1,0', '1,1', '3,4', '4,4'], hot = ['1,2', '1,3'];
  const cs = 118, x0 = 160, y0 = 260;
  let g = `<g transform="rotate(-7 520 620)">${R(x0 - 10, y0 - 10, cs * 6 + 20, cs * 6 + 20, CREAM, 26)}`;
  for (let i = 1; i < 6; i++) g += `<line x1="${x0 + i * cs}" y1="${y0}" x2="${x0 + i * cs}" y2="${y0 + 6 * cs}" stroke="${INK}" stroke-width="4" opacity=".25"/><line x1="${x0}" y1="${y0 + i * cs}" x2="${x0 + 6 * cs}" y2="${y0 + i * cs}" stroke="${INK}" stroke-width="4" opacity=".25"/>`;
  hot.forEach(k => { const [r, c] = k.split(',').map(Number); g += R(x0 + c * cs + 8, y0 + r * cs + 8, cs - 16, cs - 16, '#F2C94C', 22); });
  d.forEach((row, r) => row.forEach((v, c) => {
    const k = `${r},${c}`, cx = x0 + c * cs + cs / 2, cy = y0 + r * cs + cs / 2;
    if (done.includes(k)) g += T(cx, cy + 28, 80, INK, v, 'opacity=".25"') + `<path d="M${cx - 34} ${cy + 26} L${cx + 34} ${cy - 26}" stroke="#A3344E" stroke-width="10" stroke-linecap="round"/>`;
    else g += T(cx, cy + 28, 80, INK, v);
  }));
  return g + '</g>';
})() });

// Petdoku
P.push({ id: '154_QUEENS', name: 'Petdoku', bg: '#7A2238', title: '#F6D9A8', art: (() => {
  const reg = ['AABBBC', 'ADDBCC', 'ADEECC', 'FDEEEC', 'FFFECC', 'FFFFCC'];
  const col = { A: '#D98C86', B: '#F2C94C', C: '#4F7FA8', D: '#6F9A5B', E: '#2F5E5B', F: '#C8643F' };
  const cs = 106, x0 = 124, y0 = 262;
  const cat = (cx, cy) => `<path d="M${cx - 34} ${cy - 10} L${cx - 30} ${cy - 50} L${cx - 6} ${cy - 30}Z M${cx + 34} ${cy - 10} L${cx + 30} ${cy - 50} L${cx + 6} ${cy - 30}Z" fill="${CREAM}" ${S}/>${C(cx, cy, 36, CREAM)}<circle cx="${cx - 13}" cy="${cy - 4}" r="6" fill="${INK}"/><circle cx="${cx + 13}" cy="${cy - 4}" r="6" fill="${INK}"/><path d="M${cx - 6} ${cy + 10} L${cx + 6} ${cy + 10} L${cx} ${cy + 16}Z" fill="#A3344E" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/>`;
  const dog = (cx, cy) => `${C(cx, cy, 36, '#E9C49A')}<ellipse cx="${cx - 34}" cy="${cy}" rx="14" ry="26" fill="#7A4A36" ${S}/><ellipse cx="${cx + 34}" cy="${cy}" rx="14" ry="26" fill="#7A4A36" ${S}/><circle cx="${cx - 12}" cy="${cy - 6}" r="6" fill="${INK}"/><circle cx="${cx + 12}" cy="${cy - 6}" r="6" fill="${INK}"/><ellipse cx="${cx}" cy="${cy + 12}" rx="9" ry="7" fill="${INK}"/>`;
  let g = `<g transform="rotate(-7 520 620)">${R(x0 - 14, y0 - 14, cs * 6 + 28, cs * 6 + 28, CREAM, 28)}`;
  reg.forEach((row, r) => [...row].forEach((k, c) => g += `<rect x="${x0 + c * cs + 6}" y="${y0 + r * cs + 6}" width="${cs - 12}" height="${cs - 12}" rx="18" fill="${col[k]}"/>`));
  const at = (r, c) => [x0 + c * cs + cs / 2, y0 + r * cs + cs / 2 + 4];
  const pet = (f, r, c) => { const [x, y] = at(r, c); return `<g transform="translate(${x} ${y}) scale(1.15) translate(${-x} ${-y})">${f(x, y)}</g>`; };
  g += pet(cat, 0, 3) + pet(dog, 1, 0) + pet(cat, 2, 4) + pet(dog, 3, 2) + pet(cat, 4, 5) + pet(dog, 5, 1);
  return g + '</g>';
})() });

// Shikaku
P.push({ id: '158_SHIKAKU', name: 'Shikaku', bg: '#2F5E5B', title: '#F2C766', art: (() => {
  // [col, row, w, h, colour, number col, number row]
  const rects = [[0, 0, 2, 2, '#D98C86', 1, 0], [2, 0, 4, 1, '#F2C94C', 4, 0], [2, 1, 1, 3, '#4F7FA8', 2, 2], [3, 1, 3, 2, '#6F9A5B', 4, 2],
    [0, 2, 2, 1, '#E9C49A', 0, 2], [0, 3, 1, 3, '#F2C94C', 0, 4], [1, 3, 1, 2, '#D98C86', 1, 3], [3, 3, 3, 1, '#D98C86', 5, 3],
    [2, 4, 4, 2, '#A3344E', 4, 4], [1, 5, 1, 1, '#6F9A5B', 1, 5]];
  const cs = 102, x0 = 126, y0 = 262;
  let g = `<g transform="rotate(-6 520 620)">${R(x0 - 14, y0 - 14, cs * 6 + 28, cs * 6 + 28, CREAM, 28)}`;
  for (let i = 1; i < 6; i++) g += `<line x1="${x0 + i * cs}" y1="${y0}" x2="${x0 + i * cs}" y2="${y0 + 6 * cs}" stroke="${INK}" stroke-width="3" opacity=".2"/><line x1="${x0}" y1="${y0 + i * cs}" x2="${x0 + 6 * cs}" y2="${y0 + i * cs}" stroke="${INK}" stroke-width="3" opacity=".2"/>`;
  rects.forEach(([c, r, w, h, f, nc, nr]) => {
    g += `<rect x="${x0 + c * cs + 7}" y="${y0 + r * cs + 7}" width="${w * cs - 14}" height="${h * cs - 14}" rx="18" fill="${f}" stroke="${INK}" stroke-width="6"/>`;
    g += T(x0 + nc * cs + cs / 2, y0 + nr * cs + cs / 2 + 26, 76, f === '#A3344E' ? CREAM : INK, w * h);
  });
  return g + '</g>';
})() });
