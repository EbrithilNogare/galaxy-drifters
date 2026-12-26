# §art — Art style: dark industrial low poly 3D

How the world looks and how every 3D model is made: rules, palette, the ship recipe, light, the model spec workflow and checks. Numbers (palette, materials, budgets, sizes): `design/gdd-data.js` → `art`; light: `data/light.json`. The Blender kit: `art/`. The GUI has its own look: `docs/design-system.md`.

![Nano](../../design/renders/spec/nano_q.webp)
![Nano deck 1, inside](../../design/renders/spec/nano_inside_top.webp)
![Rock and ore](../../design/renders/spec/ore_boulder_3_top.webp)

## Built
### The idea
Working machines in the dark, at real size: tools bought by companies, not toys. Sharp faceted hulls, big flat plates, dark glass windows, a few lamps that tell you how big they are. Space is near black with a faint nebula, so shapes read by their lit tops and few lights. A part with no explainable job goes.

### Rules
- **Flat colours, shared pictures only.** Every face has one of the 32 palette colours. A picture may belong to a material and be shared by every model that has it, never one made for a model; no model uses one yet. Detail on a model is geometry or a flat decal face (window, seam).
- **Faceted, shaded by angle.** Hulls are lofted from cross sections, no subdivision. Smooth by angle, one default (`art/kit.py` → `SMOOTH`, 40°): edges over 40° stay hard, flatter ones are smooth, so tubes and domes look round. Balls (planets, suns) use normals straight out; rocks stay flat.
- **Few colours:** three paint channels plus gunmetal for the rest.
- **Glow is rare outside:** only engines, lasers, ore veins, shields, lamps and station windows. Never a glowing hull or neon edges. At most about 5% glow per model.
- **Low poly:** inside the triangle budget (`art.budget`); spend triangles on the outline.
- **Readable from above:** the camera looks almost straight down, so the top carries the shape. Sides show as a thin rim.
- **Machines tell their job:** cargo ships are holds and hatches, fighters guns and armour, speed ships engines. The Hush is grown, not built.
- **Muted background:** planets and suns are dull and simple. Original designs only.

### Palette (32 names, hex in `art.palette`)
Named by colour, never by use: `black ink iron hull plate metal steel pale white mint rock frost umber sand dune rust rust_dark yellow navy ocean teal moss olive violet violet_light amber warm red green cyan pink lilac`.
- A **material** (`art.materials`) is a palette colour plus a finish `[colour, glow, metal, roughness, alpha]`. A model script names materials, never colours. `tools/check/data.js` fails on a colour literal in `art/` outside `kit.py`; `art/check_model.py` fails on a colour outside the palette.
- Game-recoloured materials: `paint_1/2` and their `_dark` shades (`paint_base` is never recoloured: the base stays dark, decisions 2026-12-10), `vein`, `level_1..4`, `laser_glow`, `sun*` (`11-models.md`).
- Each species and race names four colours (hull dark to light, glow) in `species[].art`.
- **Windows:** one material `window_glass` (ink, metal 0.6, rough 0.2): dark glass that catches a glint, never lit. They sit where a crew looks out: cockpit panes on nose slopes, skylight bands on raised cabs, portholes on crew decks of the Mid classes and bigger, and on the Nano's cabin pod. Stations keep warm lit windows.

### Ship model recipe
Code `art/shipkit.py`; a class adds heights and shape (`art/fleet.py`, `fleet2.py`). Skill: `ship-model`.
1. **Plan:** the top-down plan (body, pods, fins, struts, grid, engine slots, in cells) comes from `art/plans.json` through `art/plan.js` (baked once from the old pixel art). Seen from above the model is the plan; it never moves an edge.
2. **Real size:** 1 Blender unit = 1 grid cell = 7.27 m (`art.scale.cell`), the same on every ship. Inside, human size (`art.scale`: floor height 5 m, doors, windows).
3. **Height from the floors:** the grid is a box, one floor height per floor, deck 0 at z = 0; the hull holds it with a wall all round (`FIT ... OK`).
4. **Shape, not boxes:** loft through cross sections (narrow keel, widest chine at deck 0, a ledge, a narrower upper hull). Every raised part has a job.
5. **Slots, not parts:** laser slot = anchor `laser_<n>` on a raised hexagonal mount (about 1.8 m) so the gun turns 360° (`SWING OK`); engine slot = anchor `engine_<n>` on the stern, one behind each engine tile, with a dark socket. No gun or thruster bought: dark mount top, no nozzle. Numbered front to back, left to right, like the fit screen.
6. **Paint channels:** `paint_base` (dark hull, about half the top view, never changes), `paint_1` (big second panels, about a third), `paint_2` (small accents, 5–10%); the rest is fixed (gunmetal, glass, lamps). The game works out `_dark` shades.
7. **The top first:** windows and lamps on the roof, as flat decal faces. Sides and keel plain. **The way out** (user): one sealed airlock room per ship at the hull's edge (`airlock_room`: an inner and an outer door), its outer door marked on the shoulder or ledge where it opens into space, never into a pod, wing or strut; never a roof ladder. Ladders and stairs only join decks. **Everything can be reached:** `art/check_layout.py` walks a person half a metre wide from the lab door to both sides of every door, every bed, ladder and walkway on all decks; run it after every change of a deck.
8. **Detail layer** `<ship>_detail` (vents, hatches, pipes, tanks, masts, 2–3 m each): drawn only on the player's ship, under the guns, own budget. Small ships carry about 5–8 detail triangles per cell², bigger classes 17 or less.
9. **Inside: one model per floor** (`<ship>_floor_<n>`), seen only on the Fit screen. Full-height walls, ceiling lights as `light_<kind>_<n>` anchors where people work (the game lights them in real time, Forward+, no shadows, only on the Fit screen's decks and the Lab picture; kinds in `data/lights.json`), yellow-edged grated walkways, rooms packed with equipment, furniture in the user's reference style (light grey chamfered bodies, yellow accents, thin cyan strips, fixed colours `art.materials.inside`). Every room has a job, few people. The floor tells the job from above: boards where people live, plates where they work, dark grating round machines, yellow bay lines where things are stored. Decks and furniture have no undersides (the camera is always above).
10. **The lab:** every ship has the same small lab room (`art.scale.lab`, 16 × 9 m, scaled down evenly in a narrow ship like the Nano) behind a `lab` anchor (`shipkit.place_lab`); the Lab screen shows its own bigger room, the Cellar, with every machine at each of its levels (`art/specs/lab.md`, `10-lab.md`).
11. **Plan it like a real place:** before a layout write the story in the spec (crew, what they need: beds, galley, mess, bridge seat per pilot, store). The grid never moves; rooms fill the space between grid and hull. Stations the same.
12. **Checks** (the build prints each): `PLAN`, `FIT OK`, `SWING OK`, `PAINT` shares, `LAB`, `TRIS` against `art.budget`. Then render the check sheet and look at it.

### Model spec: text first
Every model has three layers; the text is on top:
1. **Spec** `art/specs/<id>.md`: size in cells, colours by palette name, counts, heights, what is where and what never. Format: `art/specs/station_disc.md`. Ends with a `## Measured` block that `art/specfacts.py` rewrites; never edit it by hand.
2. **Code** (the family's `.py` in `art/`) builds exactly what the spec says. Spec and code disagree: the spec wins.
3. **Render** `design/renders/spec/<id>_q.webp` (3/4) and `<id>_top.webp` (game camera): `art/spec_render.py -- <id>`.
Change order: spec → code → export → render. A new model starts with its spec. The user steers on `design/models.html` (feedback per model).

### Camera and light
- **Camera:** perspective above and a little behind the ship, about 24° from straight down, fixed height, north up, player zoom by wheel or pinch.
- **The painted light, no shadow pass:** every opaque model (`GD/Model`), every pattern material (`GD/Mat/*`, so the ore rocks) and every wreck is lit in four soft steps (deep of the baked shade, shadow, middle, key from the upper left), with a rim, a brush grain, light edges and calmer lightness (`GDPaint.hlsl`; numbers: `data/light.json` → `paint`). Metal shines in its own colour. The brush is one picture made at start and sits on the model, so it turns with a ship.
- **The material pictures:** hull paint, bare metal, rock, decks and solar panels each share one grey picture of tone and wear, never colour, so paint still recolours. It takes the place of the brush's strokes and also dulls the shine where it is worn. `art/matpics.py` paints the five into one file (`Core/View/Resources/MaterialPictures.bytes`, a JPEG); which material carries which, and how strongly: `data/light.json` → `paint.pictures`.
- **The Showroom:** the Garage's and the Lab's rooms are a dark stage with one big lamp, which throws soft shadows and a round pool of light, a cool rim from behind and a floor that mirrors the room; the models in them keep the painted look. Over the Garage hang four long white tubes: even light, a gleam on hull and paint cans and four clean lines in the floor. In the Lab thin lights run up the wall seams in the colour of each third (cyan gas, amber workshop, violet research) and glow on what stands there. Two more cameras draw the room for it (from the lamp and from under the floor), only when the picture changes, and flight never pays for it; at Low quality the floor does not mirror, which saves one of the two (`Core/View/Showroom.cs`, `GDStage.hlsl`; numbers: `data/light.json` → `paint.stage`, each room's own under `rooms`).
- **The star tints it:** the first star's corona (`data/sun.json`), or a black hole's inner disc, 20%, on every screen; shadows are not tinted. The colours in the data are under a white star.
- **Grade:** a soft shoulder above 0.72 (the curve of URP's colour lookup, no pass of its own), saturation +6, a vignette, and the soft glow the player can turn off or widen (Settings).
- **Skies:** every system has its own painted sky behind the stars, one entry of `data/skies.json` by the system's id (its `look` says what it shows): the colour of empty space and up to three clouds, each filled, a hollow shell, stretched into a river or drawn as threads, with dark lanes through them. Painted once into a small picture when the system loads (`Nebula`); it stands still like the stars. It tells the place (the Wenna spin silk, the Fence is too even to be natural) and stays dim, so ships, ores and enemies stand out. The film and the model viewer show Sol's. All of them: the section Skies of the design page.
- **Wrecks** (`WreckHull.shader`) keep the look of their burn, their cooling glow and their ash; the light on them is the painted one. Soot and ash are not calmed and do not shine.
- **See-through materials** (`GD/Clear`: the lab's glass, liquids and specimen, a planet's clouds) are in the same painted light; the smoother one is, the more it shows at its rim and in its highlight. Unity's own sun, sky and reflections are not used anywhere; its lamps light only the menus' rooms.
- **Baked ambient occlusion** instead of shadows in flight: each model carries AO in its vertex colours (glTF `COLOR_0`, baked in `kit.export` with Cycles, every corner the full `ao.samples`: hull with detail, each floor, each library part). The painted light shows it as the deep step; glow is never dimmed by it.
- **Edge marks:** the green, blue and alpha of the same colour say where the sharp edges are (`art/edges.py`, the last step of `kit.export`): 0 along an edge that sticks out, 1 at the corner opposite. See-through materials have none.
- Every view that draws a model through `WorldLook.Finish` gets this: flight, Fit, Garage, Lab, the model viewer.

### Materials (the shader family `GD/Mat/*`)
- **Patterns by arithmetic:** each material is a hand-written shader whose pattern is arithmetic (`Art/Shaders/Materials`: `GDCommon.hlsl` the rules, noise, bump and the painted light of `GDPaint.hlsl`; `GDPass.hlsl` the pass; one shader a pattern). A material is one row of `Editor/MaterialSetup.cs` (shader + numbers, one row a material); never edit a `.mat`.
- **The painted look on a pattern:** the brush, the light edges and the calm work on the pattern's own colour. A material adds the size of its shine; polish mirrors the light in the same soft steps, not a picture of a sky; gems let a little light through; what glows keeps its strength and the surface under it steps back; black things (void glass, soot) are not calmed, and energy has no surface to light.
- **Works on WebGL 2, phones and Windows alike:** floats for pattern maths (half is 16 bit on phones), hashes without sin(), no sin() of a big number, no texture but the brush that every model shares, branches only on material properties, fixed unrolled loops, detail fades by its size on screen (`GDDetail`), `#pragma target 3.0`, no Shader Graph. An editmode test fails on a texture property, a shader error, or a shader no row uses. Cost: pattern shaders run 3 octaves of noise at most; check the FPS counter on a phone before a material goes on a big surface.
- **Patterns are world-sized and turn with the object** (position times the object's scale, on the plane a face looks at), so the same plate size shows on a cube, a ship and a rock. Meshes need no UVs; the baked shade (vertex colour) still multiplies the colour.
- **Look at one:** Settings → Debug → Model viewer → Materials tab: cube, sphere, torus, rock and a ship in the picked material under the game's light and grade; drag an object to turn it, drag empty space to turn all, Spin, Ship (next ship). Lamps and windows of the ship keep the game's finish. Pictures for the AI: `Unity.exe -batchmode -projectPath game -executeMethod GD.EditorTools.MaterialsShot.Run -quit` → `out/unity/materials-sheet.png`, one picture per material, `viewer-materials.png` (needs graphics, so not `tools/unity.js run`).
- **Add one:** a row in `MaterialSetup.Table` (a new look of an existing shader needs no code), then `node tools/unity.js run GD.EditorTools.DebugMenuSetup.Run`. A new shader: copy a small one (`GDToon.shader`), follow the rules above.

### Files and tools
- **Code is the source.** Models are built by Python in `art/` and rebuilt from it; nobody edits a `.blend` by hand. Spec, rules and check: skill `ship-model`.
- **Part library:** everything that repeats (furniture, equipment rows, machines, roof detail, gun, thruster, lab) is built once (`kit.part_def`) and placed as copies. Budgets count every copy.
- **Game files:** glTF binary in `game/Assets/_Game/Art/Models/<Family>/<id>.glb`; ships hold their own geometry, anchors and `part:<name>#<n>` empty nodes; `Models/parts.glb` holds each part once and the game instances them; a model may have its own library `<id>_parts.glb` beside it for parts only it uses (the lab's levels). glTF keeps material names and anchors.
- **Blender builds / the game adds:** Blender builds the 11 ships, modules, guns, thrusters, stations, rocks, ore, wrecks, salvage, species, the Hush, planets, suns. The game adds paint colours, the player's detail layer, level lamps, vein colour per mineral, engine fire, turning guns, beams, shield hits, break-ups, stars, and the GUI.
- **Check a model:** `blender -b --factory-startup -P art/check_model.py -- <id|all>` (z-fighting, clipping, normals, aograd, degenerate faces, colours outside the palette; `aograd`: a roof face of 1 cell² or more outside `b.flat()` whose baked AO would fade across it like smoke, estimated from rays: draw big roofs, plates and hull panels inside `b.flat()`; enforced on the models listed in `AOG_MODELS` (the seven fleet2 ships), `--aograd-all` lists the rest; accepted findings in `art/check_baseline.txt`, which may only shrink; `node tools/check.js` runs it when Blender is installed); render `art/render_views.py`, `review.py`, `preview.py`, `check.py`. Look at it over black and next to a ship it meets. Does it read at real size? Is glow only where it has a job?
- **Faces that flicker (z-fighting):** `--zfight-wide` checks as the player sees it (`art/zfight.py`): one colour with another baked shade, every side, the ship with guns, thrusters, detail and modules, and the gap each camera needs (`flight`, `stage` = Garage, Fit, Trade, Lab, Missions, `viewer`; `--why` names them). `node tools/check.js` runs it for the game's cameras; `--zfight-viewer` adds what only the model viewer shows. The kit lifts faces that lie in one plane inside a mesh by itself (`kit.separate`, `B.gap`); between two parts or meshes keep .004 cells yourself. The proof in pictures, on the exported models: `node tools/unity.js zfight [ids]` (OpenGL, the web build's 24-bit depth; the editor's d3d12 has finer depth and hides flight's fights).
- **Check pictures look like the game:** every render goes through `kit.studio()` and `kit.render()` (`art/kit.py` → the Unity look): EEVEE with no shadows, no ray tracing, no AO pass, no lamps, and every material on `GD_Model`, a copy of `GDPaint.hlsl` under a white star with the same brush, light edges and grade. The soft glow and the dark corners of the screen are left out; the pattern materials show their plain colour, and see-through ones get the painted light too. Only the AO bake uses Cycles. Proof: `art/unity_match.py` beside the editor's `BlenderMatchShot` (`design/renders/variants/unity-vs-blender.webp`, Unity left).
- **Iterate in dev, export final:** `GD_AO=dev` (the default of check pictures) bakes no AO: a mesh a final bake has seen gets that AO back from `out/ao-cache/`, a changed one is white. `GD_AO=final` bakes with `ao.samples`; `export.py` always bakes final and refuses `GD_AO=dev` for the game's folder. The Models page pictures: `art/spec_render.py` (final).
- **Background and fire:** a star is one art pixel (about 330 on a Full HD screen, 2% warm, one in 24 a plus-shaped glint); grit one art pixel; debris dark low-poly rocks, 12 and 18 a screen, standing still. Engine fire: a three-band tapering flame (light, cyan, see-through tip), longer with thrust, flickering by a pixel.
- PixelLab no longer draws game pictures.

## Planned
### The painted look: what is left
Everything solid is painted (Built → Camera and light). Still to do: the frame time measured on a phone.

### Models and art
- Models that exist but are not placed in the game yet: the Tesk and most of the Hush (`11-models.md`, `13-races.md`).
- The six candidate races' models are not exported into the game (`export.py -- <dir> races` would).
- `art/check_baseline.txt` shrinks to nothing as models are fixed.
- PixelLab may come back for music and for concept art that models are built from.
