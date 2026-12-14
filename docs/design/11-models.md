# §art — Model sheet: every model besides the human ships

What each 3D model of the world should look like, so that a session can build it, and the user can say "yes, that" or "no".
The rules every model follows are in `06-art-style.md` (flat colours, faceted, glow is rare, the top carries the shape). Human ships have their own recipe there.
Numbers (sizes, how many kinds, triangle budgets): `design/gdd-data.js` → `art.models` and `art.budget`. The code: `art/`, one file per family (Files, below).

## One world, three makers
Everything in space was made by someone, and you can tell who from above at a glance:

| Maker | Shape rule | Colours | Lights |
|---|---|---|---|
| **People** (Earth's companies) | Plates on gunmetal frames, hexagon sockets, the ship recipe's language. Everything is a tool | Dark paint, gunmetal, hazard yellow trim, rust orange | Dark glass windows on ships, warm window dashes on stations, small lamps, cyan engines |
| **Aliens** (Krett, Wenna, Oolm, Tesk) | One shape rule per species (`species[].look`), never human parts: no windows, no hazard stripes, no hexagon sockets | The species' three hull colours, dark to light, palette names in `species[].art` | Only the species' glow, the fourth name of `species[].art` |
| **Nature** (rocks, planets, suns, black holes) | No straight edges and no symmetry; faceted lumps | Muted greys and earth colours | Only ore veins, suns and the black hole's disc |

The **Hush** borrows: it is made of other makers' pieces. The **Sunlighters** are the one maker with perfect geometry.

## Size ladder
1 Blender unit = 1 grid cell = 7.27 m, the same for every model in the play plane. On a Full HD screen a cell is about 20 px (the camera shows about 54 cells top to bottom, 96 across).

| Thing | Cells across | Metres | On screen |
|---|---|---|---|
| Ore piece, salvage, drop | 0.2–0.5 | 1.5–4 | a speck, read by its glow |
| Module (fit screen only) | 1 × 1 to 2 × 2 | 7–15 | — |
| Rock | 2 / 3 / 4 (richness x1 / x1.5 / x2) | 15–29 | 40–80 px |
| Human ships | 3 (Nano) to 14 (Max) | 22–105 | 60–290 px |
| Alien scout / worker / warship / carrier / boss | 4 / 7 / 12 / 16 / 22 | 30–160 | |
| Station (every maker; Earth Station 105, 2026-12-12) | 150 | 1090 | about 3000 px: you fly across it |
| Black hole (its disc) | 30 | 220 | |
| Sunlighter base | 200 | 1450 | two screens: bigger than any station |
| Planets, suns | not to scale | | background layer (`data/layers.json`), 2–10% of the screen |

## Shared rules for every model
- **Origin and axes:** the middle of the model at 0, its front +Y, up +Z; the play plane is z = 0. Anything that turns (guns) turns round its origin.
- **Anchors** are empty nodes the game uses: `laser_<n>` (a gun sits here, its beam leaves here), `engine_<n>` (fire), `light_<kind>`, `dock` (stations: where the dock buttons appear), `pickup` (where pieces fly from). Numbered front to back, left to right.
- **Swapped colours:** the game recolours by material name, so a model is built once: `paint_1`/`paint_2` (looks, factions), `vein` (the resource's colour: ore, a salvage band), `level_1`…`level_4` (module lamps: the first <level> are lit), `laser_glow` (the side's beam colour), `sun`/`sun_hot`/`sun_dark` (tinted by `stars[].color`).
- **One glow per model**, at most about 5% of what the camera sees.
- **Reuse:** everything that repeats is a library part (`kit.part_def`) placed as copies; a family file starts from the parts that exist.
- **Variation by seed, not by hand:** rocks, wrecks and the Hush are built from a seed, so there are as many as needed and each is rebuilt the same.

## Gear: modules, guns, thrusters
**What for:** the fit screen shows them inside the ship; guns and thrusters sit outside on the ship's anchors and are seen all the time, but only where a module is fitted (no laser, no gun).
- **Module:** a machine on a square base plate of its cells (1 × 1, 1 × 2 or 2 × 2, `marks[].size`), at most 5 m (0.69 cell) tall, so it fits under the deck above. The machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show its level (`level_1`…`level_4`: the game lights the first <level> in the mark's colour). A bigger mark is the same machine with more of it (two drums instead of one), not the same machine scaled up.
  - **Shield:** a hexagonal emitter dish facing up in a frame, a blue core (`shield_glow`).
  - **Generator:** an upright hexagonal reactor drum with radiator fins, an amber core (`mod_power_glow`).
  - **Cargo:** a stack of containers held by a gantry, no glow.
  - **Repair Bot:** a docking cradle with a folded robot arm and a small drone on top, one violet lamp.
  - **Pickup Booster:** a ring of tractor coils round an upward funnel, a violet core.
  - Alien modules: the same base plate, the species' shape on it.
- **Guns** turn 360° on the hexagonal mount (`06-art-style.md` → Slots). Both fit every laser slot and reach no further than 1.2 cells, so the ship's swing check holds for both.
  - **Pulse Laser:** the twin cannon of the recipe.
  - **Heavy Laser:** the same housing, taller, one thick barrel with cooling rings, a radiator box at the back.
- **Thruster:** the recipe's hexagonal nozzle; the fire is drawn by the game.
- No bolt models: lasers are beams the game draws (decision 2026-12-13).

## Rocks and ore
**What for:** the thing you hunt for most of the year. A rock must say "pick me" from far away, and its ore must be readable by colour.
- **Rock with ore:** a faceted stone body with its ore built into it, glowing (materials `vein`, `vein_hot`, `vein_dark`: the game sets the mineral's colour). Five looks, picked by the user in two rounds of ranking (`art/ore_options.py` builds them, `design/renders/variants/ore-best-colors.webp` shows each in every ore): **Crack nodes** (glowing cracks, ore nuggets where they meet), **Cubic** (intergrown blocks, every third one ore), **Crackle crust** (the surface split into small plates, ore glowing between them), **Basalt columns** (hexagonal columns, a quarter of them ore), **Glowing cracks** (branching cracks, hot in the middle, after the pixel art). Each ore gets one look (the user picks which). **Built: Iron = Cubic** (`ore_cubic_2/3/4` in `art/rocks.py`, seeded; the veins use `vein`, `vein_hot`, `vein_dark`). Size by richness: 2, 3 or 4 cells across (open: size by galaxy and tier, see the board). Anchor `pickup` on top.
- **Plain rock:** the same family without ore, 1–6 cells, very few triangles: the field round the ore rocks and the Belt.
- **Ore piece:** a single crystal shard (0.3 cell) that flies to the ship.

## Loot: wrecks, salvage, drops
- **Wreck:** made by code from the ship it was: the hull cut by two or three planes into 3–5 chunks drifting a little apart. The paint turns to burnt `wreck`, the cut faces glow `wreck_burn` (fresh) or are dark (an old wreck found in space). So every ship, alien ships too, has its own wreck for free.
- **Salvage:** a sealed hexagonal canister (0.4 cell) with a band in the tier's colour and a gold ring (`salvage_glow`).
- **Alien drops** (0.4 cell, the species' accent glow): Krett Teeth = a curved crystal fang; Wenna Silk = a wound cocoon; Oolm Gel = a blob in a membrane; Tesk Glyphs = a tablet of nested squares.

## Human NPC ships (Earth Mining)
**What for:** the humans in Sol who are not the player's company fly their own ships (decision 2026-12-13), so you never mistake a pilot for one of your own. One family, `art/crew.py`, specs `art/specs/crew_<role>.md`: the recipe's language (lofted hull, plates, hexagon mounts and sockets, dark glass windows), but the company's livery and silhouettes no player class has. Livery: the dark base hull, khaki panels (`crew_1`, `crew_1_dark`) and hazard-yellow bands (`crew_2`) where the player's ships wear `paint_1` and `paint_2`; never the player's paint channels. Hull only: `laser_` and `engine_` anchors, no floors, no detail layer, within `art.budget` `crew`.
- **Miner** (`crew_miner`, 10.3 cells, the Mining Operation's crew, `data/foes.json` midt): a broad flat hull, a drill drum and two yellow grab jaws at the nose, three open ore bins on its back, a cab set off to the left, one mount.
- **Hauler** (`crew_hauler`, 7 cells, the traffic that flies the Micro and the Mili today): a spine with a cab at the nose and six containers on side racks, one engine, no guns.
- **Patrol** (`crew_patrol`, 8 cells, the escort that flies the Max Fighter today): a narrow arrowhead, a dark glass canopy, an amber light bar, two gun sponsons on struts.

## Human stations
**What for:** the harbour: safety, trade, repair, respawn. From above it must read as "land here" before it reads as anything else.
- 150 cells across, more than a screen: you fly across it to the dock. Ships fly over it, so it lies under the play plane: its top at z = −1.5, under the keels.
- Every look has a **dock**: a big flat landing deck of at least 20 cells (a Max Transporter fits) with runway lights and painted lines, anchor `dock` in its middle. Around it: control tower, hab blocks with window dashes, cranes, container stacks, tanks, radiators, solar wings, comm masts.
- Concrete grey (`station_*`), rust trim, dark runways. Built from one set of station parts, so the four looks share them:
  - **Wheel:** a ring of hab blocks on four truss spokes round a hub; the dock is the hub.
  - **Disc** (the id stays `station_disc`): Earth Station, a working wheel after the user's prototype (`art/specs/station_disc.md`), built at its game size, 105 cells: a hexagonal landing hub with the `dock` anchor in its middle, an empty middle crossed by four pressurised spokes, a ring corridor of twelve white pods with modules outside it (homes, parking berths with `berth` anchors, a cargo yard, fuel tanks), two solar wings and two radiator booms.
  - **Twin Ring:** two rings side by side, joined by a long dock in the middle.
  - **Open Docks:** a long spine with piers to both sides, berths between them, cranes over the berths; the dock is the spine's middle.

## Space: suns, planets, black holes
**What for:** where you are. They stay dull and simple so ships, rocks and enemies stand out (Muted background).
- **Sun:** a faceted ball with patches of three shades (`sun`, `sun_hot`, `sun_dark`, tinted by `stars[].color`); the glow round it is the game's.
- **Planets**, one model per type of `bodies[].type` in `data/systems.json`, faceted balls with flat colour patches, no textures:
  - **rocky:** Mars-like, three reds, dark plains, seven craters, a pale cap; **terran:** Earth as it is: the real continents as their own faces (coasts traced from Natural Earth, `art/earth_land.py`) over a smooth sea, coloured by climate with wandering borders, ragged ice caps, a mostly see-through cloud shell; turned in the model so Africa and Europe face the game camera, north up, its never-seen far side left out (`space.earth_view`); **gas:** fourteen wavy bands and one oval storm, with a flat ring system on the ringed one; **moon:** grey, three dark plains, twelve craters. All balls of 1,280 faces (Earth adds its land and clouds and drops its far side, about 1,900 triangles; the ringed one 320 plus rings).
- **Black hole:** in the play plane, 30 cells across. A black faceted ball with a flat disc of three glowing rings round it (hot white inside to dull orange outside), tilted a little toward the camera, and one thin bright ring tight round the ball.

## Aliens
Each species has 5 ships (scout, worker, warship, carrier, boss, `09-world.md`) and a station, all from **one shape rule** in code, so a new ship is a new set of numbers. No insides. Guns are part of the hull; `laser_` anchors are where their beams leave; `engine_` anchors where their (accent-coloured) fire is.
Sizes: scout 4, worker 7, warship 12, carrier 16, boss 22 cells long.
- **Krett** (built, Ember Reach): *triangles and blades of pale crystal.* A dark core hull in arrowhead shapes, wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades. Scout: one arrowhead and two blades. Worker: a broad wedge with crystal mandibles for ore. Warship: stacked chevrons, a forest of blades. Carrier: a long keel with racks of little arrowheads. Boss: a crown of huge blades round a glowing seam.
- **Wenna** (grown, Ember Reach): *threads and webs spun between rocks.* Small rocks bound by thin threads, flat web membranes stretched between them, glowing knots where threads meet. Scout: one rock under a kite of web. Worker: two rocks with a net hanging between them. Warship: three rocks and web sails. Carrier: a web wheel between five rocks with egg sacs (its scouts). Boss: a web cathedral round a big rock.
- **Oolm** (grown, Shroud): *soft jellies that pulse and split.* Faceted hexagonal bells with a skirt and trailing strips; a dim accent core inside (they hunt what shines, so they barely shine). Scout: one small bell. Worker: a bell with a long net of strips. Warship: three bells fused. Carrier: a big bell with buds on its skirt. Boss: a colony of many bells.
- **Tesk** (built, Shroud): *squares inside squares, turned on a corner.* Diamonds (squares at 45°) stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows. Scout: one diamond, two steps. Worker: a diamond with cargo cubes at its corners. Warship: a diamond with a gun diamond at each corner. Carrier: a 3 × 3 lattice of diamonds. Boss: a five-step diamond inside a ring of diamonds.
- **Their stations** (150 cells): the shape rule at station size with a dock in the middle: a Krett spire field, a Wenna web between asteroids, an Oolm bell colony, a Tesk stepped market.

## The Hush
*Other ships stuck together.* Life in dark matter that wears what it caught: chunks of human and alien hulls (the wreck chunks, reused) fused by dark violet growth (`hush_body`), thin pink glow where the pieces join (`hush_glow`). No engines, no windows of its own; old lit windows in a chunk stay dark. Built from a seed and whatever ships exist, so it changes as the fleet grows.
Drone (scout, like a Nano): one chunk, growth and three claws. Worker: two chunks round a growth sac. Warship: four chunks, claws to the front. Carrier: a growth shell with drones stuck on it. The Hive (boss, like a Max): a ball of a dozen chunks round a growth core with a glowing mouth.

## The Sunlighter base
*A system too perfect to be natural.* The only model with perfect geometry: nested hexagonal rings and long flat monolith slabs, all aligned, floating apart with exact gaps, a dark well in a dais in the middle. Pale weathered stone (`sl_stone*`), older than any ship; one cold white line of light (`sl_glow`) runs through it. 200 cells: two screens, you fly across it. No windows, no doors, nothing at human size: they were never your size.

## Files
| File (`art/`) | Builds |
|---|---|
| `catalog.py` | The list of models: `@model` registers a builder, its family and its budget; `build(id)`, `check(id)` |
| `gear.py` | Modules, guns, thruster |
| `rocks.py` | Ore rocks, plain rocks, ore pieces |
| `loot.py` | Wrecks (from any model), salvage, drops |
| `stations.py` | The station parts, the four human looks, the Sunlighter base |
| `space.py` | Suns, planets, moons, the black hole |
| `aliens.py` | The four species' shape rules: ships and stations |
| `hush.py` | The Hush, from wreck chunks |
| `crew.py` | The human NPC ships of Earth Mining (miner, hauler, patrol) |
| `review.py` | Renders a family's check sheet (game camera and 3/4, a line-up beside the Max Fighter for scale) |
| `check_model.py`, `render_views.py` | The geometry checker and the four-view contact sheet of any model (`06-art-style.md` → Check a model) |
| `export.py` | `game/Assets/_Game/Art/Models/<Family>/<id>.glb` for the game, copies of library parts as `part:` nodes filled from `Models/parts.glb` |

Check a model: `blender -b --factory-startup -P review.py -- <family|group|id|prefix> <out dir>`, then `python3 sheet.py <out dir> <out.png> catalog "<title>"`. Every model prints `TRIS` against its budget and `SIZE` against `art.models` (`catalog.py` alone checks without rendering).
To improve a model, change its family file and render again; to add one, register it there (`draw(id, group, f)`) and give its group a line in `art.models`.
Pictures in the design doc: `design/renders/world/*.webp`, the 480 px `<id>_q` 3/4 picture of one model each: `alien-<species>` ← `<species>_warship` (the Hush: `hush_warship`), `station-<look>` ← `station_<look>`, `drop-<kind>` ← `drop_<kind>`, `salvage-crate` ← `salvage_crate`. After changing a model: `blender -b --factory-startup -P art/review.py -- <id> <dir> no-lineup far`, then `python3 -c "from PIL import Image; Image.open('<dir>/<id>_q.png').convert('RGB').save('design/renders/world/<name>.webp', quality=80, method=6)"`.
