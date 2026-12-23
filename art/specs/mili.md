---
id: mili
name: Mili
family: ships
code: art/fleet.py
source: art/plans.json
---
## Job
The Small All-round you fly: Mili class.

## Look
The all-rounder: a broad low armoured body holding the 3 x 3 grid, a gun pod either side on two struts (fuel left, power right; one laser slot on the roof of each pod), one engine. The lab sits in the nose, scaled to fit (S.lab_place). Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 3 m shoulder. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a dark glass cockpit on the forward slopes (`window_glass`: glossy, never lit, never blue; user, 2026-12-13), no portholes on a small ship and no windows on its pods, cyan engines. Inner grid 3 x 3 for modules, 1 floor(s), 1 engine slot(s) below it, 2 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is light on purpose (user, 2026-12-11): a quarter of the Micro's per area, so the detail layer is a cable run on each strut, one antenna and one dish and one block of machinery on the engine house.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_mili_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

## Crew and rooms (inside, floor 1; `06-art-style.md` -> Plan it like a real place)
**Story.** The all-rounder: it hauls, digs and defends itself, so it carries a bit of every trade. 57 x 48 m over its pods, one deck. Crew 8: captain and pilot on the bridge, a gunner for each of its two guns, an engineer, three hands. They work in the body and the left pod and live in the right one.

The grid (3 x 3 cells) and the engine tile never move. Beside the grid a 1 m corridor, then a 2.6 m wall with doorways and rooms 2 m deep; passages through the struts (y 0.75 and -0.88) lead into each pod (8 x 33 m inside), where a corridor runs along the inner side.
| Need | Where | What is in it |
|---|---|---|
| Bridge, 2 seats | body, left, front (y 0.95..1.6) | captain (yellow) and pilot at consoles, facing the left wall under the cockpit glass |
| Mess and galley | body, left, middle (y -0.68..0.55) | sofa, table, stools, the galley counter; the crew eats in two sittings |
| Gym | body, left, rear (y -1.56..-1.08) | a treadmill |
| Suit room | body, right, front (y 0.95..1.6) | suits, a few steps from the airlock |
| Airlock | body, right, middle (y 0.02..0.45) | a sealed chamber at the hull's edge, its inner door on the corridor |
| Gunnery, 2 seats | body, right, middle (y -0.68..-0.03) | a console for each pod's gun |
| Life support | body, right, rear (y -1.56..-1.08) | two pumps |
| Captain's cabin | right pod (y 1.46..2.1) | bed, desk, lockers |
| Two crew cabins, 8 beds, 7 taken | right pod (y 0.5..1.46 and -0.46..0.5) | two double bunks, lockers and a table each |
| Lounge | right pod (y -1.46..-0.46) | two sofas, a table, a wall of screens |
| Bathroom | right pod (y -2.1..-1.46) | shower, toilet, washstand |
| Store | left pod (y 0.14..2.1) | crates on marked bays |
| Workshop | left pod (y -0.96..0.14) | tool wall, workbench, the repair drone on its pad |
| Fuel | left pod (y -1.86..-0.96) | fuel tanks |
| Servers | either side of the lab | a rack each |
| Lab, engine room | nose, stern | the shared lab part, scaled 0.9; reactor and its control desk, transformer, coolant tanks, pumps |

**Light.** Warm in the mess and the right pod, cool where people work, teal at the engine, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.88 x 7.71 x 1.78 cells (across x along x height); lowest z -0.4, highest z 1.38.
- Triangles: 790.
- Materials by surface area: `paint_base_dark` 31%, `metal_dark` 22%, `paint_base` 15%, `paint_1_dark` 12%, `paint_1` 8%, `metal_mid` 7%, `paint_2` 2%, `metal_black` 1%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.66 x 0.64 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.20.
```
...565565...
88.667766.88
665777777566
99676..77699
77677..77677
..677...76..
66676..77666
66667..75666
665787787566
66578..87566
...585585...
.....55.....
```
Paint map of what is seen from above:
```
....b.ab....
...b.ja.b...
bd.b.ja.b.db
.gicb..bcig.
..ecj...ce..
bcbddfadcbcb
ddec....cedd
ogecb..bcegp
bd.c....c.db
...b..a.b...
.....gh.....
.....ee.....
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `paint_2`, `e` = `metal_mid`, `f` = `paint_base_dark`, `g` = `metal_dark`, `h` = `metal_black`, `i` = `window_glass`, `j` = `metal_light`, `o` = `lamp_r`, `p` = `lamp_g`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.34)
- `laser_0` at (-3.25, 1.25, 1.16)
- `laser_1` at (3.25, 1.25, 1.16)

### Lit faces (the only glow)
- `lamp_y`: 4 faces, e.g. (-2.5,0.8) (2.5,0.8) (-2.5,-0.9) (2.5,-0.9)
- `laser_glow`: 4 faces, e.g. (-3.3,2.5) (-3.2,2.5) (3.2,2.5) (3.3,2.5)
- `lamp_r`: 2 faces, e.g. (2.0,0.2) (-3.7,-1.4)
- `lamp_b`: 1 faces, e.g. (0.0,2.3)
- `lamp_g`: 1 faces, e.g. (3.7,-1.4)
- `engine_glow`: 1 faces, e.g. (0.0,-4.1)
<!-- measured:end -->
