// Prints a ship's top-down plan in grid cells, read from the pixel art (design/ship-interiors.js), so a 3D model keeps its dimensions.
// node plan.js <ship id>   ->  JSON. x = cells right of the centre line, y = cells forward of the grid's centre. Parts are the right half (x >= 0).
global.window = globalThis;
const path = require('path'), D = path.join(__dirname, '../../../design');
for (const f of ['gdd-data.js', 'ship-sprites.js', 'ship-interiors.js']) require(path.join(D, f));
const id = process.argv[2], S = GDD.ships.find(s => s.id === id), P = SPRITES.plan(id), c = P.cell, cy = P.grid.top + S.h * c / 2;
const pt = ([a, y]) => [+(a / c).toFixed(4), +((cy - y) / c).toFixed(4)];
const parts = P.parts.map(p => p.bar ? { kind: 'bar', x0: p.bar[0] / c, x1: p.bar[1] / c, y0: (cy - p.bar[2] - p.bar[3]) / c, y1: (cy - p.bar[2]) / c }
  : { kind: p.body ? 'body' : p.pod ? 'pod' : 'fin', pts: (p.body || p.pod || p.fin).map(pt), open: !!p.open, paint: p.g || null });
console.log(JSON.stringify({ id, name: S.name, floors: S.floors, grid: { w: S.w, h: S.h }, lasers: S.outer, engines: S.engines, perFloor: P.perFloor,
  engineRow: { y0: (cy - P.engineRow - c) / c, y1: (cy - P.engineRow) / c }, end: (cy - P.end) / c, half: P.half / c, parts }));
