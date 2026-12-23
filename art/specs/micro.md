---
id: micro
name: Micro
family: ships
code: art/fleet.py
source: art/plans.json
---
## Job
The Small Starter you fly: Micro class.

## Look
The tug: a broad armoured body holding the 2 x 3 grid, a pod either side welded to its flank (fuel left, power right), a grabber arm on a strut in front of each pod, one gun on a plate in the middle of the roof, one engine. The lab sits in the nose, scaled to fit. Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a dark glass cockpit on the forward slopes (`window_glass`: glossy, never lit, never blue; user, 2026-12-13), no portholes on a small ship and no windows on its pods, cyan engines. Inner grid 2 x 3 for modules, 1 floor(s), 1 engine slot(s) below it, 1 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is light on purpose (user, 2026-12-11): the detail layer is one block of machinery on the engine house, a cable run on each strut, one antenna and one dish.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_micro_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

## Crew and rooms (inside, floor 1; `06-art-style.md` -> Plan it like a real place)
**Story.** A tug. It drags wrecks and rocks home with its two grabber arms and is away for weeks. 44 x 48 m over its pods, one deck. Crew 6: the captain, a pilot and an arm operator on the bridge, an engineer and two hands for the store and the workshop. Work is in the body and the left pod, home is the right pod.

The grid (2 x 3 cells) and the engine tile never move. Beside the grid a 1 m corridor, then a 2.6 m wall with doorways and rooms 3 m deep; a passage at y -0.55 leads into each pod (7 x 18 m inside).
| Need | Where | What is in it |
|---|---|---|
| Bridge, 3 seats | body, left, front (y 0.72..1.6) | three seats with consoles facing the left wall under the cockpit glass: pilot, captain (yellow), arm operator |
| Mess and galley for 6 | body, left, middle (y -0.36..0.66) | sofa for three, a table with three stools, the galley counter |
| Gym | body, left, rear (y -1.56..-0.74) | treadmill, weight bench |
| Airlock lobby | body, right, front (y 0.72..1.6) | the airlock at the hull's edge, suits beside it |
| Workshop | body, right, middle (y -0.36..0.66) | tool walls, a workbench |
| Life support | body, right, rear (y -1.56..-0.74) | two pumps, pipes |
| Captain's cabin | right pod, front (y 0.1..0.6) | a bed, a desk, lockers |
| Crew cabin, 5 of its 6 beds taken | right pod, middle (y -1.2..0.12) | three double bunks, lockers, a table for four |
| Bathroom | right pod, rear (y -1.84..-1.2) | shower, toilet, washstand |
| Store | left pod, front (y -0.95..0.6) | crates on marked bays |
| Fuel | left pod, rear (y -1.84..-0.95) | two fuel tanks |
| Servers | either side of the lab | a rack in each corner |
| Lab, engine room | nose, stern | the shared lab part, scaled 0.9; reactor and its control desk, transformer, coolant tanks, pumps |

**Light.** Warm in the mess and the right pod, cool where people work, teal at the engine, red in the airlock. Boards on the floor where people live, plates where they work, grating round machines, yellow bay lines where things are stored.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6 x 7.52 x 1.87 cells (across x along x height); lowest z -0.4, highest z 1.47.
- Triangles: 754.
- Materials by surface area: `paint_base_dark` 27%, `metal_dark` 26%, `paint_base` 16%, `paint_1_dark` 11%, `paint_1` 8%, `metal_mid` 6%, `paint_2` 2%, `paint_2_dark` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.6 x 0.63 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.21.
```
4.552255.4
44.6666.44
5566886655
..6677665.
6666996666
..669966..
..666666..
..........
6667..7666
.567..765.
..575575..
....55....
```
Paint map of what is seen from above:
```
e....a...e
e.c..a.c.e
e.cbiabc.e
d.hbddbc.d
ebcbgdbcbe
..he...h..
cbcbeabcbc
...b..bc..
ebcb..bcbe
..c.ba.c..
....gg....
....dd....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `paint_2`, `g` = `metal_dark`, `h` = `window_glass`, `i` = `metal_light`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.34)
- `laser_0` at (0.00, 0.30, 1.25)

### Lit faces (the only glow)
- `lamp_y`: 4 faces, e.g. (-2.7,3.3) (2.7,3.3) (-2.6,1.2) (2.6,1.2)
- `lamp_r`: 2 faces, e.g. (1.7,1.2) (-2.7,0.3)
- `laser_glow`: 2 faces, e.g. (-0.1,1.5) (0.1,1.5)
- `lamp_b`: 1 faces, e.g. (0.0,1.5)
- `lamp_g`: 1 faces, e.g. (2.7,0.3)
- `engine_glow`: 1 faces, e.g. (0.0,-4.1)
<!-- measured:end -->
