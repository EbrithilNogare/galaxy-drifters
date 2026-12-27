/* Check topic: every model's UV map fits its material (docs/design/06-art-style.md -> The material pictures; made by art/edges.py lay).
   A picture of data/light.json -> paint.pictures may only lie on a face as it is painted: no stretching (a unit of the picture is a unit of
   the model, 25% either way for a picture with lines, 2% for grain), its lines square to each other, and on a solar panel square to every edge of
   a rectangle that holds whole cells. Plates never lie on a face whose edges run other ways (a round hub). Only plates may leave a face without
   a picture, and the thin sides of a solar panel (u far below zero). Reads the .glb files themselves, so it finds a model exported without the step. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad } = require('./ctx');
const MODELS = path.join(root, 'game', 'Assets', '_Game', 'Art', 'Models');
const SIZE = { 5121: 1, 5123: 2, 5125: 4, 5126: 4 }, WIDTH = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 };

function files(dir) { return fs.readdirSync(dir, { withFileTypes: true }).flatMap(e => e.isDirectory() ? files(path.join(dir, e.name)) : e.name.endsWith('.glb') ? [path.join(dir, e.name)] : []); }

function open(file) {
  const b = fs.readFileSync(file), n = b.readUInt32LE(12), json = JSON.parse(b.toString('utf8', 20, 20 + n)), at = 28 + n;
  return { json, read(i) {
    const a = json.accessors[i], v = json.bufferViews[a.bufferView], w = WIDTH[a.type], from = at + (v.byteOffset || 0) + (a.byteOffset || 0), step = SIZE[a.componentType], out = new Float64Array(a.count * w);
    for (let k = 0; k < out.length; k++) { const p = from + k * step; out[k] = a.componentType === 5126 ? b.readFloatLE(p) : a.componentType === 5125 ? b.readUInt32LE(p) : a.componentType === 5123 ? b.readUInt16LE(p) : b.readUInt8(p); }
    return out;
  } };
}

/** Places of flat faces that carry plates although less than three quarters of their outline runs along the plates. */
function round(index, pos, uv) {
  const of = [], sides = new Map(), key = i => [0, 1, 2].map(k => Math.round(pos[3 * i + k] * 1000)).join();
  const top = t => { while (of[t] !== t) t = of[t]; return t; };
  for (let t = 0; t + 2 < index.length; t += 3) {
    const c = [index[t], index[t + 1], index[t + 2]]; of[t] = t;
    if (uv[2 * c[0]] < -500) continue;
    const e = [0, 1, 2].map(k => pos[3 * c[1] + k] - pos[3 * c[0] + k]), f = [0, 1, 2].map(k => pos[3 * c[2] + k] - pos[3 * c[0] + k]);
    const n = [e[1] * f[2] - e[2] * f[1], e[2] * f[0] - e[0] * f[2], e[0] * f[1] - e[1] * f[0]], l = Math.hypot(...n) || 1, way = n.map(x => Math.round(x / l * 50)).join();
    for (let k = 0; k < 3; k++) { const p = key(c[k]), q = key(c[(k + 1) % 3]), id = (p < q ? p + '|' + q : q + '|' + p) + '|' + way, before = sides.get(id); if (before) { of[top(t)] = top(before.t); before.twice = true; } else sides.set(id, { t, a: c[k], b: c[(k + 1) % 3] }); }
  }
  const faces = new Map();
  for (const s of sides.values()) if (!s.twice) {
    const u = Math.abs(uv[2 * s.b] - uv[2 * s.a]), v = Math.abs(uv[2 * s.b + 1] - uv[2 * s.a + 1]), long = Math.hypot(u, v), id = top(s.t), f = faces.get(id) || { all: 0, along: 0, at: s.a };
    f.all += long; if (Math.min(u, v) < .06 * long) f.along += long; faces.set(id, f);
  }
  return [...faces.values()].filter(f => f.along < .74 * f.all).map(f => [0, 1, 2].map(k => pos[3 * f.at + k].toFixed(1)).join(', '));
}

/** The faults of one material's triangles, at most one of a kind. */
function faults(picture, index, pos, uv) {
  const found = new Map(), grain = !picture.lines && !picture.cells, most = grain ? 1.02 : 1.25;
  if (picture.lines) for (const where of round(index, pos, uv)) found.set('round', `plates lie on a face whose edges run other ways at ${where}`);
  for (let t = 0; t + 2 < index.length; t += 3) {
    const [a, b, c] = [index[t], index[t + 1], index[t + 2]], P = i => [pos[3 * i], pos[3 * i + 1], pos[3 * i + 2]], U = i => [uv[2 * i], uv[2 * i + 1]];
    const sub = (p, q) => p.map((x, k) => x - q[k]), dot = (p, q) => p.reduce((s, x, k) => s + x * q[k], 0), len = p => Math.sqrt(dot(p, p));
    const e = sub(P(b), P(a)), f = sub(P(c), P(a)), area = Math.sqrt(Math.max(0, dot(e, e) * dot(f, f) - dot(e, f) ** 2)) / 2;
    if (area < .02) continue;                                          // too small to see
    if (U(a)[0] < -500) { if (grain || picture.cells && area > .2) found.set('none', `a face at ${P(a).map(x => x.toFixed(1)).join(', ')} carries no picture`); continue; }
    const g = sub(U(b), U(a)), h = sub(U(c), U(a)), det = g[0] * h[1] - g[1] * h[0], where = P(a).map(x => x.toFixed(1)).join(', ');
    if (Math.abs(det) < 1e-9) { found.set('flat', `a face at ${where} has no room in the picture (one flat colour)`); continue; }
    const du = e.map((x, k) => (x * h[1] - f[k] * g[1]) / det), dv = e.map((x, k) => (f[k] * g[0] - x * h[0]) / det);      // the way on the model for one unit of the picture
    const lu = len(du), lv = len(dv), skew = Math.abs(dot(du, dv)) / lu / lv, thin = area < .2 ? .06 : 0;
    if (Math.max(lu, lv, 1 / lu, 1 / lv) > most + thin) found.set('stretch', `the picture is stretched ${Math.max(lu, lv, 1 / lu, 1 / lv).toFixed(2)} times at ${where}`);
    if (skew > .02 + thin) found.set('skew', `the picture is skewed at ${where}`);
    if (picture.cells) {
      const along = s => Math.max(Math.abs(dot(s, du)) / lu, Math.abs(dot(s, dv)) / lv) / len(s), square = [e, f, sub(P(c), P(b))].filter(s => along(s) > Math.cos(Math.PI / 180)).length;
      if (square < 2 && area > .2) found.set('edge', `the lines of a solar panel are not square to its edges at ${where}`);
      const step = picture.tile / picture.cells, whole = x => Math.abs(x - Math.round(x)) < .05;
      if (area > .2) for (const [k, l] of [[0, lu], [1, lv]]) {
        const all = [U(a)[k], U(b)[k], U(c)[k]], lo = Math.min(...all), wide = Math.max(...all) - lo, edge = picture.frame / l;      // the frame lies over the outer cells
        if (!whole((wide - 2 * edge) / step) || !whole((lo + edge) / step)) found.set('whole', `a solar panel is cut through its cells at ${where}`);
      }
    }
  }
  return [...found.values()];
}

module.exports = () => {
  const pictures = JSON.parse(fs.readFileSync(path.join(root, 'data', 'light.json'), 'utf8')).find(e => e.id === 'default').paint.pictures;
  const of = new Map(pictures.flatMap(p => p.materials.map(m => [m, p])));
  for (const file of files(MODELS)) {
    const model = open(file), name = path.relative(root, file);
    for (const mesh of model.json.meshes || []) if (new Set(mesh.primitives.map(p => p.attributes.TEXCOORD_0 === undefined)).size > 1) bad.push(`${name}: ${mesh.name} has UVs on some of its materials only: Unity would split it in two objects (art/edges.py mark)`);
    for (const mesh of model.json.meshes || []) for (const p of mesh.primitives) {
      const material = model.json.materials[p.material].name, picture = of.get(material);
      if (!picture) continue;
      if (p.attributes.TEXCOORD_0 === undefined) { bad.push(`${name}: ${mesh.name} has no UV map for ${material}: run python3 art/edges.py on it`); continue; }
      for (const f of faults(picture, model.read(p.indices), model.read(p.attributes.POSITION), model.read(p.attributes.TEXCOORD_0))) bad.push(`${name}: ${material}: ${f} (art/edges.py lay)`);
    }
  }
};
module.exports.faults = faults;
