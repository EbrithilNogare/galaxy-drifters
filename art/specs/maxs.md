---
id: maxs
name: Max Speed
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Max Speed you fly: Max Speed class.

## Look
Needle ship with split blades. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 4 x 6 for modules, 2 floor(s), 8 engine slot(s) below it, 8 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.6 x 13.89 x 1.34 cells (across x along x height); lowest z -0.06, highest z 1.28.
- Triangles: 3668.
- Materials by surface area: `metal_dark` 49%, `paint_main` 35%, `paint_main_dark` 4%, `paint_accent` 4%, `metal` 2%, `metal_black` 2%, `metal_light` 2%, `core_glow` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, engine_6_ship x1, engine_7_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1, socket_6_ship x1, socket_7_ship x1.
### Top view (front = top row, one character = 1.2 x 1.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.15.
```
...77...
...77...
...870..
53677635
..7777..
55877855
55889855
65789756
65489456
55489455
55789755
55555555
```
Paint map of what is seen from above:
```
...dd...
...aa...
...bf...
a.affa.a
a.abba.a
.ababba.
abgbbgba
baaggaab
abdhbdba
ca.gg.ac
bbbgbbbb
aebaabea
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal`, `f` = `glass`, `g` = `metal_black`, `h` = `core_glow`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.75, -5.03, 0.42)
- `engine_1_ship` at (-0.85, -5.03, 0.42)
- `engine_2_ship` at (0.85, -5.03, 0.42)
- `engine_3_ship` at (1.75, -5.03, 0.42)
- `engine_4_ship` at (-4.30, -5.48, 0.36)
- `engine_5_ship` at (-3.50, -5.48, 0.36)
- `engine_6_ship` at (3.50, -5.48, 0.36)
- `engine_7_ship` at (4.30, -5.48, 0.36)
- `socket_0_ship` at (-1.30, 2.55, 1.09)
- `socket_1_ship` at (1.30, 2.55, 1.09)
- `socket_2_ship` at (-1.30, 1.05, 1.09)
- `socket_3_ship` at (1.30, 1.05, 1.09)
- `socket_4_ship` at (-3.85, 0.20, 0.80)
- `socket_5_ship` at (3.85, 0.20, 0.80)
- `socket_6_ship` at (-3.85, -1.70, 0.80)
- `socket_7_ship` at (3.85, -1.70, 0.80)

### Lit faces (the only glow)
- `core_glow`: 32 faces, e.g. (-0.2,0.6) (-0.1,0.6) (-0.1,0.6) (-0.1,0.6) (-0.0,0.6) (-0.0,0.6) (0.0,0.6) (0.1,0.6) (0.1,0.6) (0.1,0.6) ...
- `glass`: 22 faces, e.g. (-0.2,6.1) (-0.2,6.1) (0.2,6.1) (0.2,6.1) (-0.5,5.6) (-0.5,5.6) (0.5,5.6) (0.5,5.6) (0.0,5.0) (0.0,5.0) ...
- `lamp_r`: 12 faces, e.g. (-4.7,-4.3) (4.7,-4.3) (-4.8,-4.5) (-4.7,-4.5) (-4.7,-4.5) (-4.7,-4.5) (4.7,-4.5) (4.7,-4.5) (4.7,-4.5) (4.8,-4.5) ...
- `engine_glow`: 8 faces, e.g. (-1.8,-5.0) (-0.9,-5.0) (0.9,-5.0) (1.8,-5.0) (-4.3,-5.5) (-3.5,-5.5) (3.5,-5.5) (4.3,-5.5)
<!-- measured:end -->
