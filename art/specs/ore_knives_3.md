---
id: ore_knives_3
name: Black Glass Knives 3
family: ores
code: art/ores.py
---
## Job
Pyrax (tier 4): volcanic glass, dangerous to touch.

## Look
Long blades of black glass with green sparks in it (`ore_glass`) standing out of a small dark stone in every direction, every other one steeper, some faces and every point glowing (`vein`), a hot heart where they meet (`vein_hot`). The middle size.

## Never
Blades of one length and angle, blunt ends, a stone that hides the heart.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.86 x 0.99 cells (across x along x height); lowest z -0.17, highest z 0.82.
- Triangles: 324.
- Materials by surface area: `ore_glass` 52%, `basalt` 35%, `vein_hot` 10%, `vein` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.26 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.17 up in steps of 0.11.
```
......6.....
.....666.8..
..8854758...
..887.6758..
661774437166
66053496506.
..57644375..
..87.36.78..
.8887537888.
.8..666.....
.....6......
```
Paint map of what is seen from above:
```
......a.....
.....a......
..a...acca..
..cabaaba...
a.abaadaba.a
a.a.ab..aa.a
...babdab...
..abaaaa.c..
.acc....aac.
.....aa.....
.....a......
```
Key: `a` = `ore_glass`, `b` = `basalt`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.82)

### Lit faces (the only glow)
- `vein`: 16 faces, e.g. (0.1,1.4) (0.7,0.9) (0.8,0.9) (-0.9,0.7) (0.4,0.7) (-0.8,0.6) (-0.7,0.4) (1.5,0.2) (-1.5,0.1) (0.8,-0.5) ...
- `vein_hot`: 16 faces, e.g. (0.1,0.4) (-0.1,0.3) (-0.3,0.2) (-0.0,0.2) (0.3,0.2) (0.2,0.1) (-0.4,-0.0) (-0.2,-0.0) (0.0,-0.0) (0.4,-0.0) ...
<!-- measured:end -->
