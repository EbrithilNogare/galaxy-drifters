/* PIXEL SHIPS — original top-down pixel art for the 11 ship classes, drawn by code.
 * Recipe: overlapping parts, each cut out by a black line; 6 shades per colour; light top edge, dark bottom edge;
 * visible machinery (tanks, pipes, turrets, nozzles). Only the LEFT half is drawn, then mirrored.
 * Every pixel stores a colour group + shade, so a ship can be repainted by swapping one colour.
 * Layers: grey base ship, then paint (main + accent colour), guns and engine fire. Guns and fire are never part of the base.
 * Groups: A main paint · B second paint · C P T shades of it · M metal · D dark metal · G glass · E glow · X nozzle rim (glows with fire) · Y lamps · L laser tip · K outline
 */
(function (root) {
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  /* ---------- colours: 6 shades, darks lean blue, lights lean warm ---------- */
  function ramp(hex) {
    const n = parseInt(hex.slice(1), 16), c = [n >> 16 & 255, n >> 8 & 255, n & 255], mix = (a, b, t) => a.map((v, i) => Math.round(v + (b[i] - v) * t));
    const hot = c[0] > c[2] + 25, dark = hot ? [58, 14, 34] : [16, 14, 38], warm = hot ? [255, 240, 190] : [232, 248, 255];
    return [mix(c, dark, .8), mix(c, dark, .58), mix(c, dark, .32), c, mix(c, warm, .34), mix(c, warm, .7)];
  }
  const COMMON = { M: '#858d98', D: '#4a4f5c', G: '#3fb8d8', E: '#46d8ff', Y: '#ffc23d', K: '#07070c' };

  class Ship {
    constructor(w, h) { this.w = w; this.h = h; this.c = w / 2; this.g = Array(w * h).fill(null); this.t = new Int8Array(w * h); this.flames = []; this.guns = []; }
    i(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? -1 : y * this.w + x; }
    set(x, y, g, t = 3) { const i = this.i(x, y); if (i >= 0) { this.g[i] = g; this.t[i] = clamp(t, 0, 5); } }
    has(x, y) { const i = this.i(x, y); return i >= 0 && this.g[i] !== null; }
    /** Make existing pixels lighter or darker. */
    tone(x, y, w, h, d, only) { for (let b = y; b < y + h; b++) for (let a = x; a < x + w; a++) { const i = this.i(a, b); if (i >= 0 && this.g[i] && this.g[i] !== 'K' && (!only || only.includes(this.g[i]))) this.t[i] = clamp(this.t[i] + d, 0, 5); } }
    fill(x, y, w, h, g, t) { for (let b = y; b < y + h; b++) for (let a = x; a < x + w; a++) if (this.has(a, b)) this.set(a, b, g, t); }

    /** Draw a polygon part. mode: plate | tube (round, vertical) | dome | flat. cut: black line around it. */
    part(pts, { g = 'A', t = 3, mode = 'plate', cut = true } = {}) {
      const inside = (x, y) => { let r = false; for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) { const [ax, ay] = pts[i], [bx, by] = pts[j]; if ((ay > y) !== (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) r = !r; } return r; };
      const xs = pts.map(p => p[0]), ys = pts.map(p => p[1]), x0 = Math.floor(Math.min(...xs)), x1 = Math.ceil(Math.max(...xs)), y0 = Math.floor(Math.min(...ys)), y1 = Math.ceil(Math.max(...ys));
      const m = new Set(), k = (x, y) => x + ',' + y;
      for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) if (inside(x + .5, y + .5)) m.add(k(x, y));
      if (cut) for (const s of m) { const [x, y] = s.split(',').map(Number); for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) if (!m.has(k(x + a, y + b)) && this.has(x + a, y + b)) this.set(x + a, y + b, 'K', 0); }
      for (let y = y0; y < y1; y++) {
        const row = []; for (let x = x0; x < x1; x++) if (m.has(k(x, y))) row.push(x);
        for (const x of row) {
          const u = row.length > 1 ? (x - row[0]) / (row[row.length - 1] - row[0]) : .5, top = !m.has(k(x, y - 1)), bot = !m.has(k(x, y + 1)), left = !m.has(k(x - 1, y)), right = !m.has(k(x + 1, y));
          let d = 0;
          if (mode === 'plate') d = top || left ? 1 : bot || right ? -1 : 0;
          if (mode === 'tube') { const e = Math.abs(u - .42); d = e < .14 ? 1 : e < .36 ? 0 : -1; if (top) d++; if (bot) d--; }
          if (mode === 'dome') { const v = (y - y0) / Math.max(1, y1 - y0 - 1), r = Math.hypot((u - .5) * 1.7, (v - .4) * 1.5); d = r < .3 ? 1 : r < .72 ? 0 : -1; if (top) d++; if (bot) d--; }
          this.set(x, y, g, t + d);
        }
      }
      return this;
    }
    /** Part across the centre line. Give the left half from top to bottom. */
    hull(pts, o) { return this.part([...pts, ...pts.slice().reverse().map(([x, y]) => [this.w - x, y])], o); }
    box(x, y, w, h, o = {}) { const r = o.round || 0; return this.part(r ? [[x + r, y], [x + w - r, y], [x + w, y + r], [x + w, y + h - r], [x + w - r, y + h], [x + r, y + h], [x, y + h - r], [x, y + r]] : [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], o); }
    mid(w, y, h, o) { return this.box(this.c - w / 2, y, w, h, o); }

    /* ---------- details ---------- */
    /** Split an area into plates of slightly different shade with fine seams. */
    plates(x, y, w, h, size, seed, only = 'A') {
      let s = seed * 7919 + 13; const rnd = () => (s = s * 16807 % 2147483647) / 2147483647;
      const cut = (a, b, c, d) => {
        if (c > size * 1.7 && (c >= d || d <= size * 1.7)) { const k = Math.round(c * (.35 + rnd() * .3)); cut(a, b, k, d); cut(a + k, b, c - k, d); return; }
        if (d > size * 1.7) { const k = Math.round(d * (.35 + rnd() * .3)); cut(a, b, c, k); cut(a, b + k, c, d - k); return; }
        const q = rnd(); if (q < .22) this.tone(a, b, c, d, -1, only); else if (q > .86) this.tone(a, b, c, d, 1, only);
        this.tone(a, b + d - 1, c, 1, -1, only); this.tone(a + c - 1, b, 1, d - 1, -1, only);
        if (q > .5 && q < .62 && c > 4 && d > 4) this.vent(a + 1, b + 1, c - 3, Math.min(4, d - 2), only);
      };
      cut(x, y, w, h); return this;
    }
    vent(x, y, w, h, only) { for (let b = y; b < y + h; b += 2) this.tone(x, b, w, 1, -2, only); return this; }
    lamps(x, y, n, dx, dy, g = 'Y', t = 4) { for (let i = 0; i < n; i++) if (this.has(x + i * dx, y + i * dy)) this.set(x + i * dx, y + i * dy, g, t); return this; }
    hazard(x, y, w, h) { for (let b = 0; b < h; b++) for (let a = 0; a < w; a++) this.set(x + a, y + b, (a + b) % 4 < 2 ? 'Y' : 'K', (a + b) % 4 < 2 ? 3 : 0); return this; }
    pipe(pts, g = 'M', t = 4) { // 2 px pipe along axis-aligned points
      for (let i = 1; i < pts.length; i++) { const [a, b] = pts[i - 1], [c, d] = pts[i]; this.box(Math.min(a, c), Math.min(b, d), Math.abs(c - a) + 2, Math.abs(d - b) + 2, { g, t, mode: 'flat' }); }
      for (let i = 1; i < pts.length; i++) { const [a, b] = pts[i - 1], [c, d] = pts[i]; if (a === c) this.tone(a + 1, Math.min(b, d) + 1, 1, Math.abs(d - b), -2, g); else this.tone(Math.min(a, c) + 1, b + 1, Math.abs(c - a), 1, -2, g); }
      return this;
    }
    tank(x, y, w, h, g = 'B') { this.box(x, y, w, h, { g, mode: 'tube', round: 2 }); this.fill(x, y + 3, w, 1, 'D', 2); this.fill(x, y + h - 4, w, 1, 'D', 2); return this; }
    crate(x, y, w, h, g = 'B', t = 3) { this.box(x, y, w, h, { g, t }); for (let a = x + 2; a < x + w - 1; a += 2) this.tone(a, y + 1, 1, h - 2, -1); return this; }
    /** Laser slot: an empty socket in the base sprite. x, y = top left; s = size (even); len = barrel length of its gun. */
    turret(x, y, s = 6, len = 4) {
      this.guns.push([x, y, s, len]); this.box(x, y, s, s, { g: 'D', t: 2, round: 1 });
      this.fill(x + 1, y + 1, s - 2, s - 2, 'K', 0); if (s > 6) this.fill(x + 2, y + 2, s - 4, s - 4, 'D', 1); this.fill(x + s / 2 - 1, y + s / 2 - 1, 2, 2, 'M', 2); return this;
    }
    /** The gun itself, drawn on a finished ship. */
    gun([x, y, s, len], kind) {
      if (kind === 'heavy') { const w = s >= 8 ? 4 : 2; this.box(x + s / 2 - w / 2, y - len, w, len + 2, { g: 'D', t: 4, mode: 'tube' }); this.fill(x + s / 2 - w / 2, y - len, w, 1, 'L', 4); this.box(x, y, s, s, { g: 'M', t: 2, mode: 'dome', round: 1 }); this.fill(x + s / 2 - 1, y + s / 2 - 1, 2, 2, 'L', 3); return this; }
      const bars = s >= 6 ? [x + 1, x + s - 2] : [x + s / 2 - 1, x + s / 2];
      if (s < 6) this.box(x + s / 2 - 1, y - len, 2, len + 2, { g: 'M', t: 4, mode: 'flat' }); else for (const b of bars) this.box(b, y - len, 1, len + 2, { g: 'M', t: 4, mode: 'flat' });
      for (const b of bars) this.set(b, y - len, 'L', 4);
      this.box(x, y, s, s, { g: 'M', t: 3, mode: 'dome', round: s > 6 ? 2 : 1 });
      this.fill(x + s / 2 - 1, y + s / 2 - 1, 2, 2, 'D', 1); return this;
    }
    glass(pts) { this.hull(pts, { g: 'G', t: 2, mode: 'plate' }); const x = Math.round(Math.min(...pts.map(p => p[0]))) + 1, y = Math.round(pts[0][1]) + 1; this.fill(x + 1, y, 2, 1, 'G', 5); this.fill(x, y + 1, 1, 2, 'G', 5); return this; }
    /** Engine nozzle, opening down. Flames are drawn later, outside the outline. */
    engine(x, y, w, h = 5) { this.part([[x + 1, y], [x + w - 1, y], [x + w, y + h], [x, y + h]], { g: 'D', t: 3, mode: 'tube' }); this.fill(x, y + 1, w, 1, 'M', 3); this.fill(x + 1, y + h - 1, w - 2, 1, 'X', 4); this.flames.push([x + 1, y + h, w - 2]); return this; }

    finish(after) {
      const { w, h } = this;
      for (let y = 0; y < h; y++) for (let x = 0; x < w / 2; x++) { const a = y * w + x, b = y * w + w - 1 - x; this.g[b] = this.g[a]; this.t[b] = this.t[a]; }
      for (const f of [...this.flames]) if (f[0] + f[2] / 2 < this.c - .5) this.flames.push([w - f[0] - f[2], f[1], f[2]]);
      for (const g of [...this.guns]) if (g[0] + g[2] / 2 < this.c - .5) this.guns.push([w - g[0] - g[2], g[1], g[2], g[3]]);
      if (after) after(this);
      return this.outline();
    }
    /** 1 px black line around everything. again: only around newly added parts. */
    outline(again) {
      const { w, h } = this, on = (x, y) => this.has(x, y) && !(again && this.g[y * w + x] === 'K');
      const add = []; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (!this.has(x, y) && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => on(x + a, y + b))) add.push([x, y]);
      for (const [x, y] of add) this.set(x, y, 'K', 0);
      return this;
    }
  }

  /* ---------- the fleet ---------- */
  const FLEET = {
    nano: { look: 'Patched-up service pod', size: [32, 42], draw(s) {
      s.engine(12, 34, 8, 4);
      s.box(8, 18, 4, 3, { g: 'D' }).box(8, 26, 4, 3, { g: 'D' }).tank(4, 14, 6, 18);
      s.hull([[16, 7], [12, 7], [10, 10], [9, 15], [9, 30], [11, 35], [16, 35]], { mode: 'dome' });
      s.tone(9, 22, 14, 1, -2); s.hull([[16, 25], [13, 25], [13, 32], [16, 32]], { g: 'M' }); s.vent(13, 27, 6, 4); s.turret(14, 6, 4, 4);
      s.glass([[16, 10], [13, 10], [11, 13], [11, 18], [13, 20], [16, 20]]);
    }, after(s) { s.box(21, 23, 3, 5, { g: 'B', t: 3 }); s.set(22, 24, 'L', 4); } },

    micro: { look: 'Tug with grabber arms', size: [40, 48], draw(s) {
      s.engine(15, 39, 10, 5);
      s.part([[4, 4], [7, 4], [7, 10], [9, 13], [9, 18], [4, 18], [2, 14], [2, 8]], { g: 'M' }).fill(4, 6, 2, 4, 'K', 0); // claw
      s.box(4, 15, 5, 10, { g: 'D', mode: 'tube' });
      s.box(4, 22, 9, 16, { g: 'A', t: 3, mode: 'tube', round: 2 }); s.fill(4, 26, 9, 2, 'B', 4); s.vent(5, 31, 7, 5);
      s.hull([[20, 6], [14, 6], [11, 10], [11, 35], [14, 40], [20, 40]], {}); s.tone(11, 34, 18, 1, -2);
      s.hull([[20, 6], [14, 6], [11, 10], [11, 18], [13, 20], [20, 20]], { g: 'B' });
      s.glass([[20, 9], [15, 9], [13, 12], [13, 15], [20, 15]]);
      s.mid(10, 22, 10, { g: 'D', t: 3, round: 2 }); s.turret(17, 24, 6, 6);
      s.hazard(14, 36, 6, 2);
    } },

    mili: { look: 'Gunboat with twin gun pods', size: [52, 52], draw(s) {
      s.engine(21, 43, 10, 5);
      s.part([[18, 18], [10, 21], [10, 34], [18, 38]], { g: 'D' }); s.pipe([[11, 24], [16, 24]]); s.pipe([[11, 31], [16, 31]]);
      s.part([[5, 8], [10, 8], [13, 13], [13, 36], [10, 41], [5, 41], [2, 36], [2, 13]], { mode: 'tube' }); s.fill(2, 13, 11, 2, 'B', 4); s.fill(2, 35, 11, 1, 'D', 1);
      s.turret(4, 20, 8, 7);
      s.box(5, 39, 5, 4, { g: 'D' });
      s.hull([[26, 4], [21, 4], [18, 9], [16, 20], [16, 36], [19, 44], [26, 44]], {});
      s.tone(16, 22, 20, 1, -2); s.part([[16, 24], [20, 24], [22, 28], [22, 36], [18, 40], [16, 36]], { t: 2 }); s.vent(18, 29, 3, 6);
      s.hull([[26, 4], [21, 4], [19, 8], [26, 8]], { g: 'B' });
      s.glass([[26, 11], [23, 11], [21, 14], [21, 19], [26, 21]]);
      s.mid(6, 25, 14, { g: 'M', mode: 'tube', round: 1 }); s.vent(23, 28, 6, 8);
    } },

    mids: { look: 'Racer between two engine booms', size: [60, 74], draw(s) {
      s.engine(5, 60, 6, 6).engine(12, 60, 6, 6);
      s.part([[5, 36], [1, 46], [1, 63], [5, 60]], { g: 'B' });
      s.box(17, 36, 8, 6, { g: 'D' }).box(17, 50, 8, 5, { g: 'D' }); s.pipe([[18, 45], [24, 45]], 'M');
      s.part([[10, 18], [13, 18], [18, 28], [18, 58], [15, 62], [6, 62], [4, 58], [4, 32]], {}); s.plates(5, 30, 13, 30, 7, 3);
      s.part([[10, 18], [13, 18], [16, 24], [8, 24]], { g: 'B' });
      s.turret(8, 34, 6, 5).turret(8, 47, 6, 5);
      s.hull([[30, 1], [28, 5], [25, 18], [23, 34], [23, 56], [26, 64], [30, 64]], {});
      s.hull([[30, 1], [28, 5], [26, 13], [30, 13]], { g: 'B' });
      s.glass([[30, 18], [28, 19], [26, 24], [26, 31], [30, 33]]);
      s.mid(6, 37, 20, { g: 'M', mode: 'tube' }); s.vent(27, 39, 6, 16); s.tone(23, 35, 4, 22, -1, 'A'); s.lamps(24, 38, 5, 0, 4, 'E', 4);
    } },

    midt: { look: 'Container hauler', size: [68, 82], draw(s) {
      s.engine(6, 70, 10, 6); s.box(10, 20, 8, 44, { g: 'D' });
      s.hull([[34, 18], [13, 18], [13, 66], [18, 72], [34, 72]], { g: 'M', t: 2 }); s.vent(20, 67, 14, 5);
      s.crate(15, 25, 18, 12, 'B').crate(15, 39, 18, 12, 'C').crate(15, 53, 18, 12, 'P');
      s.part([[6, 42], [12, 42], [15, 46], [15, 66], [12, 71], [6, 71], [3, 66], [3, 46]], { mode: 'tube' }); s.fill(3, 48, 12, 2, 'P', 4); s.hazard(5, 64, 8, 2);
      s.box(3, 16, 11, 16, { round: 2 }); s.turret(5, 21, 6, 5); s.turret(6, 54, 6, 4);
      s.hull([[34, 3], [25, 3], [19, 8], [16, 15], [16, 20], [20, 23], [34, 23]], {}); s.tone(16, 17, 36, 1, -2);
      s.glass([[34, 6], [26, 6], [22, 10], [22, 14], [34, 14]]); s.lamps(19, 19, 1, 0, 1); s.mid(8, 16, 5, { g: 'P' });
    }, after(s) { const re = (x, y, g) => { for (let b = y; b < y + 12; b++) for (let a = x; a < x + 18; a++) { const i = s.i(a, b); if ('BCP'.includes(s.g[i])) s.g[i] = g; } }; re(35, 25, 'P'); re(35, 39, 'B'); re(35, 53, 'C'); } },

    bigs: { look: 'Long-nosed interceptor', size: [80, 100], draw(s) {
      s.engine(10, 82, 7, 7).engine(18, 82, 7, 7).engine(32, 86, 7, 7);
      s.part([[32, 38], [14, 58], [8, 48], [4, 34], [2, 40], [2, 76], [12, 80], [32, 76]], {}); s.plates(3, 46, 29, 32, 8, 5);
      s.part([[4, 34], [2, 40], [2, 76], [6, 78], [6, 44]], { g: 'B' });
      s.part([[12, 56], [20, 52], [26, 58], [26, 80], [22, 84], [12, 84], [9, 80], [9, 60]], { g: 'D', t: 4, mode: 'tube' }); s.fill(9, 76, 17, 2, 'B', 3);
      s.turret(10, 60, 6, 5).turret(18, 60, 6, 5);
      s.hull([[40, 1], [38, 5], [34, 22], [31, 42], [29, 72], [32, 88], [40, 88]], {}); s.plates(29, 34, 11, 52, 8, 9);
      s.hull([[40, 1], [38, 5], [36, 14], [40, 14]], { g: 'B' }); s.part([[33, 46], [36, 48], [36, 80], [33, 84], [30, 74]], { g: 'B' });
      s.glass([[40, 18], [38, 19], [36, 25], [36, 33], [40, 35]]);
      s.mid(8, 56, 26, { g: 'M', t: 3, mode: 'tube' }); s.vent(36, 60, 8, 18);
      s.hull([[40, 37], [33, 38], [32, 49], [40, 50]], { g: 'D' }); s.turret(33, 41, 6, 6);
    } },

    bigt: { look: 'Armoured bulk freighter', size: [92, 110], draw(s) {
      s.engine(17, 94, 11, 7).engine(31, 94, 11, 7);
      s.box(3, 28, 14, 30, { round: 3 }).box(3, 62, 14, 28, { round: 3 }); s.plates(4, 30, 12, 26, 7, 2).plates(4, 64, 12, 24, 7, 4);
      s.hull([[46, 3], [32, 3], [19, 12], [13, 26], [13, 84], [20, 96], [46, 96]], {}); s.plates(13, 8, 33, 88, 10, 11);
      s.hull([[46, 26], [20, 26], [20, 88], [46, 88]], { g: 'D', t: 2 });
      for (const y of [28, 48, 68]) { s.box(22, y, 18, 18, { g: 'B', round: 1 }); for (let a = 24; a < 39; a += 3) s.tone(a, y + 2, 1, 14, -1); s.fill(29, y + 7, 4, 4, 'P', 4); }
      s.mid(8, 24, 66, { g: 'M', mode: 'tube' }); for (let y = 30; y < 88; y += 6) s.fill(42, y, 8, 1, 'D', 1);
      s.hull([[46, 6], [36, 6], [30, 11], [30, 20], [34, 24], [46, 24]], { g: 'P' }); s.glass([[46, 9], [37, 9], [33, 13], [33, 17], [46, 17]]);
      s.turret(6, 34, 8, 6).turret(6, 48, 8, 5).turret(6, 72, 8, 6); s.hazard(20, 90, 26, 2); s.lamps(15, 30, 10, 0, 5);
    } },

    max: { look: 'Carrier battleship', size: [116, 136], draw(s) {
      s.engine(32, 117, 12, 8).engine(46, 117, 11, 8);
      s.box(24, 52, 12, 12, { g: 'D' }).box(24, 74, 12, 12, { g: 'D' });
      s.part([[8, 36], [24, 36], [29, 42], [29, 92], [24, 98], [8, 98], [4, 92], [4, 42]], {}); s.plates(5, 38, 24, 58, 9, 21);
      s.box(8, 72, 17, 22, { g: 'K', t: 0 }); s.box(9, 73, 15, 20, { g: 'D', t: 1, mode: 'flat' }); s.lamps(10, 74, 7, 0, 3).lamps(22, 74, 7, 0, 3); s.fill(16, 75, 1, 16, 'D', 4);
      s.turret(7, 44, 8, 6).turret(18, 44, 8, 6).turret(7, 59, 8, 6).turret(18, 59, 8, 6);
      s.hull([[58, 3], [46, 3], [39, 10], [37, 32], [32, 38], [32, 104], [38, 119], [58, 119]], {}); s.plates(32, 6, 26, 112, 9, 8);
      s.hull([[58, 3], [46, 3], [42, 7], [42, 14], [58, 14]], { g: 'B' }); s.fill(48, 5, 10, 5, 'K', 0); s.fill(50, 7, 8, 1, 'E', 3);
      s.hull([[58, 22], [48, 22], [44, 28], [44, 76], [58, 76]], { g: 'A', t: 4 }); s.plates(44, 26, 14, 50, 8, 31); s.fill(45, 30, 1, 42, 'P', 3);
      s.hull([[58, 80], [48, 80], [40, 86], [40, 104], [46, 110], [58, 110]], { g: 'B', t: 3 });
      s.hull([[58, 84], [49, 84], [45, 88], [45, 101], [58, 101]], { t: 4 }); s.fill(46, 88, 12, 2, 'G', 4); s.lamps(47, 94, 4, 3, 0);
      s.turret(46, 58, 10, 9); s.vent(34, 62, 6, 12); s.vent(34, 88, 5, 12); s.lamps(38, 18, 5, 0, 4, 'E', 3);
    }, after(s) { s.box(63, 96, 4, 4, { g: 'M', mode: 'dome' }); s.fill(49, 97, 4, 1, 'D', 1); s.fill(49, 99, 4, 1, 'D', 1); } },

    maxs: { look: 'Needle ship with split blades', size: [96, 134], draw(s) {
      s.engine(7, 112, 7, 8).engine(15, 112, 7, 8).engine(33, 118, 7, 8).engine(41, 118, 7, 8);
      s.box(22, 66, 14, 6, { g: 'D' }).box(22, 92, 14, 8, { g: 'D' }); s.pipe([[22, 78], [34, 78]], 'M'); s.pipe([[22, 84], [34, 84]], 'M');
      s.part([[10, 20], [12, 20], [17, 44], [24, 62], [24, 108], [20, 114], [7, 114], [4, 108], [4, 54]], {}); s.plates(5, 46, 19, 66, 9, 5);
      s.part([[10, 20], [4, 54], [4, 108], [7, 112], [8, 56], [11, 30]], { g: 'B' });
      s.turret(12, 62, 8, 7).turret(12, 80, 8, 7); s.vent(12, 94, 8, 12);
      s.hull([[48, 1], [46, 6], [42, 30], [36, 54], [32, 80], [32, 108], [36, 120], [48, 120]], {}); s.plates(32, 34, 16, 84, 9, 14);
      s.hull([[48, 1], [46, 6], [44, 18], [48, 18]], { g: 'B' }); s.part([[38, 62], [41, 60], [41, 104], [38, 112], [35, 104], [35, 82]], { g: 'B', t: 2 });
      s.glass([[48, 24], [46, 25], [44, 32], [44, 40], [48, 42]]);
      s.mid(6, 80, 34, { g: 'E', t: 2, mode: 'tube' }); for (let y = 83; y < 112; y += 4) s.fill(45, y, 6, 1, 'K', 0);
      s.hull([[48, 45], [40, 46], [38, 74], [48, 76]], { g: 'D' }); s.turret(40, 51, 6, 5).turret(40, 64, 6, 5);
    } },

    maxf: { look: 'Four-armed war machine', size: [124, 118], draw(s) {
      s.engine(46, 102, 7, 7).engine(54, 102, 7, 7);
      s.part([[46, 34], [26, 30], [26, 44], [46, 50]], { g: 'D' }).part([[46, 62], [26, 74], [26, 88], [46, 82]], { g: 'D' }); s.pipe([[28, 36], [44, 36]]); s.pipe([[28, 80], [44, 80]]);
      s.part([[6, 2], [9, 2], [12, 14], [26, 14], [34, 22], [34, 44], [27, 50], [8, 50], [3, 44], [3, 16]], {}); s.plates(4, 16, 30, 34, 8, 6);
      s.part([[6, 2], [9, 2], [12, 14], [3, 22], [3, 14]], { g: 'B' }); s.part([[26, 4], [29, 4], [33, 20], [26, 15]], { g: 'B' });
      s.part([[8, 64], [27, 64], [34, 70], [34, 92], [26, 100], [12, 100], [7, 114], [4, 114], [3, 98], [3, 70]], {}); s.plates(4, 66, 30, 32, 8, 7); s.part([[3, 96], [12, 100], [7, 114], [4, 114]], { g: 'B' });
      for (const y of [22, 36, 71, 85]) s.turret(8, y, 9, 6), s.turret(21, y, 9, 6);
      s.hull([[62, 12], [56, 6], [54, 18], [46, 28], [42, 44], [42, 78], [48, 96], [54, 104], [62, 104]], {}); s.plates(42, 24, 20, 80, 8, 19);
      s.part([[56, 6], [54, 18], [50, 24], [51, 12]], { g: 'B' }); s.part([[47, 34], [51, 30], [51, 56], [55, 62], [55, 90], [51, 92], [50, 66], [46, 58]], { g: 'B', t: 3 });
      s.glass([[62, 22], [58, 24], [56, 30], [58, 38], [62, 40]]);
      s.mid(12, 48, 14, { g: 'D', round: 3 }); s.mid(8, 50, 10, { g: 'E', t: 3, mode: 'dome', round: 2 }); s.vent(57, 70, 10, 22);
    } },

    maxt: { look: 'Deep-space cargo train', size: [112, 156], draw(s) {
      s.engine(8, 136, 12, 8).engine(28, 140, 12, 8).engine(43, 140, 12, 8);
      s.hull([[56, 28], [22, 28], [22, 130], [28, 142], [56, 142]], { g: 'M', t: 2 });
      for (const [k, y] of [34, 56, 78, 100].entries()) { s.box(17, y + 7, 8, 5, { g: 'D' }); s.crate(25, y, 13, 19, 'BCPT'[k]); s.crate(40, y, 11, 19, 'PTBC'[k]); }
      s.mid(8, 26, 98, { g: 'D', t: 3, mode: 'tube' }); for (let y = 32; y < 122; y += 5) s.fill(52, y, 8, 1, 'Y', 2);
      s.box(4, 34, 15, 36, { round: 3 }).part([[7, 82], [16, 82], [20, 88], [20, 130], [16, 138], [7, 138], [3, 130], [3, 88]], { mode: 'tube' }); s.plates(5, 36, 13, 32, 7, 3);
      s.fill(3, 90, 17, 2, 'P', 4); s.hazard(6, 130, 11, 3); s.turret(7, 42, 8, 6).turret(7, 56, 8, 6).turret(7, 98, 8, 6).turret(7, 114, 8, 6);
      s.hull([[56, 122], [34, 122], [28, 128], [28, 138], [34, 142], [56, 142]], {}); s.plates(28, 124, 28, 17, 8, 5);
      s.hull([[56, 3], [42, 3], [32, 9], [26, 20], [26, 28], [32, 33], [56, 33]], {}); s.plates(26, 10, 30, 22, 8, 12);
      s.hull([[56, 6], [45, 6], [38, 11], [38, 20], [42, 24], [56, 24]], { g: 'P' }); s.glass([[56, 9], [46, 9], [41, 13], [41, 17], [56, 17]]); s.lamps(30, 26, 3, 3, 0);
    } },
  };

  const GREY = { main: '#8b94a0', accent: '#b9c0c9' };
  const blend = (a, b, t) => '#' + [1, 3, 5].map(i => Math.round(parseInt(a.slice(i, i + 2), 16) * (1 - t) + parseInt(b.slice(i, i + 2), 16) * t).toString(16).padStart(2, '0')).join('');
  /** Colour groups for a paint job { main, accent }. Both default to grey. */
  function palette({ main = GREY.main, accent = GREY.accent } = {}, thrust = 0) {
    const p = { ...COMMON, A: main, B: accent, C: blend(accent, '#20242e', .3), P: blend(accent, '#eef1f4', .45), T: blend(accent, GREY.main, .5), L: '#ff5148', X: thrust ? COMMON.E : '#4a4f5c' };
    return Object.fromEntries(Object.entries(p).map(([k, v]) => [k, k === 'K' ? Array(6).fill([7, 7, 12]) : ramp(v)]));
  }
  function paintInto(s, p, H = s.h) {
    const out = new Uint8ClampedArray(s.w * H * 4);
    for (let i = 0; i < s.g.length; i++) if (s.g[i]) out.set([...p[s.g[i]][s.t[i]], 255], i * 4);
    return out;
  }
  const PAD = 10; // room below the ship for fire
  /** Ship from outside. guns: per laser slot false, or the laser id ('laser', 'heavy'). thrust: 0 (no fire) to 1. phase moves the fire. */
  function pixels(id, { main, accent, guns = [], thrust = 0, phase = 0 } = {}) {
    const f = FLEET[id], s = new Ship(...f.size); f.draw(s); s.finish(f.after);
    s.guns.forEach((g, i) => guns[i] && s.gun(g, guns[i])); s.outline(true);
    const p = palette({ main, accent }, thrust), H = s.h + PAD, out = paintInto(s, p, H);
    if (thrust) for (const [x, y, w] of s.flames) {
      const L = Math.max(1, Math.min(PAD, Math.round((w * .9 + 2) * thrust) + (phase + x) % 2));
      for (let b = 1; b <= L; b++) { const c = Math.floor(b / L * w / 2); for (let a = c; a < w - c; a++) { const i = ((y + b) * s.w + x + a) * 4; if (y + b < H && !out[i + 3]) out.set([...p.E[b < L * .35 ? 5 : b < L * .7 ? 4 : 3], b < L * .7 ? 255 : 170], i); } }
    }
    return { w: s.w, h: H, data: out, guns: s.guns };
  }
  /** One gun on its own, pointing up, its turning point in the middle. slot = an entry of pixels().guns. Use it on a ship drawn without guns. */
  function gun([, , size, len], kind) { const N = size + 2 * len + 4, s = new Ship(N, N), k = (N - size) / 2; s.gun([k, k, size, len], kind); s.outline(); return { w: N, h: N, data: paintInto(s, palette()) }; }
  root.SPRITES = { FLEET, Ship, GREY, ramp, palette, paintInto, pixels, gun };
})(typeof window !== 'undefined' ? window : globalThis);
