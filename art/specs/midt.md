---
id: midt
name: Mid Transporter
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Mid Transporter you fly: Mid Transporter class.

## Look
Container hauler. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 3 x 6 for modules, 2 floor(s), 2 engine slot(s) below it, 4 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.49 x 9.1 x 1.27 cells (across x along x height); lowest z -0.06, highest z 1.21.
- Triangles: 3280.
- Materials by surface area: `metal_dark` 46%, `metal_mid` 18%, `paint_main` 12%, `paint_accent_dark` 6%, `paint_accent_light` 5%, `paint_accent` 5%, `metal` 2%, `glass` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1.
### Top view (front = top row, one character = 0.72 x 0.76 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.14.
```
.4888884.
.6878786.
669898966
66.....66
669.9.966
.4989894.
64.....46
779898977
87.....78
..9.9.9..
779898977
654444456
```
Paint map of what is seen from above:
```
.accacca.
.cchchcc.
ccacacacc
ccdffdacc
ca.....ac
.aafadaa.
gaaeafaag
cbaebfabc
jjaddedjj
cc.....cc
iaadaeaai
gbgbabgbg
```
Key: `a` = `metal_dark`, `b` = `metal_mid`, `c` = `paint_main`, `d` = `paint_accent_dark`, `e` = `paint_accent_light`, `f` = `paint_accent`, `g` = `metal`, `h` = `glass`, `i` = `metal_black`, `j` = `paint_main_dark`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-2.78, -4.23, 0.50)
- `engine_1_ship` at (2.78, -4.23, 0.50)
- `socket_0_ship` at (-2.78, 1.95, 0.86)
- `socket_1_ship` at (2.78, 1.95, 0.86)
- `socket_2_ship` at (-2.78, -1.55, 1.06)
- `socket_3_ship` at (2.78, -1.55, 1.06)

### Lit faces (the only glow)
- `lamp_y`: 60 faces, e.g. (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (-2.2,2.2) (2.2,2.2) (2.2,2.2) (2.2,2.2) (2.2,2.2) ...
- `glass`: 18 faces, e.g. (-0.4,4.5) (-0.4,4.5) (0.4,4.5) (0.4,4.5) (-1.0,4.3) (-1.0,4.3) (1.0,4.3) (1.0,4.3) (-0.0,4.2) (0.0,4.1) ...
- `lamp_b`: 12 faces, e.g. (-3.0,2.8) (-2.8,2.8) (-2.8,2.8) (-2.8,2.8) (-2.5,2.8) (2.5,2.8) (2.8,2.8) (2.8,2.8) (2.8,2.8) (3.0,2.8) ...
- `engine_glow`: 2 faces, e.g. (-2.8,-4.2) (2.8,-4.2)
<!-- measured:end -->
