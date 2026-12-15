# §art — Art style: dark industrial low poly 3D

Chosen by the user from the 3D prototype (`docs/decisions.md`, 2026-12-08). Only the world changed: the GUI stays the pixel-art hexagon look of `docs/design-system.md`.
Colours (the palette, below), triangle budgets, real sizes and the camera are numbers: `design/gdd-data.js` → `art`. The Blender kit that builds them: `art/`.

## The idea
Working machines in the dark, at real size. Mining ships are tools bought by companies, not toys: sharp faceted hulls, big flat plates, dark glass windows and a few lamps that tell you how big they are.
Space is near black, so the shapes read by their lit tops and their few lights. If a part has no job you could explain, it goes.

## Rules
- **Flat colours, no textures.** Every face has one colour of the 32 of the palette (below). Detail is geometry or a flat decal face (window, seam, slot ring), never a texture.
- **Faceted, shaded by angle.** Hulls are lofted from cross sections with hard edges; no subdivision. Shading is smooth by angle, one default for every model (`art/kit.py` → `SMOOTH`, 40°; user, 2026-12-13): where two faces meet at more than 40° the edge stays hard (boxes, plates, chamfers, hexagonal mounts and sockets), flatter edges are shaded smooth, so 10- and 12-sided tubes, tanks, domes and curved hulls look round. Balls (planets, suns) get normals straight out from their middle (`b.radial`); rocks stay flat (`b.smooth = 0`: nature is faceted). The normals are in the `.glb`; Unity uses them as they are.
- **Few colours.** Three paint channels (Paint, below) and gunmetal for everything else.
- **Glow is rare outside.** Only engines, lasers, ore veins, shields, lamps and station windows shine; a ship's windows are dark glass (below). Never a glowing hull, never neon edges. Inside, thin cyan light strips are part of the furniture style (Inside, below).
- **Low poly.** Stay inside the triangle budget (`art.budget`); spend triangles on the outline, not on small parts.
- **Readable from above.** The camera looks almost straight down, so the top carries the shape: the plan, the roof steps, guns, engines. Sides show as a thin rim.
- **Machines tell their job.** Cargo ships are holds and hatches, fighters are guns and armour, speed ships are engines with a cockpit. The Hush is grown, not built: no straight lines.
- **Muted background.** Planets and suns are dull and simple, so ships, rocks and enemies always stand out.
- **Original designs:** no copied ships, names or looks.

## Palette (2026-12-13)
Every model takes its colours from **32 named colours**, `gdd-data.js` → `art.palette`, named by colour, never by use. A material (`art.materials`) is a palette colour plus a finish: `[colour, glow, metal, roughness, alpha]`; its name is what the game swaps (paint channels, `vein`, `level_*`, `laser_glow`, `sun*`: `11-models.md` → Swapped colours). A model script names materials, never a colour: `tools/check/data.js` fails on a colour literal in `art/` outside `kit.py` and on a material whose colour is not in the palette; `art/check_model.py` fails on a built material outside it. Every species and race names its four in `species[].art` (hull dark to light, then the glow), so each keeps its own tint: Krett ink, navy, teal and a `mint` glow; Tesk ink, navy, plate and a `frost` glow; the engines' `cyan` is neither. Only the lab's gas colours (game data the GUI uses too) are drawn in their nearest palette colour (`kit.snap_apart`, each gas its own). The 107 colours before were mapped onto these without moving the human ships' paints or gunmetal; what moved most are the glows (one cyan for engines, screens, trims and cool windows) and the rocks' dark and light facets, which became `hull` and `metal` (3.6 and 4.8 apart in CIELAB) to make room for `mint` and `frost`.

| | | | |
|---|---|---|---|
| `black` #0b0c0e | `ink` #161c24 (windows) | `iron` #2b2e33 | `hull` #383c43 (paint_base) |
| `plate` #4a4f57 (paint_1) | `metal` #6c7077 | `steel` #8b8f95 | `pale` #c3c8cf |
| `white` #ffffff | `mint` #8be1c8 (Krett glow) | `rock` #5e5a62 | `frost` #a0c0ff (Tesk glow) |
| `umber` #5e4c3e | `sand` #7d6a54 | `dune` #988468 | `rust` #b0602c (paint_2) |
| `rust_dark` #7e4422 | `yellow` #c8962c (hazard) | `navy` #1a3756 | `ocean` #2a5078 |
| `teal` #3c7270 | `moss` #37603f | `olive` #5f7348 | `violet` #33283f |
| `violet_light` #4a3a5c | `amber` #ffb04a | `warm` #ffcf86 | `red` #ff5a4a |
| `green` #5fe08a | `cyan` #6fd4f4 | `pink` #e04fc0 | `lilac` #c49cf8 |

**Windows** (user, 2026-12-13): a ship's windows are one material, `window_glass` (palette `ink`, metal 0.6, roughness 0.2): dark blue-grey glass that catches a glint of the key light, never lit, never blue. They sit where a crew looks out: the bridge or cockpit panes on the nose slopes (and as a skylight band on a raised cab's roof, the part the camera above and behind sees), portholes along the crew decks of the Mid classes and bigger; a pod with cabins gets small portholes, a pod that holds only machinery none. Stations keep their warm lit windows.

## Ship model recipe
Every ship class is built the same way. The code is `art/shipkit.py`; a class only adds its heights and shape (`art/fleet.py`).

1. **The plan comes from the pixel art.** `art/plan.js <ship>` reads the class's top-down plan from `design/ship-interiors.js` (body, pods, fins, struts, grid, engine slots) in grid cells. The model never moves an edge of it: seen from above, the model is the plan. To change a ship's outline, change the plan there and both the pixel picture and the model follow.
2. **Real size.** 1 Blender unit = 1 grid cell, and a cell is the same size in every ship (`art.scale.cell`, 7.27 m): a module is the same machine everywhere, so a ship's size comes from its plan (the Max Fighter and the Max Transporter are both 13.75 cells, 100 m, wide). Inside, everything is at human size: `art.scale` gives the person, the floor height (deck to deck), doors, windows and walls in metres.
3. **Height comes from the floors.** The grid is a box: the grid's cells across, one floor height per floor, deck 0 at z = 0. The hull must hold it with at least one wall all round; the build checks it (`FIT ... OK`). Then shape the height freely around it.
4. **Shape, not boxes.** Loft the hull through cross sections at the plan's corners: a narrow keel, the widest chine at deck 0 (that is the plan's outline), then a ledge and a narrower upper hull for the upper floors, which can pinch in and step out along the ship. Make the height change along the ship: a low nose, a spine, roof plates that step, a raised engine house, pods lower than the body, fins as swept blades. Every raised part has a job (sensors, radiators, armour, engines).
5. **Slots, not parts.** The hull only carries mounts; guns and thrusters are their own models, placed by the game on anchors:
   - laser slot: anchor `laser_<n>` on a raised hexagonal mount (about 1.8 m), so the gun turns 360°: its barrels sweep over the roof, the fins and the detail, and never through another gun. The build checks it (`SWING ... OK`). With no gun bought, the mount shows a dark top;
   - engine slot: anchor `engine_<n>` on the stern, one behind each engine slot tile of the plan, in the middle of that tile's floor, with a dark hexagonal socket. With no thruster bought, there is no nozzle and no fire;
   - the numbering goes front to back, left to right (the kit sorts it), the same order as the slots in the fit screen.
6. **Paint.** Every face takes one material. The base channel is the dark hull of every ship and never changes; a paint (a look, `gdd-data.js` → `looks`: colour + accent) recolours channels 1 and 2. The game works out the `_dark` shade (sides and undersides) from each colour:

   | Channel | Where | Share of the top view |
   |---|---|---|
   | `paint_base` | The hull plates: the dark base of every ship | about half |
   | `paint_1` | Big second panels: pods, armour plates, the engine frame | about a third |
   | `paint_2` | Small accents: fins, horns, stripes | 5–10% |
   | fixed | Gunmetal frame, keel, struts, sockets; glass, windows, lamps | the rest |

   The build prints the shares (`PAINT`), so a new ship can be compared with the others.
7. **The top first.** The camera sees the roof, so detail goes there, not on the sides or the bottom: dark glass windows on the upper slopes, airlocks on the ledges, lamps on the roof. They are flat decal faces, two triangles each. Sides and keel stay plain.
8. **Human scale.** Show size with dark glass windows (Palette → Windows: bridge panes, 1.2 m portholes on the bigger classes), airlock hatches for 2.4 m doors, a lamp or two.
9. **Detail layer: the player's ship only.** Industrial noise on everything seen from above (vents, hatches, pipe runs, tanks, radiators, equipment boxes, masts, 2–3 m each) is its own model, `<ship>_detail`, which the game draws only on the player's ship; other ships use the plain hull. Its budget is separate (`art.budget`). It stays under the gun barrels and off the mounts.
10. **Inside: one model per floor.** The same plan cut at that floor (an upper floor follows the narrower upper hull). The player only sees it zoomed in on the fit screen, so it carries the detail (`art.budget`). The check render puts 1.8 m people in it; the game does not.
   - **Full height:** walls are the floor height (5 m, which is also the tallest a module may be) with a light cap.
   - **Light only where people work:** ceiling lights are `light_<kind>` anchors 3.5 m above the deck (cool for work, warm, teal at the engines, red at airlocks, lab light, `art.lights`); the game draws them deferred. Light where people live or work (the lab, the crew's rooms, the bridge, the engines); a pod is dark only when it holds machinery, a pod with cabins is lit like them.
   - **Joined by walkways:** grated walkways with yellow edges run beside the grid, across its front, through the struts and down every pod.
   - **Packed like the pixel art:** rooms are full of equipment with only walkways free: rows against the walls (lockers, sleeping capsules, screens, servers, charge racks, suits, tools) and pieces in the middle (tables, consoles, tanks, machines, drones).
   - **The furniture style** (the user's references): light grey chamfered bodies on dark frames, yellow corner accents and bands, thin cyan light strips at edges and feet, screens with cyan lines, crates in yellow, olive and grey, plants in white hexagonal pots. Fixed colours only (`art.materials.inside`), never the paint.
   - **Every room has a job, few people:** Max Fighter deck 1 = lab, command room with the holo table, suits and airlock, gun power in the pods (dark), engine room; deck 2 = sensor room, workshop, life support, magazines with an ammunition hoist under every gun (dark), power room.
11. **The lab.** Every ship has the same lab (`10-lab.md`): a room of `art.scale.lab` (16 × 9 m, wider than long) placed where it makes sense on the ship, in the Max Fighter the nose of deck 1, which therefore has no window. In a ship too narrow for it (the Nano) the room and its furniture are scaled down evenly to the largest size that fits, worked out by the recipe code (`lab_place`, checked by the `LAB` line); the `lab` anchor's scale tells the game the size. The floor model gives the room and a `lab` anchor; the lab itself is one shared model (`art/specs/lab.md`: four gas collectors, crafter, research desk, cell store, queue rack, specimen tank; every machine its own named object with a `plate_<name>` anchor, also in every ship glb next to its `lab` anchor, where the Lab screen puts its plates; the standalone room `art/lab.py` is for pictures only and is not shipped; the lab's camera-side wall is a 1.2 m half wall so every machine shows at a camera tilt of 45 to 60 degrees, `art/labtilt.py` proves it).
12. **Check it** (the build prints every line):
   - `PLAN`: the model's width = the plan's width;
   - `FIT OK`: the grid box and all floors are inside with a wall;
   - `SWING OK`: every gun turns 360°;
   - `PAINT`: the channel shares;
   - `TRIS`: hull + every gun + every thruster, and the detail layer, against `art.budget`.
   Render the check sheet: the pixel plan next to the game camera view with a scale bar, with and without the detail layer, a 3/4 view in two paints, the stern without thrusters; and every floor lit by its light anchors, from above and close up, with people.

## Plan it like a real place (user, 2026-12-14)
Before a ship's or station's layout, write its story in the spec: size, crew, who flies and who maintains it, and the list of what that crew needs (one bed per person, galley, mess, lounge sized for the crew, small gym, bathroom, maintenance, server room, store with crates, bridge with one seat and console per pilot). Then place it around the grid (the grid never moves; the rooms fill the space between the grid and the hull). Rooms join through doors and corridors, decks through stairs or ladders. Small things are plain closed boxes (a bathroom, a toilet), never detail for its own sake, and never filler that stands for nothing. A small hull may cut to a captain's cabin and a crew cabin. Stations the same: where ships dock (pad or bay), cranes for cargo, sensors, quarters, power (solar sails), each block with a job; beauty that stays believable.

## Model spec: text first (user, 2026-12-11)
Every model has three layers, and the text is the top one:
1. **Spec** `art/specs/<id>.md`: an exact description in cells, colours (palette names), counts, heights, what is where and what never. Format: `art/specs/station_disc.md` (front matter `id, name, family, code, source`; sections Job, Look in one line, Size, Layout, Colour and light, Anchors, Never).
2. **Code** (the family's `.py` in `art/`): builds exactly what the spec says. A number in the spec is the same number in the code.
3. **Render** (`design/renders/spec/<id>_q.webp` 3/4 and `<id>_top.webp` game camera; catalog models: `review.py`, ships: `preview.py`): proof that the code shows the spec.
Every spec ends with a `## Measured` block (size, triangles, materials, a height map and a paint map seen from above, anchors with positions, lit faces, placed parts) that `blender -b --factory-startup -P art/specfacts.py -- <id>` rewrites from the built model; never edit it by hand. The words above it were seeded from `11-models.md` and, for ships, from the comments in `fleet.py` / `ships.py`; sharpen them when you change a model (`station_disc` shows the target).
Changing a model always goes **spec → code → export → render**, never code alone. If the spec and the code disagree, the spec wins. A new model starts with its spec. A pixel picture (`design/*-sprites.js`) is a source: study its layout and style, write what you see into the spec, then build.
The user steers all models on the Models page (`design/models.html`): render, spec and a feedback box per model. Feedback lives in its database (`feedback/<id>`); the `work` skill → "Model feedback" says how it is picked up.

## Camera and light
- Perspective camera above and a little behind the ship, about 24° from straight down, fixed height, north up, the player zooms by wheel or pinch (`art.camera`).
- No shadow pass anywhere (decisions 2026-12-13). One warm key light from the upper left gives 20 % of the light; the rest is a sky gradient (light above, grey at the sides, nearly black below), so tops read lighter than flanks. Metal and glass mirror a bright studio sky (below). Space black `#07080b` behind. The grade: neutral tone mapping, +0.25 exposure, contrast and saturation +25, no bloom (it costs phones a pass; glows read without it). Every number, and each material's finish by name (metal, smoothness, glow, and a shade for the pale ones the light would burn white), is `data/light.json`; `Editor/LookSetup` bakes the finishes into `Art/Finishes` when the project is set up (every opaque one on the shader `GD/Model`, `Art/Shaders`), Core.View's `WorldLook` applies the rest. Picked from three variants (ACES, neutral, neutral and top-lit; `out/unity/look-*.png` by `Editor/LookShot`): the top-lit neutral one keeps the hulls readable on black, the crews' khaki and the trims in colour, and space black.
- Baked shade instead of shadows: every model carries ambient occlusion in its vertex colours (glTF `COLOR_0`, greyscale, white = open, the bake never below `ao.min`), baked in `kit.export` with Cycles (hull with its detail layer, each floor and each library part alone; glow materials and the backdrops stay white); `GD/Model` multiplies the base colour by pow(COLOR_0, `ao.power`) (a power above 1 makes a crease read darker than the bake; the glow is added after, never dimmed). Numbers: `data/light.json` → `ao` (the bake's distance in cells, darkest value, samples; the game's power). Every view that draws a model through `WorldLook.Finish` gets it: flight, Fit, Garage, Lab, the model viewer.
- Metal that shines (user's pick r4light-5, decisions 2026-12-15): metal and glass mirror a studio sky, `data/light.json` → `studio` (dark below, blue above, a bright warm band round the horizon, one lamp overhead on the sun's side), one small half-float cube map that `WorldLook` makes once and sets as the default reflection at `reflect` times its brightness: no probes, no extra pass. Only high-metal materials (metal, glass: `finishes` in `data/light.json`) mirror it, and `GD/Model` switches environment reflections off for the rest: paint, rock and glows stay matte.
- In Blender: nose +Y, up +Z, the grid's centre at 0, deck 0 at z = 0. Exported as glTF (+Y up).
- Rocks: 2 cells across at richness x1, 3 at x1.5, 4 at x2 (`gdd-data.js` → `spaceView.rockSize`).

## Parts and files
- **Code is the source.** Every model is built by the Python in `art/` and rebuilt from it; nobody edits a `.blend` by hand (it cannot be merged or reviewed). How to work on a ship: the `ship-model` skill.
- **Part library.** Everything that repeats (furniture, rows of equipment, machines, roof detail, the gun, the thruster, the lab) is one library part, built once and placed as copies: a new ship reuses the parts and adds only what it lacks. Rows are one standard unit per kind, stretched to fit.
- **Files for the game, glTF binary (`.glb`):** `game/Assets/_Game/Art/Models/Ships/<ship>.glb` holds the ship's own geometry (hull, detail layer, one mesh per floor), its anchors (`laser_`, `engine_`, `light_`, `lab`) and every copy of a part as an empty node `part:<name>#<n>`; `Models/parts.glb` holds every part once. The game loads the parts once and draws all copies of each in one call (instancing). glTF keeps the material names (paint channels), the anchors and the shared meshes; OBJ keeps none of them.
- **Budgets count every copy** (`art.budget`): instancing saves memory and draw calls, not triangles.

## Who makes what
Blender builds every model from Python (the kit in `art/`); the AI models, renders a check picture and shows it. The game adds what changes while you play.

| Blender (by code) | Game code |
|---|---|
| The 11 ships from outside, every floor inside | Paint colours (channels 1 and 2 and their dark shades), the detail layer on the player's ship only, level lamps on modules, vein colour per mineral |
| Modules, guns, thrusters | Engine fire that grows with thrust, guns turning, beams, shield hits, breaking apart |
| Stations, rocks, ore, wrecks, salvage | Stars, nebula, moving background |
| The Hush, alien ships, planets, suns | The GUI (pixel art, `docs/design-system.md`) |

**Background and fire** (user's picks, 2026-12-12): a star is one art pixel (2×2 real pixels on Full HD; about 330 on a screen, three brightnesses, 2% warm) and one in 24 more is a plus-shaped glint three pixels across; the near and far grit are one art pixel too. The debris is 5.6 and 3.5 art pixel low-poly rocks at the start zoom (jittered icosahedra in the debris colour of `data/layers.json`, lit toward the upper left), 12 and 18 a Full HD screen, standing still (Core.View `Dust`, 2026-12-13): dark on purpose, so they never pull the eye from rocks and ships. The engine fire is the design document's (`design/ship-sprites.js`, `pixels()`): a tapering flame of three bands (light near the nozzle, cyan, the see-through tip), (nozzle × 0.9 + 2) × thrust art pixels long (at most 10), flickering by one pixel; none without a thruster.

PixelLab no longer draws game pictures. It may come back for music and for concept art that models are built from.

## Ships
- All 11 classes are built by the recipe: the Max Fighter, Nano, Micro and Mili in `art/fleet.py`, the Mid Speed, Mid Transporter, Big Speed, Big Transporter, Max, Max Speed and Max Transporter in `art/fleet2.py` (shared pieces: the two-tier hull from a few rows, roof plates, pods, stern, detail regions and one generic deck; a class adds its numbers and its own rooms). The first models (`art/ships.py`) are only the source of the alien wrecks and the old catalog.
- **Roof detail is light** (user, 2026-12-11), and the same on all 11 ships: small ships (Nano, Micro, Mili) carry about 5–8 detail triangles per cell² of plan (a cable run on each strut, an antenna, a dish, one block on the engine house), the bigger classes about 17 or less (the Max Fighter 17; the others 5–16). The roof is mostly big plates and hatches; machinery sits in a few small fields beside the plates and between the guns. The build prints the numbers (`TRIS ... detail drawn`); compare before adding any.
- The Wakeful fly the human ship classes in their own paint (`factions[].pal`). Every alien species and the Hush have their own models (`11-models.md`).

## Every other model
Modules, guns, rocks, loot, stations, planets, aliens, the Hush and the Sunlighter base: what each should look like is in `11-models.md`.

## Check a model
Every script in `art/` starts from the shared base in `art/kit.py`: `kit.scene()` (an empty scene in cells, every material made from the palette), `kit.studio()` (the check-picture light and space black), `kit.SMOOTH` (smooth by angle) and `kit.export()` (the one set of glTF settings).
1. Check the geometry: `blender -b --factory-startup -P art/check_model.py -- <id|all> [--limit 20] [--why]` prints PASS or FAIL per model (at most 20 failing models, then a count) for z-fighting (coplanar faces of two colours closer than 1.4 cm, where a player sees them: facing up or toward the game camera with nothing of the model above), clipping (a part that passes through another and shows on its far side, seen from above or from the camera), normals (inside-out parts, faces wound against their neighbours, shading normals into the face), degenerate faces, loose vertices and colours outside the palette, then the worst findings with the two parts and a position. A part sunk in on purpose is tagged where it is drawn, never the whole model (except the intergrown rocks): `with b.allow_clip():` round the piece (a crystal blade into its core, a thread into a rock, a spoke tube into its pod), `part_def(..., allow_clip=True)` for a library part (station trusses, corridors), `o['allow_clip']` on a placed object (a Hush or wreck chunk). `node tools/check.js` runs it on every model whenever Blender is on the computer (`tools/check/art.js`): first a planted fault per category must be found (`--selftest`), then nothing may be found that `art/check_baseline.txt` does not list. That file holds the findings accepted for now (152 on 2026-12-13: 35 in shipped models, all clipping of small furniture through floor plates and walls, a station's deck and ring, and one Hush seam; the rest in the race candidates); it may only shrink: fix a model, then delete its lines. A new or changed model must add nothing to it.
2. Render it: `blender -b --factory-startup -P art/render_views.py -- <id> [--out dir] [--zoom k --at x,y]` puts the game camera and orthographic top, side and front views on one sheet (`out/views/<id>.png`, not committed); `art/preview.py` and the ship's `check.py` sheet as before.
3. Look at it over black and next to a ship it meets in the game. Does it read at real size? Is the glow only where it has a job?
4. Count triangles (the sheet prints them) against `art.budget`.
