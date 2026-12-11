---
id: maxt
name: Max Transporter
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Max Transporter you fly: Max Transporter class.

## Look
Deep-space cargo train. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 5 x 9 for modules, 3 floor(s), 6 engine slot(s) below it, 8 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.95 x 13.54 x 1.53 cells (across x along x height); lowest z -0.06, highest z 1.47.
- Triangles: 5776.
- Materials by surface area: `metal_dark` 41%, `paint_main` 19%, `metal_mid` 15%, `paint_accent_light` 6%, `paint_accent_dark` 5%, `paint_main_dark` 5%, `paint_accent` 4%, `metal` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1.
### Top view (front = top row, one character = 1.12 x 1.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.17.
```
..8988..
.787887.
67888876
67888876
67888876
67888876
67888876
77888877
67888876
77888877
66666666
66666666
```
Paint map of what is seen from above:
```
..cadc..
.ccccec.
cccgdccc
iacgdfai
ccccffcc
cadcagac
hbfbacbh
cafdgcac
eagfcdde
iagfcdai
cceccccc
hcbccbch
```
Key: `a` = `metal_dark`, `b` = `metal_mid`, `c` = `paint_main`, `d` = `paint_accent_light`, `e` = `paint_main_dark`, `f` = `paint_accent_dark`, `g` = `paint_accent`, `h` = `metal`, `i` = `metal_black`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-3.75, -6.53, 0.50)
- `engine_1_ship` at (3.75, -6.53, 0.50)
- `engine_2_ship` at (-1.95, -6.63, 0.50)
- `engine_3_ship` at (-0.90, -6.63, 0.50)
- `engine_4_ship` at (0.90, -6.63, 0.50)
- `engine_5_ship` at (1.95, -6.63, 0.50)
- `socket_0_ship` at (-3.75, 3.40, 1.05)
- `socket_1_ship` at (3.75, 3.40, 1.05)
- `socket_2_ship` at (-3.75, 1.30, 1.05)
- `socket_3_ship` at (3.75, 1.30, 1.05)
- `socket_4_ship` at (-3.75, -1.60, 1.14)
- `socket_5_ship` at (3.75, -1.60, 1.14)
- `socket_6_ship` at (-3.75, -3.60, 1.14)
- `socket_7_ship` at (3.75, -3.60, 1.14)

### Lit faces (the only glow)
- `lamp_y`: 96 faces, e.g. (0.0,3.6) (-0.1,3.5) (0.0,3.5) (0.0,3.5) (0.1,3.5) (0.0,3.4) (-0.1,3.0) (0.0,3.0) (0.0,3.0) (0.0,3.0) ...
- `glass`: 18 faces, e.g. (-0.4,6.7) (0.4,6.7) (-0.4,6.6) (0.4,6.6) (-1.1,6.5) (-1.1,6.5) (1.1,6.5) (1.1,6.5) (-0.0,6.3) (-0.0,6.3) ...
- `lamp_r`: 12 faces, e.g. (-4.5,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (-4.4,4.2) (4.4,4.2) (4.4,4.2) (4.4,4.2) (4.4,4.2) ...
- `engine_glow`: 6 faces, e.g. (-3.8,-6.5) (3.8,-6.5) (-2.0,-6.6) (-0.9,-6.6) (0.9,-6.6) (2.0,-6.6)
<!-- measured:end -->
