---
id: ore_nodule_4
name: Split Nodule 4
family: ores
code: art/ores.py
---
## Job
Cobalt (tier 1): an early ore: plain outside, treasure inside, seen as one blue line from far away.

## Look
A round grey stone (`basalt`) cracked in two and leaning open, its cut faces lined with ore (`vein_dark`), a comb of five-sided crystals (`vein`, `vein_hot`) standing in the crack on a bed of ore. The bigger ones have burst open at the edge too. The biggest size.

## Never
Sky through the crack, a straight row of equal crystals, ore all over the outside.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.68 x 1.74 cells (across x along x height); lowest z -0.52, highest z 1.22.
- Triangles: 414.
- Materials by surface area: `basalt` 41%, `vein_dark` 28%, `vein` 23%, `vein_hot` 8%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.52 up in steps of 0.19.
```
....465.454.
..024670264.
.2.6588...2.
30..5668..5.
45.85868.8.0
42..8860...2
520..9678.6.
.60.77557...
..22..75162.
.3452.76465.
.4454066....
```
Paint map of what is seen from above:
```
........ccc.
....ccaa....
.....ca.a...
..a..d.a....
c..a.c......
c.a...b.a..a
c..aa.d..a..
.....ac..a..
...a.a.d....
..c.a.ac.a..
..cc........
```
Key: `a` = `basalt`, `b` = `vein_dark`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.22)

### Lit faces (the only glow)
- `vein`: 142 faces, e.g. (1.0,1.8) (1.0,1.8) (1.1,1.8) (0.9,1.7) (0.9,1.7) (1.0,1.7) (1.1,1.7) (1.3,1.7) (1.3,1.7) (1.4,1.7) ...
- `vein_hot`: 30 faces, e.g. (-0.3,0.9) (-0.2,0.9) (-0.1,0.9) (-0.4,0.8) (-0.0,0.8) (-0.4,0.7) (-0.3,0.7) (-0.1,0.7) (-0.0,0.6) (-0.2,0.5) ...
- `vein_dark`: 8 faces, e.g. (-0.3,1.2) (0.6,0.2) (0.5,0.1) (0.2,0.0) (0.2,0.0) (-0.2,-0.1) (-0.2,-0.2) (0.6,-1.2)
<!-- measured:end -->
