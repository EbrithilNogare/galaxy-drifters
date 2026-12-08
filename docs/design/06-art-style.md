# §art — Art style: dark industrial low poly 3D

Chosen by the user from the 3D prototype (`docs/decisions.md`, 2026-12-08). Only the world changed: the GUI stays the pixel-art hexagon look of `docs/design-system.md`.
Colours, triangle budgets and the camera are numbers: `design/gdd-data.js` → `art`. The reference models: `prototype/3d low poly art prototype/` (Blender kit + three.js page).

## The idea
Working machines in the dark. Mining ships are tools bought by companies, not toys: gunmetal plates, rust-orange trim, bolts and vents you can count.
Space is near black, so the shapes read by their lit tops and their few lights. If a part has no job you could explain, it goes.

## Rules
- **Flat colours, no textures.** Every face has one colour from the palette. Detail is real geometry: chamfered plates, vents, pipes, sockets, bolts.
- **Few colours.** Gunmetal greys carry everything; one paint pair per ship (main + accent); rust and dirty yellow only as trim and hazard stripes.
- **Glow is rare.** Only engines, lasers, ore veins, shields and small lamps shine, and the bloom is soft. Never a glowing hull, never neon edges.
- **Low poly, chamfered.** Edges are cut at 45°, not smooth. No subdivision, no smooth shading over hard edges. Stay inside the triangle budget.
- **Readable from above.** The camera looks almost straight down, so the top of a model carries its shape: canopy, grid area, guns, engines. Sides only show as a thin rim.
- **Machines tell their job.** Cargo ships are boxes and racks, fighters are guns and armour, speed ships are engines with a cockpit. The Hush is grown, not built: no straight lines.
- **Muted background.** Planets and suns are dull and simple, so ships, rocks and enemies always stand out.
- **Original designs:** no copied ships, names or looks.

## Scale and axes
- **1 unit = 1 grid cell.** The inner grid sits in the middle of the hull, so the inside view lines up with the fit screen.
- In Blender: nose +Y, up +Z, the ship's centre at 0. Exported as glTF (+Y up).
- Rocks: 2 cells across at richness x1, 3 at x1.5, 4 at x2 (`gdd-data.js` → `spaceView.rockSize`).

## Camera and light
- Perspective camera above and a little behind the ship, about 24° from straight down, fixed height, north up, no zoom (`art.camera`).
- One warm key light from the upper left, a weak cool sky light, space black `#07080b` behind, ACES tone mapping, soft bloom.

## Who makes what
Blender builds every model from Python (the kit in the prototype); the AI models, renders a check picture and shows it. The game adds what changes while you play.

| Blender (by code) | Game code |
|---|---|
| The 11 ships from outside, every floor inside | Paint colours (main + accent and their shades), level lamps on modules, vein colour per mineral |
| Modules, guns, bolts | Engine fire that grows with thrust, guns turning, shield hits, breaking apart |
| Stations, rocks, ore, wrecks, salvage | Stars, nebula, moving background |
| The Hush, alien ships, planets, suns | The GUI (pixel art, `docs/design-system.md`) |

PixelLab no longer draws game pictures. It may come back for music and for concept art that models are built from.

## Ships
- **Outside:** hull in paint main, trim in paint accent, the rest gunmetal. Guns are separate models on their laser slots (an empty slot shows a socket); engine fire is a separate glow that grows with thrust.
- **Inside, one model per floor:** a dark deck, the grid as flat metal plates with a light edge, engine slots below with a blue arrow. The hull around it is decoration.
- The Wakeful fly the human ship classes in their own paint (`factions[].pal`). Every alien species and the Hush have their own models (`09-world.md`).

## Modules
A machine on a square base plate: its category colour (darkened, `art.materials.module`) on the machine, 1–4 lamps at the bottom edge for its level.

## Check a model
1. Render it: `blender -b --factory-startup -P blender/preview.py -- <model> <out>` (view A is the game camera).
2. Look at it over black and next to a ship it meets in the game. Does it read at real size? Is the glow only where it has a job?
3. Count triangles (the render prints them) against `art.budget`.
