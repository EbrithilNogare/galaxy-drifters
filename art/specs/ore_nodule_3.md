---
id: ore_nodule_3
name: Split Nodule 3
family: ores
code: art/ores.py
---
## Job
Cobalt (tier 1): an early ore: plain outside, treasure inside, seen as one blue line from far away.

## Look
A round grey stone (`basalt`) cracked in two and leaning open, its cut faces lined with ore (`vein_dark`), a comb of five-sided crystals (`vein`, `vein_hot`) standing in the crack on a bed of ore. The bigger ones have burst open at the edge too. The middle size.

## Never
Sky through the crack, a straight row of equal crystals, ore all over the outside.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.89 x 3 x 1.4 cells (across x along x height); lowest z -0.43, highest z 0.98.
- Triangles: 312.
- Materials by surface area: `basalt` 45%, `vein_dark` 31%, `vein` 17%, `vein_hot` 7%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.24 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.43 up in steps of 0.16.
```
...24.62454.
.026610.224.
2.67588.6.2.
..65578...0.
5..8555..950
0.88.588...2
2....685....
60..86578.6.
...77555..2.
2....75447..
..5..17466..
...2.663....
```
Paint map of what is seen from above:
```
........ccc.
...dda.a..c.
....c.a.....
.a..cca.a...
..a..c.a....
.aa..b..a..a
...a.....a..
..a....c....
..a.a....a..
.....ad.ca..
....a.ac....
............
```
Key: `a` = `basalt`, `b` = `vein_dark`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.98)

### Lit faces (the only glow)
- `vein`: 74 faces, e.g. (0.7,1.5) (0.5,1.4) (0.6,1.4) (0.6,1.4) (0.7,1.4) (0.7,1.4) (0.9,1.4) (0.9,1.4) (1.0,1.4) (0.6,1.3) ...
- `vein_hot`: 30 faces, e.g. (-0.6,1.2) (-0.4,1.2) (-0.6,1.1) (-0.5,1.1) (-0.4,1.1) (-0.3,1.1) (-0.5,1.0) (-0.5,1.0) (-0.3,1.0) (-0.4,0.9) ...
- `vein_dark`: 8 faces, e.g. (-0.4,1.0) (0.2,0.1) (0.3,0.1) (-0.0,0.0) (-0.0,0.0) (-0.4,-0.1) (-0.3,-0.1) (0.3,-1.0)
<!-- measured:end -->
