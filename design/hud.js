/* The OLD pixel-art GUI (hexagons), kept only for the design doc's mock-ups and playable view until they are redrawn. The game's GUI is flat glass since 2026-12-13: docs/design-system.md.
 * One unit = one art pixel, the same size as in ships and rocks. Only uses fillRect, at whole pixels.
 * HUD.pixel(w, h) = real pixels per art pixel on a screen. Phones get larger parts (big), never larger pixels. */
(function (root) {
  const K = '#07070c', COLORS = { hp: ['#5c1622', '#d23c46', '#ff8d84'], shield: ['#123a63', '#2b86d8', '#8cd2ff'], cargo: ['#573a12', '#cf8d2a', '#ffd07a'], xp: ['#3a1f63', '#9157d8', '#cfa6ff'] };
  /** Locked: a Full HD screen is 960 × 540 art pixels. Whole numbers only, so pixels stay square. */
  const pixel = (w, h) => Math.max(1, Math.round(Math.min(w / 960, h / 540)));

  /* ---------- letters: Departure Mono by Helena Zhang, SIL Open Font License 1.1, see docs/credits.md. 7 px per letter, capitals 8 px high.
   * From ! to `, ten rows each, two base-36 digits per row, lowest bit = left pixel ---------- */
  const FONT = '000808080808080008 000k0k0k 0014143i0k0k1r0a0a 080s160a0s1414160s08 001w22100g08102a0y 000c0i021w1e0i0i0c 00080808 0g08040404040404080g 04080g0g0g0g0g0g0804 0008160s1608 00000008081q0808 00000000000000080804 00000000000s 000000000000000808 0w0w0g0g080804040202 000s0y0y0y0y0y0y0s 00080e08080808081q 000s0y0w0g0804021q 000s0y0w0o0w0w0y0s 001c14100y0y1q0w0w 001q02020u0w0w0y0s 000s0y020u0y0y0y0s 001q0w0w0g08040404 000s0y0y0s0y0y0y0s 000s0y0y0y1o0w0y0s 000000080800000808 00000008080000080804 00000g08040204080g 000000001q001q 000004080g0w0g0804 000s0y0w0g08080008 000s0y0w181616160k 00080k0y0y1q0y0y0y 000u0y0y0u0y0y0y0u 000s0y020202020y0s 000u0y0y0y0y0y0y0u 001q02020u0202021q 001q02020u02020202 000s0y02021e0y0y0s 000y0y0y1q0y0y0y0y 001q0808080808081q 001k0w0w0w0w0w0y0s 000y0i0a0e0i0i0y0y 00020202020202021q 000y0y1i16160y0y0y 000y0y12161e0y0y0y 000s0y0y0y0y0y0y0s 000u0y0y0y0u020202 000s0y0y0y0y0y0y0s1c 000u0y0y0y0u0i0y0y 000s0y020s0w0w0y0s 001q08080808080808 000y0y0y0y0y0y0y0s 000y0y0y0y0y0k0k08 000y0y0y16160k0k0k 000y0y0k080k0y0y0y 000y0y0y0k08080808 001q0w0g080402021q 0s04040404040404040s 0202040408080g0g0w0w 0s0g0g0g0g0g0g0g0g0s 00080k 00000000000000001q 0408'.split(' ');
  const store = {};
  /** Letter as rows of runs [x, y, width]. Sizes 2 and 4 have smoothed corners. */
  function runs(ch, size) {
    if (store[ch + size]) return store[ch + size];
    const g = FONT[ch.charCodeAt(0) - 33] || ''; let m = Array.from({ length: 10 }, (_, j) => { const r = parseInt(g.substr(j * 2, 2) || '0', 36); return Array.from({ length: 7 }, (_, i) => r >> i & 1); });
    for (let s = 1; s < size; s *= 2) { const o = m, at = (x, y) => (o[y] || [])[x] || 0; m = Array.from({ length: o.length * 2 }, (_, y) => Array.from({ length: o[0].length * 2 }, (_, x) => { const a = x >> 1, b = y >> 1, v = at(a, b), h = at(a + (x & 1 ? 1 : -1), b), w = at(a, b + (y & 1 ? 1 : -1)), h2 = at(a + (x & 1 ? -1 : 1), b), w2 = at(a, b + (y & 1 ? -1 : 1)); return v || (h && w && !w2 && !h2 ? 1 : 0); })); }
    const out = []; m.forEach((row, y) => { for (let x = 0; x < row.length; x++) if (row[x]) { let e = x; while (row[e]) e++; out.push([x, y, e - x]); x = e; } }); return store[ch + size] = out;
  }
  const width = (s, size = 1) => String(s).length * 7 * size - size;
  /** Y = top of a line that is 7 × size high. align: 0 left, .5 middle, 1 right. rim = black outline, for text on top of space. */
  function text(x, s, X, Y, c = '#e9eef7', { size = 1, align = 0, rim = false } = {}) {
    s = String(s).toUpperCase(); X = Math.round(X - width(s, size) * align); Y = Math.round(Y - 1.5 * size); const each = fn => [...s].forEach((ch, i) => { for (const r of runs(ch, size)) fn(X + i * 7 * size + r[0], Y + r[1], r[2]); });
    if (rim) { x.fillStyle = K; each((a, b, w) => x.fillRect(a - 1, b - 1, w + 2, 3)); } x.fillStyle = c; each((a, b, w) => x.fillRect(a, b, w, 1));
  }

  /* ---------- hexagons: pointed left and right, flat on top, any length ---------- */
  const tip = (j, h) => Math.floor(Math.max(0, h / 2 - .5 - Math.min(j, h - 1 - j)) / 2);
  const hex = (x, X, Y, w, h, c) => { x.fillStyle = c; for (let j = 0; j < h; j++) x.fillRect(X + tip(j, h), Y + j, w - 2 * tip(j, h), 1); };
  /** A cut crystal w × h (Lode's icon, game/Assets/_Game/UI/Kit.cs Crystal): dark rim, left half light, right half dark, a pale ridge, pointed at the top and the bottom. */
  const crystal = (x, X, Y, w, h) => { for (let j = 0; j < h; j++) { const t = (j + .5) / h, half = (t < .34 ? .45 + .55 * t / .34 : 1 - .88 * (t - .34) / .66) * w / 2, a = Math.round(w / 2 - half), b = Math.round(w / 2 + half), m = w >> 1;
    x.fillStyle = '#4e2380'; x.fillRect(X + a, Y + j, b - a, 1); if (b - a > 2) { x.fillStyle = '#c070ff'; x.fillRect(X + a + 1, Y + j, m - a - 1, 1); x.fillStyle = '#8a3fd0'; x.fillRect(X + m, Y + j, b - m - 1, 1); x.fillStyle = '#e3c2ff'; x.fillRect(X + m - 1, Y + j, 1, 1); } } };
  /** Hexagon with a black outline and a metal frame, light from the top. For anything that is not a hexagon use card. */
  function frame(x, X, Y, w, h, { edge = '#8793a8', dark = '#465066', fill = '#0e1424e8' } = {}) {
    for (let j = 0; j < h; j++) { const t = tip(j, h), L = X + t, W = w - 2 * t, end = j === 0 || j === h - 1, rim = j === 1 || j === h - 2, c = j < h / 2 ? edge : dark;
      x.fillStyle = K; if (end) { x.fillRect(L, Y + j, W, 1); continue; } x.fillRect(L, Y + j, 1, 1); x.fillRect(L + W - 1, Y + j, 1, 1);
      x.fillStyle = c; if (rim) { x.fillRect(L + 1, Y + j, W - 2, 1); continue; } x.fillRect(L + 1, Y + j, 1, 1); x.fillRect(L + W - 2, Y + j, 1, 1); x.fillStyle = fill; x.fillRect(L + 2, Y + j, W - 4, 1); }
  }
  /** Card or panel of any size, in 3 × 3 parts: four fixed corners, as wide as high, and straight edges that grow. Same outline and metal as frame. */
  function card(x, X, Y, w, h, { corner = 6, edge = '#8793a8', dark = '#465066', fill = '#0e1424e8' } = {}) {
    const step = j => Math.max(0, corner - Math.min(j, h - 1 - j)), px = (a, j, n, c) => { x.fillStyle = c; x.fillRect(X + a, Y + j, n, 1); };
    for (let j = 0; j < h; j++) {
      const t = step(j), c = j < h - 1 - corner ? edge : dark;
      if (j === 0 || j === h - 1) { px(t, j, w - 2 * t, K); continue; }
      px(t, j, 1, K); px(w - 1 - t, j, 1, K);
      if (j === 1 || j === h - 2) { px(t + 1, j, w - 2 * t - 2, c); continue; }
      const n = t ? 2 : 1; px(t + 1, j, n, c); px(w - 1 - t - n, j, n, c); px(t + 1 + n, j, w - 2 * (t + 1 + n), fill); // slanted lines are 2 px wide, so they look as strong as straight ones
    }
  }
  /** Bar made of hexagon cells. id = hp | shield | cargo | xp */
  function bar(x, X, Y, w, h, id, v, max, { label = '', size = 1, value = `${Math.ceil(v)}/${max}` } = {}) {
    const [lo, mid, hi] = COLORS[id], full = Math.round((w - 6) * Math.max(0, Math.min(1, v / (max || 1)))), cell = Math.max(8, Math.round(h * .8)); frame(x, X, Y, w, h, { fill: '#0a0e1aee' });
    for (let j = 3; j < h - 3; j++) { const t = tip(j, h), L = X + 3 + t, end = X + 3 + full - t; if (end <= L) continue; x.fillStyle = j === 3 ? hi : j > h - 6 ? lo : mid; x.fillRect(L, Y + j, end - L, 1);
      x.fillStyle = lo; for (let k = X + cell + 3; k - t < end - 1; k += cell) if (k - t > L) x.fillRect(k - t, Y + j, 1, 1); }
    const ty = Y + Math.round((h - 7 * size) / 2); if (label) text(x, label, X + 5 + h / 3, ty, '#fff', { size, rim: true }); if (value) text(x, value, label ? X + w - 4 - h / 3 : X + w / 2, ty, '#fff', { size, align: label ? 1 : .5, rim: true });
  }

  /* ---------- the parts on screen. s = { level, xp:[v,max], hp, shield, cargo, lode (or the old name coins) } ---------- */
  function status(x, X, Y, s, big) {
    const z = big ? 2 : 1, h = big ? 26 : 16, H = 4 * h, W = Math.round(H * 1.14), bw = big ? 250 : 150;
    [['hp', 'HP'], ['shield', 'Shield'], ['cargo', 'Cargo'], ['xp', 'XP']].forEach(([id, label], i) => { const c = (i + .5) * h; bar(x, X + W - tip(c, H) - Math.round(h / 3), Y + i * h, bw, h, id, s[id][0], s[id][1], { label, size: z }); });
    frame(x, X, Y, W, H, { edge: '#cfa6ff', dark: '#6b3fa8', fill: '#171028f4' }); text(x, 'Level', X + W / 2, Y + H * .2, '#cfa6ff', { size: z, align: .5 }); text(x, s.level, X + W / 2, Y + H * .42, '#fff', { size: z * 2, align: .5 });
    const c = String(s.lode ?? s.coins).replace(/\B(?=(\d{3})+$)/g, ' '), cw = width(c, z) + h * 1.9 | 0, cx = X + H / 4 | 0, cy = Y + H + 1; frame(x, cx, cy, cw, h); crystal(x, cx + h / 2 - (h * .25 | 0) | 0, cy + (h - (h * .7 | 0)) / 2 | 0, h * .5 | 0, h * .7 | 0); text(x, c, cx + cw - h / 2 - 1, cy + (h - 7 * z) / 2, '#e3c2ff', { size: z, align: 1 });
  }
  const banner = (x, X, Y, s, c, big) => { const z = big ? 2 : 1, h = big ? 26 : 16, w = width(s, z) + h * 1.5 | 0; frame(x, X - w / 2 | 0, Y, w, h, { edge: c, dark: c }); text(x, s, X, Y + (h - 7 * z) / 2, c, { size: z, align: .5 }); };
  /** Menu pictures in one colour, 24 × 24: [lines, inside], one base-36 number per row, lowest bit = left pixel.
   * Pixel Icon Library by HackerNoon, CC BY 4.0, see docs/credits.md. The ship, the flask and the person are our own. */
  const ICONS = {
    Fit: ['0 0 0 2pz4 1czk ohs ohs nrpc 10etc 18nwg 18bnk 16800 mfeo b7pc c80 640 320 1j0 rg dq 70 3g g 0', '0 0 0 0 0 0 0 35s 35s 9hc m4g 2pz4 1kw sg e8 74 3k 1s w g 0 0 0 0'],   // a wrench, a placeholder until the final icon is picked (2026-12-12)
    Settings: ['0 buo buo 8zmo m580 ztso xpnc h6pc hjqo ys60 4ffri 3syo6 3syo6 4ffri ys60 hjqo h6pc xpnc ztso m580 8zmo buo buo 0', '0 0 0 4qo buo 94dc b8io 5adc 4xc0 a600 kcxc 16u0o 16u0o kcxc a600 4xc0 5adc b8io 94dc buo 4qo 0 0 0'],   // the gear: it was the Fit icon
    Missions: ['0 0 0 0 18y60 4zsou 4ok66 47pdi 3za06 3v2di 3syo6 3rx1i 3reo6 3r6di 3qz9i 3quiu 3quiu 3quiu 4zsou 2hwcc 0 0 0 0', '0 0 0 0 0 0 b8io s3bc 10ioo 14qbc 16u0o 17vnc 18e0o 18mbc 18tfc 18y60 18y60 18y60 0 0 0 0 0 0'],
    Achievements: ['0 0 5m80 5m80 4yebi 4yebi 40oo6 3v2di 3v2di 20cjw 1xjf0 ztso hxdc awo0 5m80 ow0 4qo 4qo 4qo 2t1c 2t1c 2t1c 0 0', '0 0 0 0 1edc 1edc z40o 14qbc 14qbc hjsg kcxc 94dc 4jpc buo 0 0 0 0 0 0 0 0 0 0'],
    Trade: ['0 5kow mgow 2cbk0 4dbwg 4dbls 4u9j4 4uvp4 3tkji 3sydi 4qo06 4ra66 3tnni 3t1hi 4qo06 29dtq 2t4u 26yu 23uu 23uu 2q0u pa0 340 0', '0 0 0 0 0 0 0 0 340 pa0 pa0 340 0 m60 pa0 340 0 m60 pa0 pa0 340 0 0 0'],
    Garage: ['0 4qo 740 d1c d1c phc u80 wlc wlc u80 245c 3io0 6bs0 by1c n6ko 19nno 1i350 1mavo 1w4r0 1edc d1c ow0 0 0', '0 0 4qo buo buo ow0 k5c hs0 hs0 k5c ow0 23k0 4wqo aj1c lrlc 188oo zt7c n5zc ow0 0 buo 0 0 0'],
    Account: ['0 0 ow0 1edc 245c 245c 245c 245c 245c 245c 1edc ow0 0 5m80 b8io guuo guuo guuo guuo guuo mh2o mh2o 0 0', '0 0 0 0 ow0 ow0 ow0 ow0 ow0 ow0 0 0 0 0 0 5m80 5m80 5m80 5m80 5m80 0 0 0 0'],
    Lab: ['0 1kw 6bk 1edc d1c d1c d1c d1c phc 1eo0 2t6o 5mao mh2o mh3c 19atg 18ykk 18y6c 1bxms 18y6c 18y6c 2hwcc 0 0 0', '0 0 0 0 0 0 0 0 0 0 0 0 0 mh2o 18liw 18xrs 18y60 15ypk 18y60 18y60 0 0 0 0'],
  };
  for (const id in ICONS) ICONS[id] = ICONS[id].map(t => t.split(' ').map(r => parseInt(r, 36)));
  /** k = 2 on phones. */
  function icon(x, id, X, Y, k = 1) {
    x.fillStyle = '#e9eef7'; X = Math.round(X) - 12 * k; Y = Math.round(Y) - 12 * k;
    ICONS[id].forEach((rows, soft) => { x.globalAlpha = soft ? .3 : 1; rows.forEach((r, j) => { for (let i = 0; i < 24; i++) if (r >> i & 1) x.fillRect(X + i * k, Y + j * k, k, k); }); }); x.globalAlpha = 1;
  }
  /** Text cut into lines that fit. */
  function wrap(s, w, size = 1) { const out = ['']; for (const word of s.split(' ')) { const line = out.at(-1) ? out.at(-1) + ' ' + word : word; if (out.at(-1) && width(line, size) > w) out.push(word); else out[out.length - 1] = line; } return out; }
  /** Numbers of a ship. groups = [[label, now, next, unit, lessIsBetter]]. A change shows beside the number: green is better, red is worse. */
  function stats(x, X, Y, w, groups, z) {
    const n = v => String(Math.round(v * 10) / 10).replace(/\B(?=(\d{3})+$)/g, ' ');
    for (const g of groups) {
      for (const [label, now, next, unit = '', less] of g) {
        const d = Math.round((next - now) * 10) / 10; text(x, label, X, Y, '#8fa3c2', { size: z }); text(x, n(now) + unit, X + w - 40 * z, Y, '#fff', { size: z, align: 1 });
        if (d) text(x, (d > 0 ? '+' : '-') + n(Math.abs(d)), X + w, Y, d > 0 === !less ? '#3fd6a8' : '#ff8d84', { size: z, align: 1 });
        Y += z > 1 ? 26 : 20;
      }
      Y += 12;
    }
  }
  /** Achievement, bottom right. pic = canvas of at most 36 px. t = seconds since it was earned: it slides in, waits and leaves. */
  function toast(x, W, H, a, t, big) {
    const z = big ? 2 : 1, h = 52, hw = 58, w = hw + 22 * z + Math.max(width(a.name, z), width(a.text, z)), up = Math.min(1, t * 4, (5 - t) * 4); if (up <= 0) return;
    const X = W - w - 8, Y = Math.round(H - (h + 8) * up); frame(x, X + hw / 2, Y + 5, w - hw / 2, h - 10); badge(x, X, Y, a.pic, true);
    text(x, a.name, X + hw + 4, Y + (big ? 9 : 16), '#ffe09a', { size: z }); text(x, a.text, X + hw + 4, Y + 29, '#c9d2e2', { size: z });
  }
  /** Hexagon with the picture of an achievement, 58 × 52. */
  function badge(x, X, Y, pic, got) { frame(x, X, Y, 58, 52, got ? { edge: '#ffc23d', dark: '#8a5a14', fill: '#171028' } : { edge: '#3c465a', dark: '#2a3142', fill: '#0a0e1a' }); x.globalAlpha = got ? 1 : .3; x.drawImage(pic, X + 29 - pic.width / 2 | 0, Y + 26 - pic.height / 2 | 0); x.globalAlpha = 1; }
  /** One hexagon button. on = highlighted. */
  const button = (x, X, Y, w, s, { on, size = 1 } = {}) => { const h = Math.round(w * .88 / 2) * 2; frame(x, X, Y, w, h, on ? { edge: '#ffc07a', dark: '#b5641a', fill: '#3a210ef0' } : {}); text(x, s, X + w / 2, Y + (h - 7 * size) / 2, on ? '#ffd9a8' : '#c9d2e2', { size, align: .5 }); };
  /** Map of the ships around you, with the place name below and the menu beside it: Fit, Lab, Missions, Settings, and at a station Trade and Garage. The border colour is the zone.
   * s = { place, zone: colour, docked, mouse: [x, y], dots: [[x, y, colour]], station: [x, y, r] }, distances from you, 1 = half the map's height. */
  function radar(x, R, Y, s, big) {
    const z = big ? 2 : 1, w = big ? 150 : 104, h = Math.round(w * .88 / 2) * 2, X = R - w, cx = X + w / 2, cy = Y + h / 2, k = h / 2 - 4, side = j => w / 2 - 4 - Math.abs(j) / 2, bw = big ? 100 : 54, bh = Math.round(bw * .88 / 2) * 2; frame(x, X, Y, w, h, { edge: s.zone, dark: s.zone, fill: '#07131ee8' });
    if (s.station) { const [a, b, r] = s.station.map(v => v * k); x.fillStyle = '#5d6676'; for (let j = -h / 2 + 3; j < h / 2 - 3; j++) { const q = r * r - (j - b) ** 2, L = Math.round(Math.max(a - Math.sqrt(q), -side(j))), E = Math.round(Math.min(a + Math.sqrt(q), side(j))); if (q > 0 && E > L) x.fillRect(cx + L, cy + j, E - L, 1); } }
    for (const [a, b, c] of [...s.dots, [0, 0, '#5fe0ff']]) { const px = Math.round(a * k), py = Math.round(b * k); if (Math.abs(py) > h / 2 - 6 || Math.abs(px) > side(py) - 2) continue; x.fillStyle = K; x.fillRect(cx + px - 2, cy + py - 2, 5, 5); x.fillStyle = c; x.fillRect(cx + px - 1, cy + py - 1, 3, 3); }
    const lw = width(s.place, z) + (big ? 39 : 24); banner(x, Math.round(Math.min(cx, R - lw / 2)), Y + h + 1, s.place, s.zone, big);
    const step = bw - bh / 4 + 2, keys = ['Fit', 'Lab', 'Missions', 'Settings', ...s.docked ? ['Trade', 'Garage'] : []].map((id, i) => { const a = { id, x: Math.round(X + w * .09 - bw - i * step), y: Y + (i % 2) * (bh / 2 + 1), w: bw, h: bh }; button(x, a.x, a.y, bw, ''); icon(x, id, a.x + bw / 2, a.y + bh / 2, z); return a; });
    const [mx, my] = s.mouse || [-1, -1], over = keys.find(a => mx >= a.x && mx < a.x + a.w && my >= a.y && my < a.y + a.h); if (over) banner(x, over.x + bw / 2, Y + bh * 1.5 + 4, over.id === 'Fit' ? 'Fit your ship' : over.id, '#c9d2e2', big);
    // the station lights up the side of the map it is on
    if (s.station && Math.hypot(s.station[0], s.station[1]) > s.station[2]) { const n = Math.round((Math.atan2(s.station[1], s.station[0]) * 180 / Math.PI + 450) / 60) % 6, T = 2 + z; x.fillStyle = '#d4f5ff';
      for (let j = 1; j < h - 1; j++) { const t = tip(j, h), up = j < h / 2; if (n === 0 ? j <= T : n === 3 && j >= h - 1 - T) x.fillRect(X + t + 1, Y + j, w - 2 * t - 2, 1); else if (n === (up ? 1 : 2)) x.fillRect(X + w - t - 1 - T, Y + j, T, 1); else if (n === (up ? 5 : 4)) x.fillRect(X + t + 1, Y + j, T, 1); } }
    return [...keys, { id: 'map', x: X, y: Y, w, h }];
  }
  /** Name, shield and HP above another ship. */
  function target(x, X, Y, t, big) { const z = big ? 2 : 1, h = 13 * z, w = 84 * z; X = Math.round(X - w / 2); Y = Math.round(Y - 2 * h - 10 * z); text(x, t.name, X + w / 2, Y, '#ffb0a8', { size: z, align: .5, rim: true }); bar(x, X, Y + 9 * z, w, h, 'shield', t.shield, t.maxShield, { size: z }); bar(x, X, Y + 9 * z + h - 1, w, h, 'hp', t.hp, t.maxHp, { size: z }); }
  /** Dots around the ship you focus. state: neutral = grey, angry = orange, attack = red (you are firing at it). */
  const FOCUS = { neutral: '#aab4c4', angry: '#ff9f3a', attack: '#ff4438' };
  function focus(x, X, Y, r, state) { const n = Math.round(r * .45 / 2) * 2; for (let i = 0; i < n; i++) { const a = i / n * 6.2832; x.fillStyle = FOCUS[state]; x.fillRect(Math.round(X + Math.cos(a) * r) - 1, Math.round(Y + Math.sin(a) * r) - 1, 2, 2); } }
  /** Everything fixed to the screen. W, H in art pixels. Returns the areas that catch clicks. */
  function screen(x, W, H, s, big) { const m = 8; status(x, m, m, s, big); return [...radar(x, W - m, m, s, big), { id: 'status', x: 0, y: 0, w: big ? 370 : 226, h: big ? 140 : 90 }]; }
  root.HUD = { pixel, text, width, hex, frame, card, bar, button, icon, wrap, stats, badge, toast, target, focus, screen };
})(typeof window !== 'undefined' ? window : globalThis);
