---
id: rock_cluster_2
name: Rock Cluster 2
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a cluster of small stones. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.95 x 1.68 x 1.09 cells (across x along x height); lowest z -0.4, highest z 0.69.
- Triangles: 416.
- Materials by surface area: `rock` 36%, `rock_dark` 34%, `vein` 21%, `rock_light` 8%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.12.
```
.35343..4.4.
380.61542351
586805435.04
3666.0431598
.4.064345877
.34.4424434.
...357763...
...247774...
...35154.3..
....34432...
```
Paint map of what is seen from above:
```
....a.......
.ca..a.aaac.
.aaaac.c.cba
.a.baaaaa.ba
..aac..abac.
...a..a..aa.
.....a.cb...
....baa.c...
....aabaa...
....baab....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.80)

### Lit faces (the only glow)
- `vein`: 127 faces, e.g. (-0.7,0.6) (0.7,0.6) (-0.9,0.4) (-0.8,0.4) (-0.8,0.4) (-0.8,0.4) (-0.8,0.4) (-0.7,0.4) (-0.4,0.4) (0.7,0.4) ...
<!-- measured:end -->
