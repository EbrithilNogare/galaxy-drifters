---
id: rock_cluster_4
name: Rock Cluster 4
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a cluster of small stones. Size 4 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.05 x 3.71 x 2.3 cells (across x along x height); lowest z -0.74, highest z 1.56.
- Triangles: 680.
- Materials by surface area: `vein` 38%, `rock` 30%, `rock_dark` 29%, `rock_light` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.34 x 0.34 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.74 up in steps of 0.26.
```
..124.......
.257121.12..
257804233774
407795456874
2587742.7778
4.054.13143.
.2422372432.
...246632...
...247643...
....3676....
....2332....
```
Paint map of what is seen from above:
```
...b........
..aaa....a..
a.bcb.aaa...
.aab.b.aabaa
.a.ba.bbabaa
.ca.ac.aaaab
....b.aaab..
...bbaccb...
....caaaa...
....aaaa....
.....ba.....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.60)

### Lit faces (the only glow)
- `vein`: 297 faces, e.g. (-0.9,1.5) (-1.2,1.1) (-1.2,1.1) (-1.1,1.1) (-1.1,1.1) (-1.0,1.1) (-0.8,1.1) (-1.2,1.0) (-1.1,1.0) (-1.1,1.0) ...
<!-- measured:end -->
