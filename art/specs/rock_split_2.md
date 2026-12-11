---
id: rock_split_2
name: Rock Split 2
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a stone split in two halves. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.99 x 1.08 x 1.24 cells (across x along x height); lowest z -0.44, highest z 0.79.
- Triangles: 358.
- Materials by surface area: `rock` 42%, `rock_dark` 33%, `vein` 20%, `rock_light` 6%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.18 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.44 up in steps of 0.14.
```
.34343......
46087043443.
5068.6470542
3.78.0467744
147954457823
.34343.34434
```
Paint map of what is seen from above:
```
...b........
baacaa.a.a..
.aaab.aaaa..
.a.aacaaaaaa
.aa.aaa.aaaa
...a...aaaa.
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.80)

### Lit faces (the only glow)
- `vein`: 122 faces, e.g. (-0.4,0.3) (-0.4,0.3) (-0.4,0.3) (-0.4,0.3) (-0.3,0.3) (-0.3,0.3) (-0.3,0.3) (-0.5,0.2) (-0.5,0.2) (-0.5,0.2) ...
<!-- measured:end -->
