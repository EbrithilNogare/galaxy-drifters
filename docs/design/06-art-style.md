# §art — Art style: dark industrial low poly 3D

Chosen by the user from the 3D prototype (`docs/decisions.md`, 2026-12-08). Only the world changed: the GUI stays the pixel-art hexagon look of `docs/design-system.md`.
Colours, triangle budgets, real sizes and the camera are numbers: `design/gdd-data.js` → `art`. The reference models: `prototype/3d low poly art prototype/` (Blender kit + three.js page).

## The idea
Working machines in the dark, at real size. Mining ships are tools bought by companies, not toys: sharp faceted hulls, big flat plates, a few lines of lit windows that tell you how big they are.
Space is near black, so the shapes read by their lit tops and their few lights. If a part has no job you could explain, it goes.

## Rules
- **Flat colours, no textures.** Every face has one colour from the palette. Detail is geometry or a flat decal face (window, seam, slot ring), never a texture.
- **Faceted, not rounded.** Hulls are lofted from cross sections with hard edges. No subdivision, no smooth shading, no round caps; hexagons instead of cylinders.
- **Few colours.** Three paint channels (Paint, below) and gunmetal for everything else.
- **Glow is rare.** Only engines, lasers, ore veins, shields, lamps and windows shine. Never a glowing hull, never neon edges.
- **Low poly.** Stay inside the triangle budget (`art.budget`); spend triangles on the outline, not on small parts.
- **Readable from above.** The camera looks almost straight down, so the top carries the shape: the plan, the roof steps, guns, engines. Sides show as a thin rim.
- **Machines tell their job.** Cargo ships are holds and hatches, fighters are guns and armour, speed ships are engines with a cockpit. The Hush is grown, not built: no straight lines.
- **Muted background.** Planets and suns are dull and simple, so ships, rocks and enemies always stand out.
- **Original designs:** no copied ships, names or looks.

## Ship model recipe
Every ship class is built the same way. The code is `blender/shipkit.py`; a class only adds its heights and shape (`blender/fleet.py`).

1. **The plan comes from the pixel art.** `blender/plan.js <ship>` reads the class's top-down plan from `design/ship-interiors.js` (body, pods, fins, struts, grid, engine slots) in grid cells. The model never moves an edge of it: seen from above, the model is the plan. To change a ship's outline, change the plan there and both the pixel picture and the model follow.
2. **Real size.** 1 Blender unit = 1 grid cell. A cell's size in metres = the ship's width (`art.scale.shipWidth`) ÷ the plan's width. Inside, everything is at human size: `art.scale` gives the person, the floor height (deck to deck), doors, windows and walls in metres.
3. **Height comes from the floors.** The grid is a box: the grid's cells across, one floor height per floor, deck 0 at z = 0. The hull must hold it with at least one wall all round; the build checks it (`FIT ... OK`). Then shape the height freely around it.
4. **Shape, not boxes.** Loft the hull through cross sections at the plan's corners: a narrow keel, the widest chine at deck 0 (that is the plan's outline), walls up to a sloped roof. Then make the height change along the ship: a low nose, a raised spine or bridge, roof plates that step, pods lower than the body, fins as swept blades. Every raised part has a job (bridge, sensors, radiators, armour).
5. **Slots, not parts.** The hull only carries mounts; guns and thrusters are their own models, placed by the game on anchors:
   - laser slot: anchor `laser_<n>` on a roof, with a flat dark hexagon under it. With no gun bought, the hexagon is all you see;
   - engine slot: anchor `engine_<n>` on the stern, one behind each engine slot tile of the plan, in the middle of that tile's floor, with a dark hexagonal socket. With no thruster bought, there is no nozzle and no fire;
   - the numbering goes front to back, left to right (the kit sorts it), the same order as the slots in the fit screen.
6. **Paint.** Every face takes one material. A paint (a look) recolours three channels; the game works out the `_dark` shade (sides and undersides) from each colour:

   | Channel | Where | Share of the top view |
   |---|---|---|
   | `paint_base` | The hull plates: the dark base of every ship | about half |
   | `paint_1` | Big second panels: pods, armour plates, the engine frame | about a third |
   | `paint_2` | Small accents: fins, horns, stripes | 5–10% |
   | fixed | Gunmetal frame, keel, struts, sockets; glass, windows, lamps | the rest |

   The build prints the shares (`PAINT`), so a new ship can be compared with the others.
7. **Human scale.** Show size with a few lit window bands (one per floor, 1.2 m tall, 1.2 m above the deck), airlock doors at 2.4 m, a lamp or two. They are flat decal faces, two triangles each. Nothing else smaller than a few metres: at the game camera it would be noise.
8. **Inside: one model per floor.** The same plan cut at that floor: the deck, walls cut at 3 m, the grid as plates exactly on the cells in a metal well, the engine slot tiles behind it with a blue arrow, and rooms around the grid at human size (consoles, lockers, bunks, tanks). The check render puts 1.8 m people in it; the game does not.
9. **Check it** (the build prints every line):
   - `PLAN`: the model's width = the plan's width;
   - `FIT OK`: the grid box and all floors are inside with a wall;
   - `PAINT`: the channel shares;
   - `TRIS`: hull + every gun + every thruster against `art.budget`.
   Render the check sheet: the pixel plan next to the game camera view with a scale bar, a 3/4 view in three paints, the stern with and without thrusters, every floor with people.

## Camera and light
- Perspective camera above and a little behind the ship, about 24° from straight down, fixed height, north up, no zoom (`art.camera`).
- One warm key light from the upper left, a weak cool sky light, space black `#07080b` behind, ACES tone mapping, soft bloom.
- In Blender: nose +Y, up +Z, the grid's centre at 0, deck 0 at z = 0. Exported as glTF (+Y up).
- Rocks: 2 cells across at richness x1, 3 at x1.5, 4 at x2 (`gdd-data.js` → `spaceView.rockSize`).

## Who makes what
Blender builds every model from Python (the kit in the prototype); the AI models, renders a check picture and shows it. The game adds what changes while you play.

| Blender (by code) | Game code |
|---|---|
| The 11 ships from outside, every floor inside | Paint colours (three channels and their dark shades), level lamps on modules, vein colour per mineral |
| Modules, guns, thrusters, bolts | Engine fire that grows with thrust, guns turning, shield hits, breaking apart |
| Stations, rocks, ore, wrecks, salvage | Stars, nebula, moving background |
| The Hush, alien ships, planets, suns | The GUI (pixel art, `docs/design-system.md`) |

PixelLab no longer draws game pictures. It may come back for music and for concept art that models are built from.

## Ships
- The Max Fighter is the first ship built by the recipe; the other classes still use the first models (`blender/ships.py`) until they are rebuilt.
- The Wakeful fly the human ship classes in their own paint (`factions[].pal`). Every alien species and the Hush have their own models (`09-world.md`).

## Modules
A machine on a square base plate: its category colour (darkened, `art.materials.module`) on the machine, 1–4 lamps at the bottom edge for its level.

## Check a model
1. Render it: `blender -b --factory-startup -P blender/preview.py -- <model> <out>` (view A is the game camera).
2. Look at it over black and next to a ship it meets in the game. Does it read at real size? Is the glow only where it has a job?
3. Count triangles (the render prints them) against `art.budget`.
