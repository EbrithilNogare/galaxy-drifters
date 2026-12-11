---
id: rock_split_3
name: Rock Split 3
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a stone split in two halves. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.98 x 1.76 x 1.83 cells (across x along x height); lowest z -0.63, highest z 1.2.
- Triangles: 446.
- Materials by surface area: `rock` 38%, `vein` 29%, `rock_dark` 29%, `rock_light` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.63 up in steps of 0.20.
```
.34343......
.40.541.31..
377870334734
497878457803
35.771437744
.34.434575.4
..13.3.3443.
```
Paint map of what is seen from above:
```
.a.a........
.ba.a...a...
aa.baaaabbb.
.aaba.a.aaba
..aa.aaaba.b
...a.aaba.a.
........aa..
```
Key: `a` = `rock`, `b` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.20)

### Lit faces (the only glow)
- `vein`: 181 faces, e.g. (-0.2,0.7) (-1.0,0.5) (-0.6,0.4) (-0.7,0.3) (-0.7,0.3) (-0.7,0.3) (-0.6,0.3) (-0.6,0.3) (-0.5,0.3) (0.8,0.3) ...
<!-- measured:end -->
