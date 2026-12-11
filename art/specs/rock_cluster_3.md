---
id: rock_cluster_3
name: Rock Cluster 3
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a cluster of small stones. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.04 x 2.61 x 1.77 cells (across x along x height); lowest z -0.6, highest z 1.17.
- Triangles: 570.
- Materials by surface area: `rock` 33%, `rock_dark` 32%, `vein` 29%, `rock_light` 6%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.26 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.60 up in steps of 0.20.
```
.34343..13..
450604134431
4797.5455773
377.03407754
4675.4456643
..434333663.
...341743...
...417644...
...341573...
....3433....
```
Paint map of what is seen from above:
```
...ac....a..
cabbc...acc.
.aa.aba.abab
.ababc.aaa.a
.aaba..cabbb
.....a.a.a..
....ca.ab...
....aaaa....
....aaaa....
....abba....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.20)

### Lit faces (the only glow)
- `vein`: 224 faces, e.g. (-1.3,0.9) (-0.8,0.9) (1.0,0.9) (1.1,0.8) (-0.8,0.6) (-0.7,0.6) (0.0,0.6) (-1.1,0.5) (-1.1,0.5) (-1.0,0.5) ...
<!-- measured:end -->
