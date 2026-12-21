// Prints a ship's top-down plan in grid cells (outline, grid, engine row) so a 3D model keeps its dimensions.
// node plan.js <ship id>   ->  JSON. x = cells right of the centre line, y = cells forward of the grid's centre. Parts are the right half (x >= 0).
// The class's numbers come from data/ships.json; the outline from art/plans.json, baked once from the old pixel art (deleted 2026-12-15).
// A variant is a second model of a class for the model viewer (art/maxf_fable.py, art/max_fable.py): it keeps the class's plan, floors, grid and slots.
const VARIANTS = { max_fighter_fable_high: 'maxf', max_fable_medium: 'max' };
const path = require('path'), plans = require('./plans.json'), id = process.argv[2], cls = VARIANTS[id] || id;
const S = JSON.parse(require('fs').readFileSync(path.join(__dirname, '../data/ships.json'), 'utf8')).find(s => s.id === cls);
if (!S || !plans[cls]) { console.error('unknown ship: ' + id); process.exit(1); }
console.log(JSON.stringify({ id, name: S.name, floors: S.floors, grid: { w: S.w, h: S.h }, lasers: S.outer, engines: S.engines, ...plans[cls] }));
