---
id: rock_split_4
name: Rock Split 4
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a stone split in two halves. Size 4 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.12 x 2.44 x 2.39 cells (across x along x height); lowest z -0.85, highest z 1.54.
- Triangles: 556.
- Materials by surface area: `vein` 39%, `rock` 32%, `rock_dark` 26%, `rock_light` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.34 x 0.35 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.85 up in steps of 0.27.
```
.34343......
.4.0..4.3...
3.57704.853.
488775488783
377897177874
434.8855154.
..13..34343.
```
Paint map of what is seen from above:
```
...a........
.aabb.......
ac.aab.aaa..
.aaba.bbaaab
.a.b.abbab.a
.baa.aaabac.
...a....a.b.
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.60)

### Lit faces (the only glow)
- `vein`: 255 faces, e.g. (-0.7,0.9) (-0.3,0.8) (-1.0,0.7) (-0.8,0.5) (-0.7,0.5) (-0.7,0.5) (-0.3,0.5) (1.2,0.5) (-0.8,0.4) (-0.7,0.4) ...
<!-- measured:end -->
