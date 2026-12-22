---
id: lab
name: Lab
family: lab
code: art/lab.py (the room, its machines and every level); the small lab inside every ship stays art/shipkit.py -> lab_machine, lab_floor, lab_room
source: the user's pick "The Cellar" (#353, 2026-12-22) out of three layouts, after the playtest note: fill the room, bigger things to press, no chill corner, a look per level
---
## Job
The room of the Lab screen (`docs/design/10-lab.md`), seen from the south and above (`data/labview.json`). It must sort itself into three jobs before the player reads a word, show the level of every machine, and leave hardly any empty floor at the top level.

## Look in one line
A dark hall in three equal thirds: four lying tanks of glowing gas under tall collectors, the crafter between a wall of fuel cells and the queue, and a research department round a table over which the research tree floats.

## Size
18.8 x 8 m inside, three thirds of 6.27 m, walls 4.6 m high on the back and both sides, the front open; floor at z = 0, centred on 0; x across, y toward the back wall; everything faces -y (the camera). At most 26 000 triangles shown.

## Layout (metres from the room's centre; x right, y toward the back wall)
| Object | Place (x, y) | What it is |
|---|---|---|
| `lab_room` | 0, 0 | one mesh: floors, walls, light lines, pillars, the marked places machines grow into, the gas pipes, the displays' bodies |
| `lab_collector_<gas>` (x4) | -8.55 + 1.5 k, 4 | the gas's place on the wall; in it `lab_collector_<gas>_<L>` (L 1-10): `part:lab_coll_<L>`, `part:lab_tank_<L>`, `part:lab_liquid_<L>`, its plate anchor and lamp |
| the tanks | from x = -9.1 to the right, y = 1.7 - 1.55 k | one lying tank per gas, hydrogen at the back |
| `lab_store` | 0, 4 | the fuel cells on the wall: exactly as many as the store holds at its level (`data/labmachines.json`) |
| `lab_crafter` | 0, 0.7 | the crafter |
| `lab_rack` | 0, -2.4 | the queue along the front: one slot per job it takes, growing to the right |
| `lab_desk` | 5.6, -0.65 | the research table with the tree; with it the scanner, the data wall, the language booth (level 2) and the bench (level 3) |
| `lab_specimen` | 4.2, 2.25 | the creature tank, no levels |
| `screen_<id>` | beside each machine | the dark glass of a display (four gases, crafter, rack, store, desk): the game writes on it |

`lab_<machine>` of crafter, rack, store and desk is an empty with one child per level, `lab_<machine>_<L>` (L 1-5): its meshes and `plate_<machine>_<L>`. The game shows one level of each.

## Levels
- **Collector**: 2 m high and one fan at level 1, wall height and three fans at 10; copper pipes from 3, an outlet to the roof from 6, a hazard band from 8; ten pips at its foot, the first L lit.
- **Tank**: 0.32 x 2.3 m at level 1, 0.70 x 5 m at 10; rails from 4, a valve from 7, a copper hoop from 9. Rings at 1/4, 1/2 and 3/4 are its gauge.
- **Crafter**: grows by a third; a cabinet from 2, status lamps from 3, a hood from 4, ducts at 5. **Store**: 4, 10, 25, 50, 100 cells, round its display at the top level. **Queue**: 3 to 7 slots. **Research table**: wider, more of the tree, one more row of data wall.

## Colour and light
Palette materials only. The liquid and the gas lamps are white (`lab_liquid`, `lab_liquid_top`, `lab_gas_lit`): the game tints them per gas. The liquid is a part of its own, its origin at the tank's left end; the game scales it along x, its end is the piston that holds it. Lamps: `light_*` (one per third, one per tank).

## Anchors
`plate_<machine>_<L>`, `plate_specimen`, `plate_collector_<gas>_<L>`: the top of each machine. `flow_<gas>_<n>` (n = 0..3): the corners of the gas's floor pipe, from its tank to the crafter's side; no pipe crosses another. `light_<kind>_<n>`, `light_gas_<gas>_<L>`.

## In every ship
The ships keep their own small lab (`shipkit.lab_machine`, `shipkit.place_lab`); the Lab screen does not show it.

## Never
A person, a chill corner, glow on anything that does no work, a gas colour on decoration, a machine that does not face the camera, a wall on the front side, a tank, queue or research table at level 1 without its marked place.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.67 x 1.18 x 0.66 cells (across x along x height); lowest z -0.03, highest z 0.63.
- Triangles: 7904.
- Materials by surface area: `furn_dark` 32%, `metal_dark` 20%, `lab_steel` 10%, `lab_glass` 5%, `lab_grate` 5%, `tile` 5%, `tile_engine` 5%, `metal_black` 5%.
- Anchors:  x1, flow_helium x4, flow_hydrogen x4, flow_neon x4, flow_xenon x4, lab_collector_helium x2, lab_collector_hydrogen x2, lab_collector_neon x2, lab_collector_xenon x2, lab_crafter x2, lab_desk x2, lab_rack x2, lab_store x2, light_cool x2, light_gas_helium x1, light_gas_hydrogen x1, light_gas_neon x1, light_gas_xenon x1, light_lab x1, plate_collector_helium x1, plate_collector_hydrogen x1, plate_collector_neon x1, plate_collector_xenon x1, plate_crafter x1, plate_desk x1, plate_rack x1, plate_specimen x1, plate_store x1.
### Top view (front = top row, one character = 0.22 x 0.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.03 up in steps of 0.07.
```
988998899889
322224406633
222223333330
222221121244
910221102239
```
Paint map of what is seen from above:
```
dddddheddh..
dgddkdd.ddvn
dgbfqhaqfcfd
tgfdefedffsj
xgfddrf.?ees
```
Key: `a` = `tile`, `b` = `lab_grate`, `c` = `tile_engine`, `d` = `metal_dark`, `e` = `metal_light`, `f` = `metal_black`, `g` = `lab_glass`, `h` = `lab_steel`, `j` = `lab_fabric`, `k` = `metal`, `n` = `shield_glow`, `q` = `furn_yellow`, `r` = `hazard`, `s` = `trim_yellow`, `t` = `lab_liquid_neon`, `v` = `light_blue`, `x` = `lab_liquid_xenon`.

### Anchors (x, y, z in cells)
- `flow_helium_0` at (-0.56, 0.02, 0.01)
- `flow_helium_1` at (-0.41, 0.02, 0.01)
- `flow_helium_2` at (-0.41, 0.11, 0.01)
- `flow_helium_3` at (-0.17, 0.11, 0.01)
- `flow_hydrogen_0` at (-0.56, 0.23, 0.01)
- `flow_hydrogen_1` at (-0.42, 0.23, 0.01)
- `flow_hydrogen_2` at (-0.42, 0.13, 0.01)
- `flow_hydrogen_3` at (-0.17, 0.13, 0.01)
- `flow_neon_0` at (-0.56, -0.19, 0.01)
- `flow_neon_1` at (-0.40, -0.19, 0.01)
- `flow_neon_2` at (-0.40, 0.09, 0.01)
- `flow_neon_3` at (-0.17, 0.09, 0.01)
- `flow_xenon_0` at (-0.56, -0.41, 0.01)
- `flow_xenon_1` at (-0.39, -0.41, 0.01)
- `flow_xenon_2` at (-0.39, 0.06, 0.01)
- `flow_xenon_3` at (-0.17, 0.06, 0.01)
- `` at (0.00, 0.00, 0.00)
- `lab_collector_helium` at (-0.97, 0.55, 0.00)
- `lab_collector_helium_5` at (-0.97, 0.55, 0.00)
- `lab_collector_hydrogen` at (-1.18, 0.55, 0.00)
- `lab_collector_hydrogen_7` at (-1.18, 0.55, 0.00)
- `lab_collector_neon` at (-0.76, 0.55, 0.00)
- `lab_collector_neon_3` at (-0.76, 0.55, 0.00)
- `lab_collector_xenon` at (-0.56, 0.55, 0.00)
- `lab_collector_xenon_1` at (-0.56, 0.55, 0.00)
- `lab_crafter` at (0.00, 0.10, 0.00)
- `lab_crafter_3` at (0.00, 0.10, 0.00)
- `lab_desk` at (0.77, -0.09, 0.00)
- `lab_desk_3` at (0.77, -0.09, 0.00)
- `lab_rack` at (0.00, -0.33, 0.00)
- `lab_rack_3` at (0.00, -0.33, 0.00)
- `lab_store` at (0.00, 0.55, 0.00)
- `lab_store_3` at (0.00, 0.55, 0.00)
- `light_cool_0` at (-0.85, 0.07, 0.58)
- `light_cool_2` at (0.85, 0.07, 0.58)
- `light_gas_helium_5` at (-1.06, 0.02, 0.09)
- `light_gas_hydrogen_7` at (-1.03, 0.23, 0.11)
- `light_gas_neon_3` at (-1.09, -0.19, 0.08)
- `light_gas_xenon_1` at (-1.13, -0.41, 0.07)
- `light_lab_1` at (0.00, 0.07, 0.58)
- ... and 9 more

### Lit faces (the only glow)
- `light_orange`: 246 faces, e.g. (0.5,0.5) (0.5,0.5) (0.6,0.5) (0.7,0.5) (0.8,0.5) (0.8,0.5) (0.9,0.5) (0.9,0.5) (1.1,0.5) (1.1,0.5) ...
- `core_glow`: 181 faces, e.g. (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) ...
- `lab_bubble`: 140 faces, e.g. (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) (0.5,0.4) ...
- `shield_glow`: 122 faces, e.g. (1.1,0.3) (-0.1,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) ...
- `light_blue`: 97 faces, e.g. (0.5,0.5) (0.5,0.5) (0.6,0.5) (0.7,0.5) (0.8,0.5) (0.8,0.5) (0.9,0.5) (0.9,0.5) (1.0,0.5) (1.1,0.5) ...
- `mod_boost_glow`: 63 faces, e.g. (0.6,0.4) (0.5,0.3) (0.5,0.3) (0.5,0.3) (0.5,0.3) (0.5,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) ...
- `trim_glow`: 33 faces, e.g. (-0.9,0.5) (-0.9,0.5) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.7,0.1) (0.8,0.1) (0.8,0.1) (0.8,0.1) ...
- `lab_specimen`: 21 faces, e.g. (0.5,0.4) (0.5,0.4) (0.6,0.4) (0.6,0.4) (0.7,0.4) (0.5,0.3) (0.5,0.3) (0.5,0.3) (0.6,0.3) (0.7,0.3) ...
- `trim_yellow`: 19 faces, e.g. (0.9,0.5) (0.9,0.5) (0.7,0.2) (0.9,0.2) (0.5,0.0) (1.0,0.0) (1.3,0.0) (0.5,-0.2) (1.0,-0.2) (1.1,-0.2) ...
- `lamp`: 16 faces, e.g. (0.5,0.5) (0.5,0.5) (0.7,0.5) (0.7,0.5) (0.8,0.5) (0.8,0.5) (0.9,0.5) (0.9,0.5) (1.0,0.5) (1.1,0.5) ...
- `screen`: 13 faces, e.g. (0.5,0.5) (0.5,0.5) (0.7,0.5) (0.7,0.5) (0.8,0.5) (0.8,0.5) (0.9,0.5) (0.9,0.5) (1.1,0.5) (1.1,0.5) ...
- `lab_creature`: 13 faces, e.g. (0.5,0.3) (0.5,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) (0.6,0.3) ...
- `lab_liquid_helium`: 12 faces, e.g. (-1.1,0.1) (-1.1,0.1) (-1.1,0.1) (-1.1,0.0) (-1.1,0.0) (-1.1,-0.0) (-1.1,-0.0) (-1.1,-0.0) (-1.1,-0.0) (-1.1,-0.0) ...
- `lab_liquid_hydrogen`: 12 faces, e.g. (-1.0,0.3) (-1.0,0.3) (-1.0,0.3) (-1.0,0.3) (-1.0,0.3) (-1.0,0.2) (-1.0,0.2) (-1.0,0.2) (-1.0,0.2) (-1.0,0.2) ...
- `lab_liquid_neon`: 12 faces, e.g. (-1.2,-0.1) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) (-1.2,-0.2) ...
- `lab_liquid_xenon`: 12 faces, e.g. (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) (-1.2,-0.4) ...
- `lab_gas_lit_hydrogen`: 10 faces, e.g. (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) (-1.2,0.4) ...
- `lab_gas_lit_helium`: 7 faces, e.g. (-1.0,0.4) (-1.0,0.4) (-1.0,0.4) (-1.0,0.4) (-1.0,0.4) (-1.0,0.4) (-1.0,0.4)
- `lamp_g`: 5 faces, e.g. (0.6,0.2) (0.8,-0.4) (0.8,-0.4) (0.8,-0.4) (0.8,-0.4)
- `lab_gas_lit_neon`: 4 faces, e.g. (-0.8,0.4) (-0.8,0.4) (-0.8,0.4) (-0.8,0.4)
- `lab_liquid_top_helium`: 2 faces, e.g. (-1.2,0.0) (-1.0,0.0)
- `lab_liquid_top_hydrogen`: 2 faces, e.g. (-1.2,0.2) (-0.8,0.2)
- `lab_liquid_top_neon`: 2 faces, e.g. (-1.2,-0.2) (-1.1,-0.2)
- `lab_gas_lit_xenon`: 2 faces, e.g. (-0.6,0.5) (-0.6,0.4)
- `lab_liquid_top_xenon`: 2 faces, e.g. (-1.2,-0.4) (-1.2,-0.4)
- `lab_gas_lit_helium.001`: 1 faces, e.g. (-0.8,0.0)
- `lab_gas_lit_hydrogen.001`: 1 faces, e.g. (-0.7,0.2)
- `lab_gas_lit_neon.001`: 1 faces, e.g. (-0.8,-0.2)
- `lab_gas_lit_xenon.001`: 1 faces, e.g. (-0.9,-0.4)
- `lamp_y`: 1 faces, e.g. (0.1,0.1)
<!-- measured:end -->
