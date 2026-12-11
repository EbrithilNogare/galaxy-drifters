---
id: bigs
name: Big Speed
family: ships
code: art/ships.py
source: design/ship-sprites.js
---
## Job
The Big Speed you fly: Big Speed class.

## Look
Long-nosed interceptor. Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid 3 x 7 for modules, 2 floor(s), 6 engine slot(s) below it, 6 laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).

## Never
Textures, round caps, smooth shading, a glowing hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.7 x 13.22 x 1.26 cells (across x along x height); lowest z -0.06, highest z 1.2.
- Triangles: 2980.
- Materials by surface area: `metal_dark` 47%, `paint_main` 35%, `paint_main_dark` 8%, `paint_accent` 4%, `metal` 2%, `glass` 1%, `metal_light` 1%, `metal_black` 1%.
- Anchors: engine_0_ship x1, engine_1_ship x1, engine_2_ship x1, engine_3_ship x1, engine_4_ship x1, engine_5_ship x1, socket_0_ship x1, socket_1_ship x1, socket_2_ship x1, socket_3_ship x1, socket_4_ship x1, socket_5_ship x1.
### Top view (front = top row, one character = 1.07 x 1.1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.06 up in steps of 0.14.
```
....77....
....77....
...6776...
...6776...
....77....
....77....
4..6666..4
4..6666..4
3976666793
3976666793
4836666384
4876666784
```
Paint map of what is seen from above:
```
....dd....
....aa....
...aaaa...
....bf....
....bg....
....ba....
d..ahha..d
daahbbhaad
dacdhbdcad
acahhehaca
kbabjgbabk
abebaabeba
```
Key: `a` = `paint_main`, `b` = `metal_dark`, `c` = `paint_main_dark`, `d` = `paint_accent`, `e` = `metal`, `f` = `glass`, `g` = `metal_black`, `h` = `metal_mid`, `j` = `hazard`, `k` = `lamp_r`.

### Anchors (x, y, z in cells)
- `engine_0_ship` at (-1.15, -5.38, 0.42)
- `engine_1_ship` at (1.15, -5.38, 0.42)
- `engine_2_ship` at (-3.84, -5.91, 0.55)
- `engine_3_ship` at (-3.36, -5.91, 0.55)
- `engine_4_ship` at (3.36, -5.91, 0.55)
- `engine_5_ship` at (3.84, -5.91, 0.55)
- `socket_0_ship` at (-0.55, 2.05, 0.99)
- `socket_1_ship` at (0.55, 2.05, 0.99)
- `socket_2_ship` at (-3.60, -2.40, 1.16)
- `socket_3_ship` at (3.60, -2.40, 1.16)
- `socket_4_ship` at (-3.60, -3.55, 1.16)
- `socket_5_ship` at (3.60, -3.55, 1.16)

### Lit faces (the only glow)
- `glass`: 22 faces, e.g. (-0.2,4.8) (-0.2,4.8) (0.2,4.8) (0.2,4.8) (-0.5,4.3) (-0.5,4.3) (0.5,4.3) (0.5,4.3) (-0.0,3.8) (0.0,3.8) ...
- `lamp_r`: 12 faces, e.g. (-5.2,-4.4) (5.2,-4.4) (-5.3,-4.6) (-5.2,-4.6) (-5.2,-4.6) (-5.1,-4.6) (5.1,-4.6) (5.2,-4.6) (5.2,-4.6) (5.3,-4.6) ...
- `engine_glow`: 6 faces, e.g. (-1.1,-5.3) (1.1,-5.3) (-3.8,-5.9) (-3.4,-5.9) (3.4,-5.9) (3.8,-5.9)
<!-- measured:end -->
