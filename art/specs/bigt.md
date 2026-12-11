---
id: bigt
name: Big Transporter
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Big Transporter you fly: Big Transporter class.

## Look
Armoured bulk freighter. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 4 x 8 for modules, 2 floor(s), 4 engine slot(s) below it, 6 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.12 x 11.87 x 1.46 cells (across x along x height); lowest z -0.06, highest z 1.4.
- Triangles: 4084.
- Materials by surface area: `metal_dark` 49%, `paint_main` 31%, `paint_accent` 6%, `paint_main_dark` 5%, `paint_accent_light` 4%, `metal` 2%, `paint_accent_dark` 1%, `metal_light` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1.
### Top view (front = top row, one character = 1.01 x 0.99 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.16.
```
.689886.
..8888..
77888877
88777788
77777777
88777788
77777777
77777777
88777788
88777788
77778777
.666666.
```
Paint map of what is seen from above:
```
..agba..
.aegeea.
aa.ee.aa
baccccab
aa.bb.aa
ba.ab.ab
aabcbbaa
ad.cc.da
aa.bb.aa
aaccccaa
dabjibad
.bbffbb.
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_accent`, `d` = `paint_main_dark`, `e` = `paint_accent_light`, `f` = `metal`, `g` = `glass`, `i` = `metal_black`, `j` = `hazard`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.85, -6.08, 0.48)
- `engine_1_ship` at (-0.75, -6.08, 0.48)
- `engine_2_ship` at (0.75, -6.08, 0.48)
- `engine_3_ship` at (1.85, -6.08, 0.48)
- `socket_0_ship` at (-3.20, 2.25, 1.26)
- `socket_1_ship` at (3.20, 2.25, 1.26)
- `socket_2_ship` at (-3.20, 0.55, 1.26)
- `socket_3_ship` at (3.20, 0.55, 1.26)
- `socket_4_ship` at (-3.20, -3.05, 1.26)
- `socket_5_ship` at (3.20, -3.05, 1.26)

### Lit faces (the only glow)
- `lamp_y`: 102 faces, e.g. (0.0,3.9) (0.0,3.9) (0.1,3.9) (-0.1,3.8) (0.0,3.8) (0.0,3.8) (-3.9,2.0) (-3.9,2.0) (-3.9,2.0) (-3.9,2.0) ...
- `glass`: 18 faces, e.g. (-0.6,5.5) (-0.6,5.5) (0.6,5.5) (0.6,5.5) (-1.3,5.3) (-1.3,5.3) (1.3,5.3) (1.3,5.3) (-0.0,5.0) (0.0,5.0) ...
- `lamp_r`: 12 faces, e.g. (-4.0,3.0) (4.0,3.0) (-4.1,2.9) (-4.0,2.9) (-4.0,2.9) (-3.9,2.9) (3.9,2.9) (4.0,2.9) (4.0,2.9) (4.1,2.9) ...
- `engine_glow`: 4 faces, e.g. (-1.8,-6.1) (-0.8,-6.1) (0.8,-6.1) (1.9,-6.1)
<!-- measured:end -->
