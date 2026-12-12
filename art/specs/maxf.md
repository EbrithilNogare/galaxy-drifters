---
id: maxf
name: Max Fighter
family: ships
code: art/fleet.py
source: design/ship-sprites.js
---
## Job
The Max Fighter you fly: Max Fighter class.

## Look
A gun platform: a long armoured body holding the grid, four gun pods on struts with four guns each (16 laser slots), 4 engine slots. The lab fills the nose of deck 1; the bridge is not a window but the sensors and screens of the crew. Body stations: y -> (keel z, chine z, upper hull half width, roof z). The upper hull pinches in at the waist between the pods and rises at the stern into the engine house. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 4 x 7 for modules, 2 floor(s), 4 engine slot(s) below it, 16 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`). Roof machinery is half of what it was (user, 2026-12-11): the detail layer holds half the machinery fields' density, one cable run on each strut and one antenna.

## Lab anchors
Floor 1 carries the `lab` anchor (its scale is the lab's scale here) and, next to it, the nine plate anchors of the lab model (`plate_collector_hydrogen|helium|neon|xenon`, `plate_crafter`, `plate_desk`, `plate_store`, `plate_rack`, `plate_specimen`, each named `<name>_0_maxf_floor_0` in the glb) at the top centre of each machine, and `light_lab` x2. The lab's south wall is a 1.2 m half wall so the tilted Lab screen sees in (`art/specs/lab.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.75 x 13.62 x 2.72 cells (across x along x height); lowest z -0.52, highest z 2.2.
- Triangles: 2378.
- Materials by surface area: `paint_base_dark` 28%, `metal_dark` 23%, `paint_base` 13%, `paint_1` 10%, `metal_mid` 9%, `paint_1_dark` 8%, `paint_2_dark` 5%, `paint_2` 2%.
- Anchors: engine x4, laser x16.
### Top view (front = top row, one character = 1.15 x 1.14 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.52 up in steps of 0.30.
```
442.3663.244
777.6006.777
777.6996.777
777778877777
777778877777
...678876...
777678876777
777778877777
777888888777
77788..88777
777386683777
4....66....4
```
Paint map of what is seen from above:
```
.....aa.....
cbc.daad.cbc
g.gcakaacg.g
cbdab.abadbc
cbcab.abacbc
...dbeabd...
...mbiibm...
cbcab.abacbc
cbcdbeabdcbc
ddda.ba.ad.d
cbcda.aadcbc
.....dd.....
```
Key: `a` = `paint_base`, `b` = `paint_1`, `c` = `paint_1_dark`, `d` = `metal_mid`, `e` = `paint_base_dark`, `g` = `metal_dark`, `i` = `paint_2`, `k` = `metal_light`, `m` = `lamp_y`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -5.20, 1.03)
- `engine_1` at (-0.50, -5.20, 0.34)
- `engine_2` at (0.50, -5.20, 1.03)
- `engine_3` at (0.50, -5.20, 0.34)
- `laser_0` at (-6.20, 4.75, 1.67)
- `laser_10` at (4.50, -1.85, 1.67)
- `laser_11` at (6.20, -1.85, 1.67)
- `laser_12` at (-6.20, -3.95, 1.67)
- `laser_13` at (-4.50, -3.95, 1.67)
- `laser_14` at (4.50, -3.95, 1.67)
- `laser_15` at (6.20, -3.95, 1.67)
- `laser_1` at (-4.50, 4.75, 1.67)
- `laser_2` at (4.50, 4.75, 1.67)
- `laser_3` at (6.20, 4.75, 1.67)
- `laser_4` at (-6.20, 2.65, 1.67)
- `laser_5` at (-4.50, 2.65, 1.67)
- `laser_6` at (4.50, 2.65, 1.67)
- `laser_7` at (6.20, 2.65, 1.67)
- `laser_8` at (-6.20, -1.85, 1.67)
- `laser_9` at (-4.50, -1.85, 1.67)

### Lit faces (the only glow)
- `window`: 38 faces, e.g. (-6.8,4.9) (6.8,4.9) (-6.8,4.4) (6.8,4.4) (-6.8,3.9) (6.8,3.9) (-6.8,3.4) (6.8,3.4) (-2.5,3.1) (2.5,3.1) ...
- `laser_glow`: 32 faces, e.g. (-6.3,5.9) (-6.1,5.9) (-4.6,5.9) (-4.4,5.9) (4.4,5.9) (4.6,5.9) (6.1,5.9) (6.3,5.9) (-6.3,3.9) (-6.1,3.9) ...
- `window_cool`: 6 faces, e.g. (-1.4,5.2) (1.4,5.2) (-1.7,4.7) (1.8,4.7) (-2.1,4.2) (2.1,4.2)
- `lamp_y`: 6 faces, e.g. (-3.7,3.2) (3.7,3.2) (-2.7,-0.1) (2.7,-0.1) (-3.7,-3.1) (3.7,-3.1)
- `engine_glow`: 4 faces, e.g. (-0.5,-6.1) (-0.5,-6.1) (0.5,-6.1) (0.5,-6.1)
- `lamp_g`: 2 faces, e.g. (6.6,5.5) (6.6,-4.6)
- `lamp_r`: 2 faces, e.g. (-6.6,5.5) (-6.6,-4.6)
- `lamp_b`: 1 faces, e.g. (0.0,4.2)
<!-- measured:end -->
