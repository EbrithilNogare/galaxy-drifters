---
id: mids
name: Mid Speed
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Mid Speed you fly: Mid Speed class.

## Look
Racer between two engine booms. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 2 x 5 for modules, 2 floor(s), 4 engine slot(s) below it, 4 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9 x 9.14 x 1.1 cells (across x along x height); lowest z -0.06, highest z 1.04.
- Triangles: 2500.
- Materials by surface area: `metal_dark` 43%, `paint_main` 35%, `paint_main_dark` 6%, `paint_accent` 5%, `metal` 4%, `metal_mid` 2%, `metal_black` 2%, `glass` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1.
### Top view (front = top row, one character = 0.75 x 0.76 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.12.
```
.....88.....
.....88.....
..7.5885.7..
.77.7887.77.
.77.7887.77.
.79.5775.79.
.77.5775.77.
.7765775677.
.77..77..77.
377.5775.773
377.7777.773
366.7777.663
```
Paint map of what is seen from above:
```
.....dd.....
.....aa.....
....affa....
.ad.abfa.da.
.ag..ff..ga.
.agbb.ebbga.
.aab.ia.baa.
.aaeaibaeaa.
dcc..ie..ccd
dabbbiebbbad
dbh.akea.hbd
dbe.aaaa.ebd
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal`, `f` = `glass`, `g` = `metal_black`, `h` = `metal_mid`, `i` = `core_glow`, `k` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-3.30, -4.13, 0.40)
- `engine_1_ship` at (-2.74, -4.13, 0.40)
- `engine_2_ship` at (2.74, -4.13, 0.40)
- `engine_3_ship` at (3.30, -4.13, 0.40)
- `socket_0_ship` at (-3.02, 0.75, 0.86)
- `socket_1_ship` at (3.02, 0.75, 0.86)
- `socket_2_ship` at (-3.02, -1.25, 0.86)
- `socket_3_ship` at (3.02, -1.25, 0.86)

### Lit faces (the only glow)
- `core_glow`: 72 faces, e.g. (-0.4,0.3) (0.4,0.3) (-0.4,0.2) (0.4,0.2) (-0.5,0.1) (-0.4,0.1) (-0.4,0.1) (0.4,0.1) (0.4,0.1) (0.5,0.1) ...
- `glass`: 22 faces, e.g. (-0.2,3.3) (-0.1,3.3) (0.1,3.3) (0.2,3.3) (-0.4,3.0) (-0.4,3.0) (0.4,3.0) (0.4,3.0) (-0.0,2.4) (0.0,2.4) ...
- `lamp_r`: 12 faces, e.g. (-4.4,-3.0) (4.4,-3.0) (-4.4,-3.2) (-4.4,-3.2) (-4.4,-3.2) (-4.3,-3.2) (4.3,-3.2) (4.4,-3.2) (4.4,-3.2) (4.4,-3.2) ...
- `engine_glow`: 4 faces, e.g. (-3.3,-4.1) (-2.7,-4.1) (2.7,-4.1) (3.3,-4.1)
<!-- measured:end -->
