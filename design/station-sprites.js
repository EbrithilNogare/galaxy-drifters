/* STATIONS — four round white stations, 1568 px across (10 times the longest ship), docks in the outer ring.
 * Same pixel size as the ships. Drawn by code: rings of plates, plus parts placed around the centre. Light from the top left.
 * Needs ship-sprites.js. SPRITES.station(id) → { w, h, data } (RGBA), SPRITES.docks(id) → [{ x, y, a, w, d }]: middle of each dock from the station's centre, direction out, width, depth. */
(function (root) {
  const N = 1568, C = N / 2, TAU = Math.PI * 2, LX = -.6, LY = -.8;
  const rgb = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), list = s => s.split(' ').map(h => rgb('#' + h));
  // 8 shades per material, dark to light
  const SHADES = {
    W: list('171a26 3d4354 737b8d 9ca5b5 bec6d1 d9dfe6 ecf0f4 ffffff'), // white hull
    D: list('0b0c13 1a1d28 2a2e3c 3c4252 535b6d 727b8e 98a1b2 c5ccd8'), // machinery
    G: list('071523 0d2a42 15476a 1f6c96 3095c0 5cc0e0 a0e4f5 e8fcff'), // glass
    Y: list('3a1c10 6a3512 a05a18 d08a22 ffc23d ffd873 ffeaa8 fff8e0'), // lamps and markings
    E: list('06281f 0b4a38 12735a 1fa580 35d6a6 70eac4 acf6de e6fff6'), // green entry lights
  };
  const accent = hex => { const c = rgb(hex), mix = (b, t) => c.map((v, i) => Math.round(v + (b[i] - v) * t)), d = [16, 14, 38], l = [240, 248, 255]; return [mix(d, .85), mix(d, .65), mix(d, .45), mix(d, .22), c, mix(l, .25), mix(l, .5), mix(l, .8)]; };
  const ID = { W: 1, D: 2, G: 3, Y: 4, E: 5, A: 6, K: 7 };
  let R, T; // distance and angle of every pixel, shared by all stations
  const polar = () => { if (R) return; R = new Float32Array(N * N); T = new Float32Array(N * N); for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) { const a = x + .5 - C, b = y + .5 - C; R[i] = Math.hypot(a, b); T[i] = (Math.atan2(b, a) + TAU) % TAU; } };
  const hash = (a, b, c) => { let h = (Math.imul(a, 374761393) + Math.imul(b, 668265263) + Math.imul(c, 1274126177)) | 0; h = Math.imul(h ^ h >>> 13, 1103515245); return ((h ^ h >>> 16) >>> 0) / 4294967296; };

  class Station {
    constructor() { polar(); this.m = new Uint8Array(N * N); this.t = new Int8Array(N * N); this.docks = []; }
    /** Ring of plates from r0 to r1. rows = plate depth, len = plate length, slope = how much it bulges, high = height (casts a shadow). */
    ring(r0, r1, { g = 'W', t = 5, rows = 34, len = 46, slope = 0, seed = 1, high = 0, vary = 1 } = {}) {
      const { m, t: tt } = this, id = ID[g], nr = Math.max(1, Math.round((r1 - r0) / rows)), dr = (r1 - r0) / nr, r0s = Math.max(0, r0);
      if (high) for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) if (m[i] && R[i] > r0s - high - 2 && R[i] < r1 + high + 2) { const q = Math.hypot(x + .5 - C + LX * high, y + .5 - C + LY * high); if (q >= r0s && q < r1) tt[i] -= 2; }
      for (let i = 0; i < N * N; i++) { const r = R[i]; if (r < r0s || r >= r1) continue;
        const a = T[i], k = Math.min(nr - 1, (r - r0s) / dr | 0), rm = r0s + (k + .5) * dr, n = Math.max(6, Math.round(TAU * rm / len / 4) * 4), f = (a / TAU * n + (k % 2) * .5) % n, c = f | 0, u = (f - c) * TAU * r / n, L = TAU * r / n, v = r - r0s - k * dr;
        const am = (c + .5 - (k % 2) * .5) / n * TAU, lit = Math.cos(am) * LX + Math.sin(am) * LY, here = Math.cos(a) * LX + Math.sin(a) * LY, h = hash(k, c % (n / 4), seed);
        let s = t + Math.round(slope * lit * (nr > 1 ? (k / (nr - 1)) * 2 - 1 : 1)); if (vary) s += h < .2 ? -1 : h > .9 ? 1 : 0;
        if (u < 1 || v < 1) s -= 1;                                             // seams
        if (vary && h > .42 && h < .5 && u > 8 && u < L - 8 && v > 7 && v < dr - 7) s -= (v | 0) % 4 < 2 ? 2 : 0; // vents
        else if (vary && h > .5 && h < .56 && u > 9 && u < L - 9 && v > 9 && v < dr - 9) s -= 1;                   // hatches
        const e1 = r1 - r, e0 = r - r0s; if (e1 < 4) s += here > .25 ? 1 : here < -.25 ? -2 : 0; if (r0s && e0 < 4) s += here < -.25 ? 1 : here > .25 ? -2 : 0;
        const edge = e1 < 1.5 || (r0s && e0 < 1.5); m[i] = edge ? ID.K : id; tt[i] = edge ? 0 : Math.max(1, Math.min(7, s)); }
      return this;
    }
    /** Part given as [across, distance from the centre], turned to angle a. g = null cuts a hole. */
    part(a, pts, { g = 'W', t = 5, line = true, high = 0 } = {}) {
      const ca = Math.cos(a), sa = Math.sin(a), P = pts.map(([u, v]) => [C + ca * v - sa * u, C + sa * v + ca * u]), xs = P.map(p => p[0]), ys = P.map(p => p[1]);
      const x0 = Math.floor(Math.min(...xs)) - 2, y0 = Math.floor(Math.min(...ys)) - 2, w = Math.ceil(Math.max(...xs)) + 3 - x0, h = Math.ceil(Math.max(...ys)) + 3 - y0, M = new Uint8Array(w * h);
      for (let y = 0; y < h; y++) { const Y = y + y0 + .5, X = []; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const [ax, ay] = P[i], [bx, by] = P[j]; if ((ay > Y) !== (by > Y)) X.push((bx - ax) * (Y - ay) / (by - ay) + ax); } X.sort((p, q) => p - q);
        for (let i = 0; i + 1 < X.length; i += 2) for (let x = Math.ceil(X[i] - .5); x + .5 < X[i + 1]; x++) M[y * w + x - x0] = 1; }
      const each = fn => { for (let y = 2; y < h - 2; y++) for (let x = 2; x < w - 2; x++) { const k = y * w + x, X = x + x0, Y = y + y0; if (M[k] && X >= 0 && Y >= 0 && X < N && Y < N) fn(k, Y * N + X, X, Y); } };
      if (high) { const sx = Math.round(-LX * high), sy = Math.round(-LY * high); each((k, i, X, Y) => { const j = (Y + sy) * N + X + sx; if (X + sx < N && Y + sy < N && this.m[j] && !M[k + sy * w + sx]) this.t[j] = Math.max(1, this.t[j] - 2); }); }
      each((k, i) => { if (!g) { this.m[i] = 0; return; }
        if (line && !(M[k - 1] && M[k + 1] && M[k - w] && M[k + w])) { this.m[i] = ID.K; this.t[i] = 0; return; }
        let s = t; if (line) s += !M[k - 2] || !M[k - 2 * w] ? 1 : !M[k + 2] || !M[k + 2 * w] ? -2 : 0; this.m[i] = ID[g]; this.t[i] = Math.max(0, Math.min(7, s)); });
      return this;
    }
    box(a, u, v, w, d, o) { return this.part(a, [[u - w / 2, v], [u + w / 2, v], [u + w / 2, v + d], [u - w / 2, v + d]], o); }
    round(a, u, v, r, o) { return this.part(a, Array.from({ length: 28 }, (_, i) => [u + Math.cos(i / 28 * TAU) * r, v + Math.sin(i / 28 * TAU) * r]), o); }
    mark(a, u, v, w, d, g, t) { return this.box(a, u, v, w, d, { g, t, line: false }); }
    /** Do something n times around the centre. */
    around(n, fn, off = 0) { for (let i = 0; i < n; i++) fn((i + off) / n * TAU, i); return this; }

    /** Dock: a deck cut into the rim, open to space. w wide, d deep, r = rim. */
    dock(a, r, w, d) {
      const v = r - d; this.docks.push([a, r, w, d]);
      this.part(a, [[-w / 2 - 14, r - 1], [-w / 2 - 14, v + 6], [-w / 2 + 4, v - 14], [w / 2 - 4, v - 14], [w / 2 + 14, v + 6], [w / 2 + 14, r - 1]], { t: 6, high: 7 });
      this.part(a, [[-w / 2, r + 4], [-w / 2, v + 12], [-w / 2 + 12, v], [w / 2 - 12, v], [w / 2, v + 12], [w / 2, r + 4]], { g: 'D', t: 2 });
      for (let y = v + 22; y < r - 12; y += 26) this.mark(a, 0, y, w - 8, 1, 'D', 1);
      for (const s of [-1, 1]) { this.mark(a, s * (w / 2 - 7), v + 16, 2, d - 20, 'Y', 3); for (let y = v + 24; y < r - 6; y += 22) this.mark(a, s * (w / 2 - 12), y, 3, 3, 'E', 5); this.box(a, s * (w / 2 + 7), r - 20, 10, 14, { g: 'A', t: 4 }); this.box(a, s * (w / 2 - 6), v + d * .42, 12, 16, { g: 'D', t: 5 }); }
      for (let y = v + 34; y < r - 8; y += 18) this.mark(a, 0, y, 3, 9, 'Y', 4);
      this.box(a, 0, v - 2, w * .42, 12, { g: 'D', t: 5 }); this.mark(a, 0, v + 2, w * .42 - 8, 4, 'G', 5);
      return this;
    }
    windows(a, v, n, gap = 9, w = 5, d = 4, g = 'G', t = 5) { for (let i = 0; i < n; i++) this.mark(a, (i - (n - 1) / 2) * gap, v, w, d, g, t); return this; }
    /** A straight corridor from r0 to r1. */
    arm(a, r0, r1, w) {
      this.box(a, 0, r0, w, r1 - r0, { t: 4, high: 0 });
      for (let v = r0 + 4, i = 0; v < r1 - 20; v += 34, i++) { this.box(a, 0, v, w - 12, 31, { t: i % 3 === 1 ? 4 : 5 }); for (const s of [-1, 1]) this.windows(a + 0, v + 13, 0).mark(a, s * (w / 2 - 12), v + 10, 4, 11, 'G', 5); }
      this.box(a, 0, r0, w * .28, r1 - r0, { g: 'D', t: 4 }); for (let v = r0 + 10; v < r1 - 6; v += 17) this.mark(a, 0, v, w * .28 - 6, 2, 'D', 6);
      return this;
    }
    tank(a, u, v, r, g = 'W') { this.round(a, u, v, r, { g, t: 4, high: 6 }); return this.round(a, u, v, r * .62, { g, t: 6 }).round(a, u, v, r * .22, { g: 'D', t: 4 }); }
    dish(a, u, v, r) { return this.round(a, u, v, r, { g: 'D', t: 5, high: 8 }).round(a, u, v, r - 4, { t: 5 }).round(a, u, v, r * .45, { t: 4 }).round(a, u, v, 4, { g: 'A', t: 5 }); }
    house(a, u, v, w, d, t = 6) { this.box(a, u, v, w, d, { t, high: 8 }); this.box(a, u, v + d * .3, w * .55, d * .4, { g: 'D', t: 4 }); for (let i = 0; i < 3; i++) this.mark(a, u, v + d * .3 + 4 + i * 5, w * .55 - 8, 2, 'D', 2); return this; }
    /** Glass roof with white ribs. */
    dome(r, n = 12) {
      this.ring(0, r + 12, { t: 5, rows: 60, len: 60, vary: 0, high: 14 }).ring(0, r, { g: 'G', t: 3, rows: r / 4, len: r / 3.4, slope: 2, vary: 0 });
      this.around(n, a => this.box(a, 0, r * .26, 6, r * .74, { t: 5 })); this.ring(r * .6, r * .6 + 9, { t: 5, vary: 0, rows: 9, len: 400 }); return this.ring(0, r * .28, { t: 6, rows: 30, len: 40, slope: 1, high: 6 }).ring(0, r * .12, { g: 'A', t: 4, vary: 0, rows: 90, len: 900 });
    }

    done(color) {
      const { m, t } = this, data = new Uint8ClampedArray(N * N * 4), px = new Uint32Array(data.buffer), S = [null, SHADES.W, SHADES.D, SHADES.G, SHADES.Y, SHADES.E, accent(color)], tab = new Uint32Array(64);
      S.forEach((s, k) => s && s.forEach((c, j) => { tab[k * 8 + j] = (255 << 24 | c[2] << 16 | c[1] << 8 | c[0]) >>> 0; })); tab.fill((255 << 24 | 12 << 16 | 7 << 8 | 7) >>> 0, 56);
      for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) if (m[i] && R[i] < B) px[i] = R[i] > B - 1.5 || !x || !y || x === N - 1 || y === N - 1 || !m[i - 1] || !m[i + 1] || !m[i - N] || !m[i + N] ? tab[56] : tab[m[i] * 8 + Math.max(0, t[i])];
      return { w: N, h: N, data };
    }
  }

  const B = C - 4; // rim
  const DESIGNS = {
    // open wheel: docks in the ring, six corridors, round hub
    wheel: ['#3b82d6', s => {
      s.ring(540, B, { slope: 1, rows: 40, seed: 3 }).ring(540, 566, { g: 'D', t: 4, rows: 26, len: 30 });
      s.around(12, a => s.dock(a, B, 150, 176), .5);
      s.around(12, a => { s.house(a, 0, 690, 40, 46).house(a, 0, 640, 30, 30, 5); s.windows(a, 752, 4, 11, 6, 6); });
      s.around(6, a => s.arm(a, 190, 548, 74)); s.around(6, a => s.box(a, 0, 530, 124, 62, { t: 6, high: 8 }).windows(a, 572, 9, 11, 6, 6).mark(a, 0, 544, 96, 8, 'A', 4));
      s.ring(0, 236, { slope: 1, rows: 34, high: 0, seed: 8 }).ring(206, 214, { g: 'A', t: 4, vary: 0, rows: 8, len: 60 });
      s.around(6, a => s.tank(a, 0, 182, 17), .5); s.dome(138);
    }],
    // solid disc in steps, big glass dome in the middle
    disc: ['#e8862e', s => {
      s.ring(0, B, { slope: 1, rows: 38, seed: 5 }); s.around(16, a => s.dock(a, B, 138, 170));
      s.around(16, a => s.windows(a, 748, 3, 11, 6, 6).tank(a, 0, 718, 13), .5);
      s.ring(0, 566, { slope: 1, rows: 36, seed: 2, high: 18, t: 6 }).ring(530, 540, { g: 'A', t: 4, vary: 0, rows: 10, len: 80 });
      s.around(16, a => s.windows(a, 548, 9, 14, 8, 7), .5); s.around(8, a => s.house(a, 0, 430, 96, 66).house(a, -90, 446, 44, 40, 5).house(a, 90, 446, 44, 40, 5)); s.around(8, a => s.dish(a, 0, 470, 27), .5);
      s.ring(0, 390, { g: 'D', t: 4, rows: 30, len: 34 }).ring(0, 366, { slope: 1, rows: 40, seed: 6, high: 16 }); s.around(24, a => s.mark(a, 0, 376, 14, 6, 'Y', 5)); s.around(12, a => s.tank(a, 0, 316, 19), .5); s.dome(250, 16);
    }],
    // two rings, one inside the other
    rings: ['#2fae88', s => {
      s.ring(574, B, { slope: 1, rows: 36, seed: 9 }); s.around(20, a => s.dock(a, B, 130, 168)); s.around(20, a => s.windows(a, 750, 2, 11, 6, 6).mark(a, 0, 700, 16, 34, 'A', 4), .5);
      s.around(10, a => s.arm(a, 490, 590, 64), .5); s.ring(330, 500, { slope: 2, rows: 28, seed: 4 });
      s.ring(404, 428, { g: 'G', t: 4, rows: 24, len: 26, vary: 0 }); s.around(20, a => s.box(a, 0, 400, 12, 32, { t: 6 })); s.around(10, a => s.house(a, 0, 446, 60, 34)); s.around(10, a => s.tank(a, -20, 366, 14).tank(a, 20, 366, 14), .5);
      s.around(5, a => s.arm(a, 130, 340, 56), .25); s.ring(0, 176, { slope: 1, rows: 30, seed: 7 }).ring(150, 157, { g: 'A', t: 4, vary: 0, rows: 7, len: 60 }); s.dome(104, 10);
    }],
    // docks are open gaps between piers
    piers: ['#d24a4a', s => {
      s.ring(0, B, { slope: 1, rows: 38, seed: 11 });
      s.around(12, a => { const w = 138, d = 186; s.docks.push([a, B, w, d]); s.part(a, [[-w / 2 - 12, B + 9], [-w / 2 - 12, B - d], [-w / 2 + 14, B - d - 22], [w / 2 - 14, B - d - 22], [w / 2 + 12, B - d], [w / 2 + 12, B + 9]], { g: 'D', t: 4 }).part(a, [[-w / 2, B + 12], [-w / 2, B - d + 4], [-w / 2 + 14, B - d - 10], [w / 2 - 14, B - d - 10], [w / 2, B - d + 4], [w / 2, B + 12]], { g: null });
        for (const q of [-1, 1]) for (let v = B - d + 18; v < B - 10; v += 24) s.mark(a, q * (w / 2 + 6), v, 4, 6, 'E', 5); s.box(a, 0, B - d - 20, 46, 30, { t: 6 }).mark(a, 0, B - d + 2, 30, 5, 'Y', 4); });
      s.around(12, a => s.house(a, 0, 640, 70, 50).tank(a, -70, 690, 16).tank(a, 70, 690, 16).windows(a, 726, 9, 12, 7, 6).mark(a, 0, 748, 110, 8, 'A', 4), .5);
      s.ring(0, 540, { slope: 1, rows: 36, seed: 12, high: 16, t: 6 }).ring(420, 470, { g: 'D', t: 3, rows: 25, len: 40 }); s.around(36, a => s.mark(a, 0, 442, 16, 5, 'Y', 5)); s.around(9, a => s.box(a, 0, 408, 70, 74, { t: 6, high: 6 }).windows(a, 440, 5, 11, 6, 8)); s.around(9, a => s.dish(a, 0, 504, 22), .5);
      s.around(9, a => s.house(a, 0, 300, 72, 74), .5); s.around(9, a => s.tank(a, 0, 350, 22)); s.ring(0, 262, { slope: 1, rows: 34, seed: 13, high: 12 }).ring(238, 246, { g: 'A', t: 4, vary: 0, rows: 8, len: 60 }); s.dome(176, 9);
    }],
  };
  const made = {}, make = id => { if (!made[id]) { const [color, draw] = DESIGNS[id], s = new Station(); draw(s); made[id] = { p: s.done(color), docks: s.docks.map(([a, r, w, d]) => ({ x: Math.cos(a) * (r - d / 2), y: Math.sin(a) * (r - d / 2), a, w, d })) }; } return made[id]; };
  Object.assign(root.SPRITES, { station: id => make(id).p, docks: id => make(id).docks });
})(typeof window !== 'undefined' ? window : globalThis);
