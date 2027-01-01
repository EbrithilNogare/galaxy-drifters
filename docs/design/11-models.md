# §art — Model sheet: every model besides the human ships

What every other 3D model looks like, how big it is, what the game does with it. Rules shared by all models and the human ships' recipe: `06-art-style.md`. Numbers (sizes, budgets): `design/gdd-data.js` → `art.models`, `art.budget`. Code: `art/`, one file per family (Files, below). Pictures of any model: `design/renders/spec/<id>_q.webp` and `<id>_top.webp`.

![Shield module 2x2](../../design/renders/spec/module_shield_2x2_q.webp)
![Earth](../../design/renders/spec/planet_terran_q.webp)
![Hush warship](../../design/renders/spec/hush_warship_q.webp)

## Built
Every model below exists as a `.glb` in `game/Assets/_Game/Art/Models/<Family>/`. **In game** marks what the game places today.

Every ship leans into its turn like a plane and stands upright again when it flies straight (`Lean.cs`; only to be looked at).

### One world, three makers
| Maker | Shape rule | Colours | Lights |
|---|---|---|---|
| **People** (Earth's companies) | Plates on gunmetal frames, hexagon sockets; everything is a tool | Dark paint, gunmetal, hazard yellow, rust orange | Dark glass windows, warm window dashes on stations, lamps, cyan engines |
| **Aliens** (Krett, Wenna, Oolm, Tesk) | One shape rule per species (`species[].look`); no windows, no hazard stripes, no hexagon sockets | The species' three hull colours (`species[].art`) | Only the species' glow |
| **Nature** (rocks, planets, suns, black holes) | No straight edges, no symmetry; faceted lumps | Muted greys and earth colours | Only ore veins, suns, the black hole's disc |
The **Hush** borrows pieces of other makers. The **Sunlighters** are the one maker with perfect geometry.

### Size and shared rules
- 1 Blender unit = 1 grid cell = 7.27 m for every model in the play plane. On a Full HD screen a cell is about 20 px. Ore piece, salvage, drop 0.2–0.5 cells; module 1×1 to 2×2; rock 2/3/4; human ships 3 (Nano) to 14 (Max); alien scout/worker/warship/carrier/boss 4/7/12/16/22; station 105–150; black hole 30; Sunlighter base 200. Planets and suns are not to scale.
- **Origin and axes:** middle at 0, front +Y, up +Z, play plane z = 0. Anything that turns (guns) turns round its origin.
- **Anchors** (empty nodes): `laser_<n>`, `engine_<n>`, `light_<kind>`, `dock` (where a station's buttons appear), `berth`, `pickup`, `lab`. Numbered front to back, left to right.
- **Swapped colours** by material name: `paint_1/2` and `paint_base` (the roof, only under a player's paint), `vein` (the mineral's colour), `level_1..4` (module lamps: the first <level> lit), `laser_glow`, `sun/sun_hot/sun_dark` (tinted by `stars[].color`).
- One glow per model. Rocks, wrecks and the Hush are built from a seed.

### Gear (in game)
Only the player's ship keeps its decks in memory; NPC ships are drawn from outside and get no deck layers (`ModelParts.Fill(..., decks: false)`). Modules show inside the ship (Fit); guns and thrusters sit on the ship's anchors and show in flight only where a module is fitted.
- **Module:** a room-sized machine bolted to a skid of its cells (1×1, 1×2, 2×2), at most 0.65 cell tall, told apart from above by its outline: it wears its category colour (`mod_<category>`) on gunmetal, one glow at most. Every skid is painted in that colour on its sides and along its edge, and has a hexagonal lock in its corners and a control desk at the front-left corner with 4 large lamps for the level. An engine carries its lamps on top of the machine, where nothing hides them. A bigger mark is one bigger, more complete machine, never copies of the small one; M4 has its own 2×2 model (`_2x2_m4`). Each model: `art/specs/module_*.md`.
  - **Generator** (a hexagon): reactor drum and battery cells → plus cooler and bus bar → a ring reactor of six coil housings → a double ring.
  - **Shield** (a dome with three arms): emitter dome on three capacitor pylons → plus a capacitor bank → one big projector with finned pylons → a two-stage dome on six pylons.
  - **Cargo** (rows of rectangles): containers in a rack with one bay empty → two rows under a hoist → a yard under a bridge crane → a closed automated store with a stacker crane.
  - **Repair Bot** (asymmetric): a drone on its hexagonal pad, a folded welding arm, a rack of spare plates. **Pickup Booster** (a square): a stepped hopper, a tractor coil on each corner, a chute.
- **Guns** turn 360° on the hexagonal mount. Laser (`gun_laser`): the twin cannon. **Thruster:** each mark is another engine inside the hull, reaching the stern wall (M1 rocket, M2 one turbine, M3 two turbines, M4 ring drive); outside only its short nozzle shows, mounted by the game, which draws the fire. No bolt models: lasers are beams.

### Rocks and ore
- Rock with ore: a faceted stone with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`; the game sets the mineral's colour), 2/3/4 cells for richness x1/x1.5/x2, anchor `pickup` on top. The look comes from `data/resources.json` `look`, model `ore_<look>_<cells>`. Drawn for one ore, with shader materials (`art/ores.py`):
  - Copper **Copper tree** (`ore_tree_*`): a small stone, short copper trees all round it, green-blue tips;
  - Aurelite **Honeycomb** (`ore_comb_*`): hexagon cells with gold rims, most full of light, some empty;
  - Cryonite **Blue ice** (`ore_ice_*`): a few big frosted blocks, small stones frozen in;
  - Iron **Molten boulder** (`ore_boulder_*`): a black crust over red-hot metal that slowly moves, smaller lumps melted into its side;
  - Pyrax **Black glass knives** (`ore_knives_*`): long blades of volcanic glass with green sparks round a hot heart;
  - Voidglass **The held eye** (`ore_eye_*`): a smooth ball of black glass with a sky of its own, held by stone claws;
  - Cobalt **Split nodule** (`ore_nodule_*`): a plain round stone cracked in two, a comb of crystals standing in the crack;
  - Rose Quartz **Quartz rose** (`ore_rose_*`): curved crystal leaves in rings round a bright heart, no stone;
  - Titanium **Rutile star** (`ore_star_*`): six bundles of bright metal blades in a six-pointed star, no stone;
  - Nexium **Held together by light** (`ore_burst_*`): shells of a broken stone round a ball of light.
- A model's material named like a row of `Editor/MaterialSetup.cs` (`basalt`, `ore_*`) becomes that shader material (`LookSetup.Materials`), shared by all rocks; after a new row run `MaterialSetup.Run`, then `LookSetup.Materials`.
- Three plain stones (`stone_a/b/c`) are what a picked-up rock breaks into.
- Ore piece: a crystal shard (0.3 cell) that flies to the ship.

### Loot (in game)
- **Wreck:** no model of its own: the ship's, burnt out by a shader (`04-combat-death.md` → Wrecks and loot). `wreck_fresh` stands in for a ship that was never drawn. `wreck_old` (dark) is for old finds, not placed.
- **Salvage:** a sealed hexagonal canister (0.4 cell) with a band in the tier's colour and a gold ring.
- **Fuel cell** (`fuel_cell`, 1 cell, in the game: a jump on the Missions table): a star held by six steel ribs on a heavy foot, the lid an open ring. The game draws the star itself with a shader, plasma that flows and drifts from cyan through violet to gold (`Core/View/CellStar.cs`).
- Alien drops (0.4 cell, the species' glow): Krett Teeth a curved fang, Wenna Silk a wound cocoon, Oolm Gel a blob in a membrane, Tesk Glyphs a tablet of nested squares. Not placed.

### Human NPC ships (in game, Sol)
One family (`art/crew.py`, `data/crews.json` maps class to model): the ship language of the player's classes but its own livery and silhouettes, in khaki panels (`crew_1`) and hazard-yellow bands (`crew_2`), never the player's paint channels. Hull only: anchors, no floors.
- **Miner** (10.3 cells, the Mining crew): broad flat hull, a drill drum and yellow grab jaws, three ore bins.
- **Hauler** (7 cells, Micro and Mili traffic): spine, cab, six containers on racks, no guns.
- **Patrol** (8 cells, the Max Fighter pilots): narrow arrowhead, dark canopy, amber light bar, two gun sponsons.

### Human stations
Harbour first: from above it must read "land here". 150 cells (Earth Station 105), more than a screen; ships fly over, so it lies under the play plane (top at z = −1.5). Every look has a **dock**: a flat landing deck of at least 20 cells (a Max Transporter fits) with runway lights, anchor `dock`; around it a tower, hab blocks, cranes, containers, tanks, radiators, solar wings, masts. Concrete grey (`station_*`), rust trim.
- **Hoop** (`station_hoop`, in game as Earth Station, 105 cells): a tunnel ring with rooms, tanks and solar bays on it, an inner hexagon of tunnel round the landing deck, two white air-filled sports halls, one gate. The deck has a hexagonal opening with a lit shaft under it; the anchor `hatch` stands at the opening's first corner, so its distance and direction from `dock` say how large the opening is and how it is turned. The game closes the opening of every model with this anchor with a field of tiles made by code; the model must also be named in `data/hatch.json`. Passages join every place people use, pipes the tanks, thin cables the solar panels.
- **Sunflower** (`station_sunflower`, in game as Rime Station, 139 cells): a field of solar cells inside a ring of rooms, a small hexagonal deck in the middle, a channel to the gate in the west, twenty rooms on the ring.
- **Miners' Town** (`station_town`, in game as Adit Station, 147 cells): a round street with homes on both sides of it, a roof of solar panels outside, in the middle the deck and an ore yard with a belt into the crusher hall.
- **Mast** (`station_mast`, in game as Riddle Station, 153 cells): a long truss with twelve solar wings through a ring of rooms, a great relay dish on the far side, a hospital with a lit cross.
- **Gatehouse** (`station_gate`, in game as Stile Station, 137 cells): two long walls of rooms, the border guard in one and the families in the other, a lane of green and red lights between them, a yellow scanner across its entrance.
- **Snail** (`station_snail`, in game as Harrow Station, 159 cells): one corridor that winds outward in more than two turns, dark old homes round the deck, new ones with solar cells outside, bare ribs at the open end.
- **Disc** (`station_disc`), **Open Docks** (`station_piers`), **Twin Ring** (`station_rings`): built, not placed.

### Station screens' rooms and robots (built, not placed yet)
Rooms open to the camera: a back wall and two side walls turned 45 degrees back, no ceiling, nobody in them; every part the screen moves or overlays is its own object.
- **Garage, Dry dock** (`place_garage`): a hazard-striped dock for any ship (130 x 100 m), four clamp cradles, a gantry crane (bridge, trolley, hook), three huge monitors on the back wall (faces for canvases), a control booth on the left wall, the paint wall (a board with 18 sprayed splashes) with its monitor on the right wall.
- **Trade, Crane line** (`place_trade`, in the game: the Trade screen): the open bay door of a station seen from inside. Eight platforms (`trade_lift_<n>`, `item_<n>` for the module) hang on cables in two rows, the back row higher, each with a yellow freight plate (`trade_plate_<n>`) for its name and price; above them the dock's crane with idle hooks, at the sides the door's jambs and galleries, behind it stars (`trade_stars`). The game hangs the planet of the system far behind it, the whole ball (in Sol `globe_terran`, the space view's Earth made finer).
- **Achievements, Shift tags** (`place_tags`, in the game: the Achievements screen): a ribbed station wall with lockers and helmets, and the single pieces the game builds the board from: the panel, the yellow beam, a rail, a hook, a clip, a tall and a wide tag, and the empty place behind each.
- **Missions, Holo table** (`table_holo`, in the game: the Missions screen): a round projector table, 10 m across, on a grating floor with an arc of equipment racks behind; the game draws the hologram over its anchor `holo`.
- **Repair robots:** an arm (`robot_arm`, one object per joint) and a hexagonal drone with four ducted fans (`robot_drone`).

### Space (in game, as backdrop)
Dull and simple so ships and rocks stand out.
- **Sun:** in game a shader disc (`data/sun.json` look, `GD/Sun`: white-hot core, yellow-orange rim, corona), not a model. The faceted `sun_star` ball (three shade patches, tinted by the star) exists but is not placed.
- **Planets:** faceted balls with flat colour patches, no textures: rocky (Mars-like), terran (Earth with the real continents as faces, turned so Africa and Europe face the camera, clouds, ice caps), gas (bands and a storm), moon. A ringed gas ball exists, not placed.
- **Stars of their own:** every system outside the Milky Way has its own star, drawn by the same shader from its look in `sun.json`. Ember Reach: Kilns a blue giant, Trikk an orange giant, Kett twin stars, Skarr a red giant, the Burn a dying star that throws off two shells (`shells`), Wehla a pearl star with arches of glowing threads on its rim (`loops`), Ulwen a white dwarf, Senn a pale yellow star. In Shroud, Tessar has a deep-orange star inside the ring the Tesk are building (`ringwork_half`): a great square turned on its corner, half of it finished blocks, then bare frames, then only lit pegs where the rest will stand. Setik has a clear-yellow star inside the finished one (`ringwork_whole`): the great square whole, and a slimmer straight square inside it that touches the middle of each side. The Scar has a pulsar: a small blue-white disc with two thin beams from its poles (`beams`) that sweep round once in 8 seconds (`beamSeconds`, never under 6). Their light never changes, only their direction, and it is a picture only.
- **Black hole** (backdrop `hole_black`: the Drain, the Swallow, the Leaving): the shader `GD/Hole`, not a model. Light bends round it as it really does (`HoleDisc.cs` works the paths out once into a table), so the glowing disc is seen in front, over and under the shadow, brighter on the side that turns toward you. The stars and the painted sky behind bend round it too (`Lens.hlsl`).

- **Burned-out stars** (`sun_burnt`, the Hollow): a model, not a shader. A black shell of thick plates with ember light in its cracks, one side torn open toward the camera, a last coal deep inside. The game darkens the shell and raises the light of the cracks and the coal before a swarm comes (`BurntStars.cs`).

### Aliens, the Hush, the Sunlighter base (built; the base stands in the Fence, the rest not placed)
- Each species has 5 ships (scout, worker, warship, carrier, boss) and a station, from one shape rule in code; no insides; guns part of the hull; `laser_`/`engine_` anchors.
  - **Krett** (built, Ember): triangles and blades of pale crystal over a dark core, accent only in thin seams.
  - **Wenna** (grown, Ember): rocks bound by threads, web membranes, glowing knots.
  - **Oolm** (grown, Shroud): soft hexagonal bells with skirts and strips, a dim core.
  - **Tesk** (built, Shroud): diamonds stepped up like pyramids, symmetric, square accent windows.
- **The Hush:** other ships stuck together: wreck chunks fused by dark violet growth (`hush_body`), pink glow at the joints (`hush_glow`). Drone and worker (both fly in the Hollow), warship, carrier, the Hive boss. The two are also cut into the pieces they fall apart into (`ApartModels.asset`, made by `ApartSetup`; run it again when one of the models changes).
- **The Sunlighter base** (200 cells): nested hexagonal rings and monolith slabs, aligned and floating apart, a dark well in the middle; pale stone (`sl_stone*`), one cold white line (`sl_glow`). No windows or doors: they were never your size. **Their ring round the Leaving's hole** (`ringwork_broken`, 80 cells): twelve exact sides, a monolith on each pointing at the hole, three sides torn away.

### Files (`art/`)
`catalog.py` (the model list), `gear.py`, `rocks.py`, `loot.py`, `stations.py`, `space.py`, `aliens.py`, `hush.py`, `crew.py`, `places.py`, `race_<id>.py`, `review.py` (check sheet), `check_model.py`, `render_views.py`, `export.py` (writes the `.glb` files, copies of library parts as `part:` nodes). To improve a model change its family file and render again; to add one register it in `catalog.py` and write its spec first (`06-art-style.md`).

## Planned
- **Stars to come,** each built with its system. The Halo: the Threshold a black hole with two whole rings, the Berth a red star in a shell with holes, the Even a white star in three exact rings, the Halo a shell in perfect order, the Still a star that was moved and drags a tail, the Plain no star, only points of light in exact rows.
- Placing the alien (the Krett and Wenna stations stand in the Kilns), Hush and Sunlighter models when their galaxies are built (M5–M10), black holes in each galaxy, the other station looks as the owners' stations.
- Alien modules on the same base plate with the species' shape (`09-world.md`).
- Other races: `13-races.md`.
- Possible new models: ambient old wrecks in space, plain rocks as field filler.
