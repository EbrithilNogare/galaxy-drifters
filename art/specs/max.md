---
id: max
name: Max
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Max All-round you fly: Max class.

## Look
 Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 5 x 8 for modules, 2 floor(s), 4 engine slot(s) below it, 10 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.6 x 12.52 x 2.41 cells (across x along x height); lowest z -0.06, highest z 2.35.
- Triangles: 4112.
- Materials by surface area: `metal_dark` 42%, `paint_main` 34%, `paint_main_dark` 9%, `paint_accent` 7%, `metal_black` 3%, `metal` 1%, `metal_light` 1%, `glass` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1, socket_8_ship x1, socket_9_ship x1.
### Top view (front = top row, one character = 1.05 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.27.
```
....5555....
2..454554..2
444444444444
444444444444
444444444444
4.44444444.4
4.4.4444.4.4
444.6466.444
.4436666344.
2443.66.3442
444466694444
33.444444.33
```
Paint map of what is seen from above:
```
....adea....
d..agdbga..d
daaaaaacaaad
aabfaaaafbaa
bebbaababbeb
aaafcabafaaa
aaaaaabcaaaa
.jj.addc.jj.
aaabdafdbaaa
.jb.dddd.bj.
daaabdebaaad
df.fbffbf.fd
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal_black`, `f` = `metal`, `g` = `glass`, `j` = `lamp_y`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-5.25, -5.43, 0.50)
- `engine_1_ship` at (5.25, -5.43, 0.50)
- `engine_2_ship` at (-2.00, -6.35, 0.52)
- `engine_3_ship` at (-0.80, -6.35, 0.52)
- `engine_4_ship` at (0.80, -6.35, 0.52)
- `engine_5_ship` at (2.00, -6.35, 0.52)
- `socket_0_ship` at (-5.18, 2.95, 1.19)
- `socket_1_ship` at (-4.22, 2.95, 1.19)
- `socket_2_ship` at (4.22, 2.95, 1.19)
- `socket_3_ship` at (5.18, 2.95, 1.19)
- `socket_4_ship` at (-5.18, 1.35, 1.19)
- `socket_5_ship` at (-4.22, 1.35, 1.19)
- `socket_6_ship` at (4.22, 1.35, 1.19)
- `socket_7_ship` at (5.18, 1.35, 1.19)
- `socket_8_ship` at (-0.62, 0.90, 1.23)
- `socket_9_ship` at (0.62, 0.90, 1.23)

### Lit faces (the only glow)
- `lamp_y`: 192 faces, e.g. (-5.2,-1.5) (-5.2,-1.5) (-5.2,-1.5) (-5.2,-1.5) (-5.1,-1.5) (-4.1,-1.5) (-4.0,-1.5) (-4.0,-1.5) (-4.0,-1.5) (-4.0,-1.5) ...
- `core_glow`: 66 faces, e.g. (0.0,5.7) (-0.8,5.6) (0.0,5.6) (0.0,5.6) (0.0,5.6) (0.8,5.6) (-1.4,4.0) (1.5,4.0) (-1.5,3.9) (-1.5,3.9) ...
- `glass`: 28 faces, e.g. (-0.4,4.9) (0.4,4.9) (-0.4,4.8) (0.4,4.8) (-1.1,4.7) (1.0,4.7) (-1.0,4.6) (1.0,4.6) (-1.2,4.3) (-1.2,4.3) ...
- `lamp_r`: 13 faces, e.g. (1.4,-4.3) (1.3,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) (1.4,-4.4) ...
- `engine_glow`: 6 faces, e.g. (-5.2,-5.4) (5.3,-5.4) (-2.0,-6.3) (-0.8,-6.3) (0.8,-6.3) (2.0,-6.3)
<!-- measured:end -->
