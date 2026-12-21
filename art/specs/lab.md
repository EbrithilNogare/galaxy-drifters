---
id: lab
name: Lab
family: lab
code: art/lab.py (the room, its machines and the gas stacks of levels 1-10); the small lab inside every ship stays art/shipkit.py -> lab_machine, lab_floor, lab_room
source: the user's pick "Warm workshop" (proposals round 4, variant 01) and the lab menu "Plates on pins" (round 5); the proposals and their renders were deleted once built (2026-12-18, in git history); decisions 2026-12-15 (about 25 000 triangles, shown alone and briefly, glowing see-through liquids)
---
## Job
The room of the Lab screen (`docs/design/10-lab.md`): shown alone, briefly, from the south and above (`data/labview.json`), with a plate on a pin over every machine. It must sort itself into three jobs before the eye reads one machine: **gas** comes in from space (left), is **crafted** into cells and parts (middle), and **research** studies what you brought back (right). What you can press is big, lit and stands forward; decoration hugs the walls, is darker and never glows in a gas colour. The four collectors and their tanks show their level (1-10) by their size, and each tank's liquid shows how full it is.

## Look in one line
A workshop 18.8 x 8 m with walls 4.6 m high and the front open: a cool steel-grated gas bay of four collectors over glass tanks of glowing liquid on the left, a grey workshop with the crafter island, the queue rack and the cell store in the middle, and a warm wooden study with the research desk, the sample scanner, the specimen tube, a library and a reading corner on the right; steel pillars with a header beam between the blocks; nobody in it.

## Size
18.8 x 8 m inside (gas bay 8.4 m, workshop 4.8 m, study 5.6 m, left to right), walls 0.3 m thick on the back and both sides, 4.6 m high, floor at z = 0, centred on 0; x across, y toward the back wall; everything faces -y (the camera's side, open). The model is in cells like every model (1 cell = 7.27 m): about 2.63 x 1.18 x 0.63 cells. Triangles: at most 26 000 shown at once (`art.budget` labroom): the room about 5 200 and its machines about 3 000, a gas stack 920 at level 1 to 3 590 at level 10, so four stacks at level 10 still fit. The file holds every level of every gas, but a level's mesh is a library part (`Lab/lab_parts.glb`, the lab's own library beside lab.glb) stored once for all four gases: `art/catalog.py` counts a group marked `alts` as its biggest child.

## Layout (metres from the room's centre; x right, y toward the back wall)
| Object | Place (x, y) | What it is | Interactive |
|---|---|---|---|
| `lab_room` | 0, 0 | the shell and everything you cannot press, one mesh: the three floors (steel grating with seams in the gas bay, dark tiles in the workshop, wood planks in the study), the back and side walls (grey in the gas bay and workshop, umber wood panels in the study), a skirting with a thin light line in the block's colour (cyan, yellow, amber), the ceiling edge the ducts go into, two steel pillars with a header beam between the blocks; the floor pipes from each gas stack to the crafter's back, each with a band of its gas's colour (`gas_<gas>`); decor: a gas bottle rack, three wall gauges, a cryo cart and two yellow lane marks (gas bay), a tool wall, a stool and a parts cart (workshop), two bookcases, a ladder, the server closet behind a glass wall, a reading corner (rug, armchair, side table, floor lamp, plant), a star chart and a sconce (study) | no |
| `lab_collector_<gas>` (x4) | slots at (-8.2, 4), (-6.2, 4), (-4.2, 4), (-2.2, 4) for hydrogen, helium, neon, xenon | an empty on the back wall at floor level, the gas's slot (2 m wide, the stack in front of the wall); marked `alts`: its ten children `lab_collector_<gas>_<L>` (L = 1..10, empties at the slot) are the stack at level L, and the game shows only the one of the collector's level | yes |
| in each `lab_collector_<gas>_<L>` | the slot | `part:lab_stack_<L>`: plinth, tanks (glass, frames, marks at 1/4, 1/2, 3/4), collector (housing, fans, fins, armour, hazard band, cage, ducts, copper coil, a plate of 10 pips with the first L lit, a lamp) and the pipes from the coil to every tank; `part:lab_liquid_<L>`: the liquid of all its tanks with bubbles, origin at the liquid's foot, so the game scales its height (Unity's y) from 0 to 1 by how full the tank is; `plate_collector_<gas>_<L>`: the top centre of the collector's housing | |
| `lab_crafter` | 1.4, 0.4 | the crafter island 3 x 1.3 m: steel top, a glass fabrication chamber printing a violet part (lit plate, print head, sparks), a yellow robot arm holding a finished part, a tray of parts, a screen on an arm toward the camera, four gas pipes into its back | yes |
| `lab_rack` | -0.3, 3.7 | the queue rack on the back wall: an upright rack of five slot bays, a lamp per bay (green = a job in it), crates in three | yes |
| `lab_store` | 3.05, 3.65 | the cell store on the back wall: a cabinet with a glass door, rows of fuel cells glowing cyan | yes |
| `lab_desk` | 5.65, 3.15 | the research desk on the back wall (wood, two screens, keyboard, books, an open book, a mug, a brass desk lamp, a chair) and, 1.6 m right of it, the sample scanner (a lit pedestal, a glass bell over a glowing alien sample, a scanning ring) | yes |
| `lab_specimen` | 8.4, 2.8 | the specimen tube: a tall glass tube of green liquid with a creature floating in it, tubes to the ceiling, a small console | yes |

Each machine is its own object, its origin at its footprint's centre on the floor. Levels by gas stack (radius x height of one tank's glass, tanks): level 1 one flask 0.24 x 0.9 m, 4 two tanks, 7 three, 9 four (two rows), 10 four tanks 0.41 x 2.0 m; the housing grows from 0.86 to 1.75 m wide, one fan from level 2, two from 5, three from 9; cooling fins from 3; two ducts from 5; armour plates from 6; a hazard band from 7; a funnel on the ducts from 8; a cage of beams from 9.

## Colour and light
The look of the round-4 picture in the game's own light (no lamps: the game draws none, so the glow carries the mood). Palette materials only: steel and iron for machines (`lab_steel`, `metal*`), `lab_grate`, `tile`, `lab_wood` / `lab_wood_light` for the study, `lab_fabric` / `lab_fabric_rust`, `lab_rug`, `lab_leaf`, `lab_copper` and `lab_brass`, see-through `lab_glass` and `lab_glass_tint`. Glow only where it works: the liquids (`lab_liquid` and its surface `lab_liquid_top`, see-through) and the gas lamps and pips (`lab_gas_lit`) are white in the file and the game tints them per gas with the gas's own colour (`data/labgases.json`); the screens, the cells, the lamps (`lab_lamp`), the bubbles, the sample, the specimen (`lab_specimen`, `lab_creature`), the light lines.

## Anchors
`plate_crafter`, `plate_rack`, `plate_store`, `plate_desk`, `plate_specimen` at the top centre of each machine; `plate_collector_<gas>_<L>` in each level (above). `flow_<gas>_<n>` (n = 0..3): the corners of the gas's floor pipe, from its stack to the crafter's back, so the screen can light the flow along it. Lamps (`light_<kind>_<n>`, kinds of `data/lights.json`, no shadows; the game lights them in real time with Forward+, decisions 2026-12-18): cool over the gas bay, lab over the workshop, warm over the study (0.4 m under the ceiling), three lamp at the desk lamp, the floor lamp and the sconce, and in each level `light_gas_<gas>_<L>` in the middle of its tanks' liquid (the game tints it with the gas's colour).

## In every ship
The ships keep their own small lab (16 x 9 m, the machines of `shipkit.lab_machine`, the `lab` part and its nine plate anchors, `shipkit.place_lab`); the Lab screen no longer shows it. Its front wall stays a 1.2 m half wall (`shipkit.LAB_FRONT_WALL`).

## Never
A person, more than 26 000 triangles shown, glow on anything that does no work, a gas colour on decoration, a machine that does not face the camera (-y), a wall on the front side, a liquid that is not its own part (the game must fill it), a name other than the ones above (the game finds machines, levels and plates by name).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.67 x 1.19 x 0.7 cells (across x along x height); lowest z -0.03, highest z 0.67.
- Triangles: 15012.
- Materials by surface area: `lab_wood` 20%, `furn_dark` 19%, `metal_dark` 13%, `lab_grate` 7%, `lab_steel` 5%, `lab_wood_light` 5%, `lab_glass` 4%, `metal_mid` 4%.
- Anchors:  x1, flow_helium x4, flow_hydrogen x4, flow_neon x4, flow_xenon x4, lab_collector_helium x2, lab_collector_hydrogen x2, lab_collector_neon x2, lab_collector_xenon x2, light_cool x1, light_gas_helium x1, light_gas_hydrogen x1, light_gas_neon x1, light_gas_xenon x1, light_lab x1, light_lamp x3, light_warm x1, plate_collector_helium x1, plate_collector_hydrogen x1, plate_collector_neon x1, plate_collector_xenon x1, plate_crafter x1, plate_desk x1, plate_rack x1, plate_specimen x1, plate_store x1.
### Top view (front = top row, one character = 0.22 x 0.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.03 up in steps of 0.08.
```
888888668669
330001110255
3....8448..5
3...21113255
800021100158
```
Paint map of what is seen from above:
```
fgcffececbcf
gigjjcj.co.b
cgaggwdcvgbc
c.m.ceqolhyb
e.m.ccg..lcc
```
Key: `a` = `lab_grate`, `b` = `lab_wood`, `c` = `metal_dark`, `d` = `tile`, `e` = `metal_light`, `f` = `lab_steel`, `g` = `metal_black`, `h` = `lab_rug`, `i` = `lab_glass`, `j` = `metal`, `l` = `lab_wood_light`, `m` = `hazard`, `o` = `lab_fabric`, `q` = `mod_cargo`, `v` = `trim_yellow`, `w` = `trim_glow`, `y` = `deck`.

### Anchors (x, y, z in cells)
- `flow_helium_0` at (-0.85, 0.22, 0.01)
- `flow_helium_1` at (-0.85, 0.19, 0.01)
- `flow_helium_2` at (0.06, 0.19, 0.01)
- `flow_helium_3` at (0.06, 0.17, 0.01)
- `flow_hydrogen_0` at (-1.13, 0.22, 0.01)
- `flow_hydrogen_1` at (-1.13, 0.17, 0.01)
- `flow_hydrogen_2` at (0.03, 0.17, 0.01)
- `flow_hydrogen_3` at (0.03, 0.17, 0.01)
- `flow_neon_0` at (-0.58, 0.22, 0.01)
- `flow_neon_1` at (-0.58, 0.20, 0.01)
- `flow_neon_2` at (0.08, 0.20, 0.01)
- `flow_neon_3` at (0.08, 0.17, 0.01)
- `flow_xenon_0` at (-0.30, 0.22, 0.01)
- `flow_xenon_1` at (-0.30, 0.21, 0.01)
- `flow_xenon_2` at (0.11, 0.21, 0.01)
- `flow_xenon_3` at (0.11, 0.17, 0.01)
- `` at (0.00, 0.00, 0.00)
- `lab_collector_helium` at (-0.85, 0.55, 0.00)
- `lab_collector_helium_5` at (-0.85, 0.55, 0.00)
- `lab_collector_hydrogen` at (-1.13, 0.55, 0.00)
- `lab_collector_hydrogen_7` at (-1.13, 0.55, 0.00)
- `lab_collector_neon` at (-0.58, 0.55, 0.00)
- `lab_collector_neon_3` at (-0.58, 0.55, 0.00)
- `lab_collector_xenon` at (-0.30, 0.55, 0.00)
- `lab_collector_xenon_1` at (-0.30, 0.55, 0.00)
- `light_cool_0` at (-0.72, 0.07, 0.58)
- `light_gas_helium_5` at (-0.85, 0.47, 0.10)
- `light_gas_hydrogen_7` at (-1.13, 0.42, 0.12)
- `light_gas_neon_3` at (-0.58, 0.47, 0.09)
- `light_gas_xenon_1` at (-0.30, 0.48, 0.07)
- `light_lab_1` at (0.19, 0.07, 0.58)
- `light_lamp_3` at (0.61, 0.51, 0.14)
- `light_lamp_4` at (0.64, -0.25, 0.20)
- `light_lamp_5` at (0.55, 0.52, 0.28)
- `light_warm_2` at (0.91, 0.00, 0.58)
- `plate_collector_helium_5` at (-0.85, 0.48, 0.42)
- `plate_collector_hydrogen_7` at (-1.13, 0.48, 0.48)
- `plate_collector_neon_3` at (-0.58, 0.49, 0.36)
- `plate_collector_xenon_1` at (-0.30, 0.50, 0.30)
- `plate_crafter` at (0.19, 0.06, 0.29)
- ... and 4 more

### Lit faces (the only glow)
- `lab_bubble`: 580 faces, e.g. (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) ...
- `mod_boost_glow`: 236 faces, e.g. (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) (0.9,0.4) ...
- `light_orange`: 142 faces, e.g. (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (1.0,0.5) (1.0,0.5) (1.0,0.5) (1.1,0.5) (0.1,0.1) (0.1,0.1) ...
- `core_glow`: 127 faces, e.g. (0.3,0.5) (0.3,0.5) (0.3,0.5) (0.3,0.5) (0.3,0.5) (0.3,0.5) (0.4,0.5) (0.4,0.5) (0.4,0.5) (0.4,0.5) ...
- `lab_liquid_hydrogen`: 63 faces, e.g. (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) (-1.2,0.5) ...
- `light_blue`: 57 faces, e.g. (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) (0.9,0.5) ...
- `lab_liquid_helium`: 42 faces, e.g. (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) (-0.9,0.5) ...
- `lamp`: 27 faces, e.g. (0.0,0.5) (0.0,0.5) (0.0,0.5) (0.3,0.1) (1.2,-0.3) (1.2,-0.3) (1.2,-0.3) (1.2,-0.3) (1.2,-0.3) (1.2,-0.4) ...
- `lab_liquid_neon`: 21 faces, e.g. (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) (-0.6,0.5) ...
- `lab_liquid_xenon`: 21 faces, e.g. (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) (-0.3,0.5) ...
- `light_red`: 17 faces, e.g. (-1.3,-0.0) (-1.3,-0.0) (-1.3,-0.0) (-1.3,-0.0) (-1.3,-0.0) (-1.3,-0.0) (-1.3,-0.1) (-1.3,-0.1) (-1.3,-0.1) (-1.3,-0.1) ...
- `lab_specimen`: 15 faces, e.g. (1.1,0.5) (1.1,0.5) (1.2,0.5) (1.2,0.5) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.2,0.4) ...
- `lab_creature`: 13 faces, e.g. (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.1,0.4) (1.2,0.4) (1.2,0.4) (1.2,0.4) (1.2,0.4) ...
- `lab_lamp`: 12 faces, e.g. (0.6,0.5) (0.6,-0.2) (0.6,-0.2) (0.7,-0.2) (0.7,-0.2) (0.6,-0.3) (0.6,-0.3) (0.6,-0.3) (0.6,-0.3) (0.6,-0.3) ...
- `lab_gas_lit_hydrogen`: 8 faces, e.g. (-1.2,0.4) (-1.2,0.4) (-1.1,0.4) (-1.1,0.4) (-1.1,0.4) (-1.1,0.4) (-1.1,0.4) (-1.0,0.4)
- `gas_hydrogen`: 7 faces, e.g. (-0.6,0.2) (-0.6,0.2) (-0.6,0.2) (-0.6,0.2) (-0.6,0.2) (-0.6,0.2) (-0.5,0.2)
- `gas_helium`: 7 faces, e.g. (-0.4,0.2) (-0.4,0.2) (-0.4,0.2) (-0.4,0.2) (-0.4,0.2) (-0.4,0.2) (-0.4,0.2)
- `gas_neon`: 7 faces, e.g. (-0.3,0.2) (-0.2,0.2) (-0.2,0.2) (-0.2,0.2) (-0.2,0.2) (-0.2,0.2) (-0.2,0.2)
- `gas_xenon`: 7 faces, e.g. (-0.1,0.2) (-0.1,0.2) (-0.1,0.2) (-0.1,0.2) (-0.1,0.2) (-0.1,0.2) (-0.1,0.2)
- `lab_gas_lit_helium`: 6 faces, e.g. (-0.9,0.4) (-0.9,0.4) (-0.9,0.4) (-0.9,0.4) (-0.9,0.4) (-0.8,0.4)
- `lab_gas_lit_neon`: 4 faces, e.g. (-0.6,0.4) (-0.6,0.4) (-0.6,0.4) (-0.5,0.4)
- `trim_glow`: 4 faces, e.g. (-0.7,0.5) (-0.1,0.5) (-1.3,0.0) (-0.1,0.0)
- `trim_yellow`: 4 faces, e.g. (0.5,0.5) (0.9,0.5) (0.5,0.0) (1.3,0.0)
- `lab_liquid_top_hydrogen`: 3 faces, e.g. (-1.2,0.5) (-1.1,0.5) (-1.1,0.3)
- `lab_liquid_top_helium`: 2 faces, e.g. (-0.9,0.5) (-0.8,0.5)
- `lab_gas_lit_xenon`: 2 faces, e.g. (-0.3,0.5) (-0.3,0.5)
- `shield_glow`: 2 faces, e.g. (0.9,0.4) (0.1,0.0)
- `screen`: 2 faces, e.g. (0.8,0.5) (0.2,0.1)
- `lamp_y`: 2 faces, e.g. (0.6,0.5) (0.3,0.1)
- `lab_liquid_top_neon`: 1 faces, e.g. (-0.6,0.5)
- `lab_liquid_top_xenon`: 1 faces, e.g. (-0.3,0.5)
- `lamp_g`: 1 faces, e.g. (1.2,0.3)
<!-- measured:end -->
