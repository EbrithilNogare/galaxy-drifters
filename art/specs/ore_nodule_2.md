---
id: ore_nodule_2
name: Split Nodule 2
family: ores
code: art/ores.py
---
## Job
Cobalt (tier 1): an early ore: plain outside, treasure inside, seen as one blue line from far away.

## Look
A round grey stone (`basalt`) cracked in two and leaning open, its cut faces lined with ore (`vein_dark`), a comb of five-sided crystals (`vein`, `vein_hot`) standing in the crack on a bed of ore. The bigger ones have burst open at the edge too. The smallest size.

## Never
Sky through the crack, a straight row of equal crystals, ore all over the outside.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.92 x 2 x 0.95 cells (across x along x height); lowest z -0.29, highest z 0.66.
- Triangles: 246.
- Materials by surface area: `basalt` 46%, `vein_dark` 32%, `vein` 14%, `vein_hot` 7%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.29 up in steps of 0.11.
```
...24.62....
.024640.00..
2.60588.6.2.
..6.868...0.
5..8686..950
0.88.668...2
2...505.....
60..87568.6.
...77.68..2.
2.....5517..
..50.17046..
...2.663....
```
Paint map of what is seen from above:
```
............
....caa.....
.....a......
.a...da.a...
..a....a....
.a.a.b..a..a
...a.cc..a..
..a.........
..a.a.dd.a..
....aa.c.a..
......cc....
............
```
Key: `a` = `basalt`, `b` = `vein_dark`, `c` = `vein`, `d` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.66)

### Lit faces (the only glow)
- `vein`: 40 faces, e.g. (-0.3,0.8) (-0.3,0.8) (-0.2,0.8) (-0.2,0.8) (-0.1,0.8) (-0.3,0.7) (-0.2,0.7) (-0.1,0.7) (-0.3,0.6) (-0.2,0.6) ...
- `vein_hot`: 20 faces, e.g. (-0.3,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.1,0.5) (-0.3,0.4) (-0.2,0.4) (-0.1,0.4) (-0.1,0.4) (-0.2,0.3) ...
- `vein_dark`: 8 faces, e.g. (-0.3,0.7) (0.2,0.1) (0.2,0.1) (-0.0,0.0) (-0.0,0.0) (-0.2,-0.1) (-0.2,-0.1) (0.2,-0.6)
<!-- measured:end -->
