// Makes every sound of the game by code (no recordings, nothing to credit): node art/sound/sounds.js [name…]
// Writes game/Assets/_Game/Features/Sound/View/Resources/Sounds/*.wav and prints how loud and how dark each one is.
// The look of the sound (docs/design/14-sound.md): quiet, dull, soft starts, almost nothing above 1 kHz. When it plays: data/sounds.json.
const fs = require('fs'), path = require('path');
const OUT = path.join(__dirname, '../../game/Assets/_Game/Features/Sound/View/Resources/Sounds');
const TAU = Math.PI * 2;
let seed = 1;
const rnd = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };

// ---- parts
const make = (sr, s, sides = 1) => ({ sr, n: Math.round(sr * s), ch: Array.from({ length: sides }, () => new Float32Array(Math.round(sr * s))) });
/** Noise that rings near f: the higher q, the more it is a tone. rms 1. */
function ringing(n, sr, f, q) {
  const w = TAU * f / sr, al = Math.sin(w) / (2 * q), a0 = 1 + al, B = al / a0, A1 = -2 * Math.cos(w) / a0, A2 = (1 - al) / a0, o = new Float32Array(n);
  let x1 = 0, x2 = 0, y1 = 0, y2 = 0, u1 = 0, u2 = 0, v1 = 0, v2 = 0, e = 0;
  for (let i = -sr * 2; i < n; i++) {
    const x = rnd() * 2 - 1, y = B * (x - x2) - A1 * y1 - A2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y;
    const v = B * (y - u2) - A1 * v1 - A2 * v2; u2 = u1; u1 = y; v2 = v1; v1 = v;
    if (i >= 0) { o[i] = v; e += v * v; }
  }
  return scale(o, 1 / Math.sqrt(e / n));
}
/** Noise with everything above cut taken off (three times) and what is under low too. rms 1. */
function dark(n, sr, cut, low = 20) {
  const o = new Float32Array(n), k = 1 - Math.exp(-TAU * cut / sr), kl = 1 - Math.exp(-TAU * low / sr);
  let a = 0, b = 0, c = 0, d = 0, e = 0;
  for (let i = -sr; i < n; i++) { a += k * (rnd() * 2 - 1 - a); b += k * (a - b); c += k * (b - c); d += kl * (c - d); if (i >= 0) { o[i] = c - d; e += o[i] * o[i]; } }
  return scale(o, 1 / Math.sqrt(e / n));
}
const scale = (o, g) => { for (let i = 0; i < o.length; i++) o[i] *= g; return o; };
/** A soft start of up seconds, then falling to a third every fall seconds. */
const shape = (t, up, fall) => t < 0 ? 0 : t < up ? .5 - .5 * Math.cos(Math.PI * t / up) : Math.exp(-(t - up) / fall);
/** A struck body: tones [hz, volume, fall], all starting softly at the time at; slide: how far the pitch sinks (0.1 = 10%). */
function body(b, at, tones, up, slide = 0) {
  for (const [f, v, fall] of tones) { let p = rnd() * TAU; for (let i = 0; i < b.n; i++) { const t = i / b.sr - at; if (t < 0) continue; p += TAU * f * (1 - slide * (1 - Math.exp(-t / fall))) / b.sr; for (const c of b.ch) c[i] += Math.sin(p) * v * shape(t, up, fall); } }
}
/** Dull noise with the same kind of life. */
function puff(b, at, cut, v, up, fall, low = 40) { const o = dark(b.n, b.sr, cut, low); for (let i = 0; i < b.n; i++) { const g = v * shape(i / b.sr - at, up, fall); for (const c of b.ch) c[i] += o[i] * g; } }
/** Noise that swells and goes like a breath: from 0 up to its fullest at mid seconds and back to 0 at the end. */
function breath(b, f, q, v, mid) { const o = ringing(b.n, b.sr, f, q), end = b.n / b.sr; for (let i = 0; i < b.n; i++) { const t = i / b.sr, x = t < mid ? t / mid : 1 - (t - mid) / (end - mid), g = v * Math.sin(x * Math.PI / 2) ** 2; for (const c of b.ch) c[i] += o[i] * g; } }

// ---- the sounds: [seconds, level in dB (how loud an ear finds its loudest moment), how it is made]
const ONE = 24000;
const UP = 4;   // the files are this much louder, so the setting Loud has something to give (data/soundtuning.json levels)
/** Holds: a soft start of a seconds, h seconds full, r seconds to nothing. */
const held = (t, a, h, r) => t < a ? .5 - .5 * Math.cos(Math.PI * t / a) : t < a + h ? 1 : t < a + h + r ? .5 + .5 * Math.cos(Math.PI * (t - a - h) / r) : 0;
const each = (b, f) => { for (let i = 0; i < b.n; i++) { const v = f(i / b.sr, i); for (const c of b.ch) c[i] += v; } };
const SOUNDS = {
  // a laser burns a shield: a trembling electric hum as long as the beam (1 s), then it dies away
  hit_shield: [1.6, -31, b => { const o = ringing(b.n, b.sr, 262, 14), p = ringing(b.n, b.sr, 393, 18), d = dark(b.n, b.sr, 500, 120); each(b, (t, i) => (o[i] * .6 + p[i] * .28 + d[i] * .14 + Math.sin(TAU * 131 * t) * .3) * (1 - .35 * (.5 + .5 * Math.sin(TAU * 23 * t))) * held(t, .07, .93, .55)); }],
  // a laser burns the hull: metal that burns and crackles
  hit_hull: [1.6, -30, b => { const o = ringing(b.n, b.sr, 180, 1.1), d = dark(b.n, b.sr, 260, 40); let g = 0; each(b, (t, i) => { if (rnd() < 48 / b.sr) g = .45 + rnd() * .55; g *= Math.exp(-1 / (b.sr * .016)); return (o[i] * g * 1.1 + d[i] * .4) * held(t, .05, .95, .5); }); body(b, 0, [[68, .8, .2], [103, .4, .15]], .02, .1); }],
  // a ship breaks up: one deep boom that sinks and is over with the explosion you see (data/combat.json explosionSeconds, 2 s)
  blast: [2, -27, b => { puff(b, 0, 150, 1.2, .02, .42, 22); puff(b, .02, 420, .35, .02, .16); let p = 0; each(b, t => { p += TAU * (30 + 38 * Math.exp(-t / .25)) / b.sr; return Math.sin(p) * 1.1 * shape(t, .02, .4); }); for (const c of b.ch) for (let i = 0; i < b.n; i++) c[i] *= held(i / b.sr, .001, 1.1, .88); }],
  // ore or salvage is in, "Only the end" (the user's pick, 2026-12-30): one deep thud that sinks a little; the game plays it as the last pieces arrive (data/sounds.json lead)
  collect: [.85, -33, b => { [1.1, .385, .11].forEach((v, k) => { let p = rnd() * TAU; each(b, t => { p += TAU * 64 * (k + 1) * (1 + .35 * Math.exp(-t / .06)) / b.sr; return Math.sin(p) * v * shape(t, .009, .1 / (1 + k * .4)); }); }); puff(b, 0, 220, .3, .02, .02, 60); }],
  // the Bell of the Umbra rings: no ringing (the rule), a deep dull stroke that swings slowly and sinks like an engine that dies, gone when the engines wake (data/bell.json seconds, 3 s)
  bell: [3, -29, b => { puff(b, 0, 190, .8, .03, .22, 24); for (const [f, v, d] of [[58, 1, .9], [87, .5, 1.3], [139, .2, 1.7]]) for (const s of [-1, 1]) { let p = rnd() * TAU; each(b, t => { p += TAU * (f * (.78 + .22 * Math.exp(-t / .9)) + s * d) / b.sr; return Math.sin(p) * v * .5 * shape(t, .04, .95) * held(t, 0, 2, 1); }); } }],
  // a module snaps in: deep and short
  fit: [.8, -32, b => { body(b, 0, [[62, 1, .12], [104, .5, .09], [161, .18, .06]], .009, .08); puff(b, 0, 280, .35, .008, .04); }],
};
// what goes on and on: noise from end to end, so the game can fade its end into its start without a seam (SoundLoop)
const LOOPS = {
  // the engines: a low, airy push
  engine: [14, -36, b => { mix(b, ringing(b.n, b.sr, 73, 6), .8); mix(b, ringing(b.n, b.sr, 110, 8), .4); mix(b, ringing(b.n, b.sr, 183, 7), .16); mix(b, dark(b.n, b.sr, 260, 50), .35); }],
  // the lasers: one soft hum, on while a beam burns
  beam: [14, -36, b => { mix(b, ringing(b.n, b.sr, 165, 26), .7); mix(b, ringing(b.n, b.sr, 247, 30), .35); mix(b, ringing(b.n, b.sr, 330, 26), .16); mix(b, dark(b.n, b.sr, 420, 120), .16); }],
  // a heavy shot is coming (the red lane closes): deep air that is drawn in, two low tones in it a little apart; the game lets it swell for exactly as long as the lane takes
  lance: [10, -33, b => { mix(b, ringing(b.n, b.sr, 82, 9), .8); mix(b, ringing(b.n, b.sr, 87, 9), .6); mix(b, ringing(b.n, b.sr, 164, 7), .3); mix(b, dark(b.n, b.sr, 300, 60), .45); }],
  // the jump, "Deep choir" (the user's pick, 2026-12-22): a low chord, two voices a note; the game slides its pitch up and down
  jump: [18, -31, b => { for (const [k, v, d] of [[1, .6, 0], [1.5, .4, .3], [2, .25, -.2], [3, .09, .4]]) for (const s of [-1, 1]) { const w = TAU * (k * 73.5 + s * (.25 + d * .2)) / b.sr, p = rnd() * TAU; for (const c of b.ch) for (let i = 0; i < b.n; i++) c[i] += Math.sin(p + w * i) * v * .5; } mix(b, ringing(b.n, b.sr, 147, 12), .08); }],
};
const mix = (b, o, v) => { for (const c of b.ch) for (let i = 0; i < b.n; i++) c[i] += o[i] * v; };

/** The music, "Breathing hall" (the user's pick, 2027-01-01): the air of a very big empty hall whose own tones swell in a slow circle. No struck notes, no melody. It repeats exactly after 144 s; the slow swells fit into
 *  that 7, 11 and 16 times, so no stretch of it sounds like another. */
function breathingHall() {
  seed = 168;
  const sr = 8000, S = 144, n = sr * S, sin = Math.sin, hall = () => [new Float32Array(n), new Float32Array(n)], b = hall(), pulse = hall();
  const size = c => Math.sqrt(c.reduce((s, v) => s + v * v, 0) / n);
  // noise that rings near f, another one left and right, its end blended into its start; sway: [times in the loop, how much, where it starts]
  const air = (to, f, q, vol, sway, part = () => 1) => { const F = sr * 4; to.forEach((c, side) => { const o = ringing(n + F, sr, f, q); for (let i = 0; i < n; i++) { let v = o[i]; if (i < F) { const t = i / F * Math.PI / 2; v = v * sin(t) + o[n + i] * Math.cos(t); } c[i] += v * vol * (sway ? 1 - sway[1] * (.5 + .5 * sin(TAU * (sway[0] * i / n + sway[2]))) : 1) * part(i / sr, side); } }); };
  // a big soft room: how much of it, seconds to nothing, what the walls let back (Hz)
  const room = (to, wet, long, soft) => {
    const k = 1 - Math.exp(-TAU * soft / sr), dry = to.map(c => c.slice()), mid = dry[0].map((v, i) => (v + dry[1][i]) * .5), at0 = i => (i + n) % n;
    to.forEach((c, side) => {
      const sum = new Float32Array(n), pre = Math.round(sr * .03);
      for (const d0 of [.0797, .0871, .0983, .1069, .1187, .1301]) { const d = Math.round(sr * (d0 + side * .0023)), g = 10 ** (-3 * d0 / long), line = new Float32Array(d); let lp = 0, at = 0; for (let i = -sr * 12; i < n; i++) { const j = at0(i - pre), o = line[at]; lp += k * (o - lp); line[at] = mid[j] * .6 + dry[side][j] * .4 + lp * g; at = (at + 1) % d; if (i >= 0) sum[i] += o; } }
      for (const d0 of [.0127, .0051]) { const d = Math.round(sr * (d0 + side * .0007)), line = new Float32Array(d), out = new Float32Array(n); let at = 0; for (let i = -sr; i < n; i++) { const o = line[at], v = sum[at0(i)] + o * .6; line[at] = v; at = (at + 1) % d; if (i >= 0) out[i] = o - v * .6; } sum.set(out); }
      for (let i = 0; i < n; i++) c[i] = dry[side][i] * (1 - wet) + sum[i] * wet * .45;
    });
  };
  for (const [f, q, v, s] of [[55, 16, .5], [110, 22, .4], [164.8, 30, .24, [7, .5, .1]], [220, 34, .13, [11, .7, .6]], [329.6, 40, .05, [16, .9, .3]]]) air(b, f, q, v, s);
  room(b, .5, 7, 700);
  const circle = [110, 164.8, 220, 164.8], at = (t, f) => circle.reduce((m, g, j) => g === f ? Math.max(m, Math.exp(-(((t / .75 % 4 - j + 6) % 4 - 2) ** 2) * 5)) : m, 0);   // a step of the circle is .75 s
  [110, 164.8, 220].forEach((f, k) => air(pulse, f, 26, .5, null, (t, side) => at(t, f) * (side === k % 2 ? 1 : .6)));
  room(pulse, .55, 5, 700);
  const kb = .7 / size(b[0]), kp = .75 / size(pulse[0]);
  b.forEach((c, side) => { let m = 0; for (let i = 0; i < n; i++) { c[i] = c[i] * kb + pulse[side][i] * kp; m += c[i] / n; } for (let i = 0; i < n; i++) c[i] -= m; });
  return { sr, n, ch: b };
}

const aWeight = f => { const x = f * f; return x === 0 ? 0 : (148693636 * x * x / ((x + 424.36) * Math.sqrt((x + 11599.29) * (x + 544496.41)) * (x + 148693636))) * 1.2589; };
function fft(re, im) {
  const n = re.length;
  for (let i = 1, j = 0; i < n; i++) { let b = n >> 1; for (; j & b; b >>= 1) j ^= b; j ^= b; if (i < j) { [re[i], re[j]] = [re[j], re[i]]; [im[i], im[j]] = [im[j], im[i]]; } }
  for (let len = 2; len <= n; len <<= 1) for (let i = 0; i < n; i += len) for (let k = 0; k < len / 2; k++) { const w = -TAU * k / len, c = Math.cos(w), s = Math.sin(w), u = i + k, v = u + len / 2, x = re[v] * c - im[v] * s, y = re[v] * s + im[v] * c; re[v] = re[u] - x; im[v] = im[u] - y; re[u] += x; im[u] += y; }
}
function heard(b) {
  const size = b.sr === 12000 ? 1024 : 2048; let loud = 0, all = 0, high = 0;
  for (let at = -size / 2; at < b.n; at += size / 2) { const re = new Float64Array(size), im = new Float64Array(size); for (let i = 0; i < size; i++) re[i] = (b.ch[0][at + i] || 0) * (.5 - .5 * Math.cos(TAU * i / size)); fft(re, im); let e = 0; for (let k = 1; k < size / 2; k++) { const f = k * b.sr / size, p = (re[k] ** 2 + im[k] ** 2) * aWeight(f) ** 2; e += p; if (f > 1000) high += p; } all += e; loud = Math.max(loud, e); }
  return { db: 10 * Math.log10(loud * 2 / (size * size) / .375), high: high / all };
}
function save(name, b, db, ends = true, dir = OUT) {
  if (ends) for (const c of b.ch) for (let i = 0; i < 480; i++) c[b.n - 1 - i] *= i / 480;
  const g = 10 ** ((db - heard(b).db) / 20); let peak = 0;
  for (const c of b.ch) for (let i = 0; i < b.n; i++) { c[i] = Math.tanh(c[i] * g); peak = Math.max(peak, Math.abs(c[i])); }
  const k = b.ch.length, w = Buffer.alloc(44 + b.n * 2 * k);
  w.write('RIFF', 0); w.writeUInt32LE(36 + b.n * 2 * k, 4); w.write('WAVEfmt ', 8); w.writeUInt32LE(16, 16); w.writeUInt16LE(1, 20); w.writeUInt16LE(k, 22); w.writeUInt32LE(b.sr, 24); w.writeUInt32LE(b.sr * 2 * k, 28); w.writeUInt16LE(2 * k, 32); w.writeUInt16LE(16, 34); w.write('data', 36); w.writeUInt32LE(b.n * 2 * k, 40);
  for (let i = 0; i < b.n; i++) b.ch.forEach((c, j) => w.writeInt16LE(Math.round(c[i] * 32767), 44 + (i * k + j) * 2));
  fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(path.join(dir, name + '.wav'), w);
  const h = heard(b); let step = 0; for (let i = 1; i < b.n; i++) step = Math.max(step, Math.abs(b.ch[0][i] - b.ch[0][i - 1]));
  console.log(`${name.padEnd(9)} ${(b.n / b.sr).toFixed(2)} s  heard ${h.db.toFixed(1)} dB  peak ${peak.toFixed(2)}  above 1 kHz ${(h.high * 100).toFixed(1)}%  seam ${Math.abs(b.ch[0][0] - b.ch[0][b.n - 1]).toFixed(4)} (largest step ${step.toFixed(4)})  ${(w.length / 1024).toFixed(0)} KB`);
}

module.exports = { TAU, rnd, reseed: n => { seed = n; }, make, ringing, dark, scale, shape, body, puff, breath, mix, save };   // for trials of new sounds
if (require.main !== module) return;
const only = process.argv.slice(2), want = n => !only.length || only.includes(n);
for (const [n, [s, db, how]] of Object.entries(SOUNDS)) if (want(n)) { seed = 7 + n.length * 31 + n.charCodeAt(n.length - 1); const b = make(ONE, s); how(b); save(n, b, db + UP); }
for (const [n, [s, db, how]] of Object.entries(LOOPS)) if (want(n)) { seed = 5 + n.length; const b = make(12000, s); how(b); save(n, b, db + UP, false); }
if (want('music')) save('music', breathingHall(), -36 + UP, false);
