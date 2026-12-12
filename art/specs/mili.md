---
id: mili
name: Mili
family: ships
code: art/fleet.py
source: design/ship-sprites.js
---
## Job
The Small All-round you fly: Mili class.

## Look
The all-rounder: a broad low armoured body holding the 3 x 3 grid, a gun pod either side on two struts (fuel left, power right; one laser slot on the roof of each pod), one engine. The lab sits in the nose, scaled to fit (S.lab_place). The crew sleep in capsules beside the grid. Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 3 m shoulder. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 3 x 3 for modules, 1 floor(s), 1 engine slot(s) below it, 2 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is light on purpose (user, 2026-12-11): a quarter of the Micro's per area, so the detail layer is a cable run on each strut, one antenna and one dish and one block of machinery on the engine house.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_mili_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.88 x 7.71 x 1.78 cells (across x along x height); lowest z -0.4, highest z 1.38.
- Triangles: 832.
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
5.677....6.5
66676..77666
66667..75666
666787787666
66678..87666
...585585...
.....55.....
```
Paint map of what is seen from above:
```
....b.ab....
...b.ka.b...
bd.b.ka.b.db
igjcb..bcigi
i.eck...ce.i
bcbddfadcbcb
ddec....cedd
igecb..bcegi
bdic....cidb
...b..a.b...
.....gh.....
.....ee.....
```
Key: `a` = `paint_base`, `b` = `paint_1_dark`, `c` = `paint_1`, `d` = `paint_2`, `e` = `metal_mid`, `f` = `paint_base_dark`, `g` = `metal_dark`, `h` = `metal_black`, `i` = `window`, `j` = `window_cool`, `k` = `metal_light`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.34)
- `laser_0` at (-3.25, 1.25, 1.16)
- `laser_1` at (3.25, 1.25, 1.16)

### Lit faces (the only glow)
- `window`: 26 faces, e.g. (-3.8,1.5) (3.8,1.5) (2.0,1.2) (-3.8,1.0) (3.8,1.0) (2.0,0.7) (-3.8,0.5) (3.8,0.5) (2.0,0.2) (-3.8,0.0) ...
- `window_cool`: 6 faces, e.g. (-2.0,1.2) (-2.0,0.7) (-2.0,0.2) (-2.0,-0.2) (-2.0,-0.7) (-2.0,-1.2)
- `lamp_y`: 5 faces, e.g. (-2.5,0.8) (2.5,0.8) (-2.5,-0.9) (2.5,-0.9) (1.5,-2.6)
- `laser_glow`: 4 faces, e.g. (-3.3,2.5) (-3.2,2.5) (3.2,2.5) (3.3,2.5)
- `lamp_b`: 1 faces, e.g. (0.0,2.3)
- `lamp_g`: 1 faces, e.g. (3.7,-1.4)
- `lamp_r`: 1 faces, e.g. (-3.7,-1.4)
- `engine_glow`: 1 faces, e.g. (0.0,-4.1)
<!-- measured:end -->
