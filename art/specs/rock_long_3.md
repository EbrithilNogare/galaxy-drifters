---
id: rock_long_3
name: Rock Long 3
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a long faceted stone. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.91 x 1.74 x 1.85 cells (across x along x height); lowest z -0.62, highest z 1.23.
- Triangles: 366.
- Materials by surface area: `rock` 38%, `rock_dark` 30%, `vein` 30%, `rock_light` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.24 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.62 up in steps of 0.21.
```
......3.....
.1.3.85.83.1
3.4687787.43
.4..7788..64
3...98778..3
.04..0.5..41
...3143.43..
```
Paint map of what is seen from above:
```
......a.....
...a..a.a...
.ac.ba...b.a
a..aabbba..a
.aa...a.aa..
...b.a..a...
......a.....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.20)

### Lit faces (the only glow)
- `vein`: 173 faces, e.g. (-0.3,0.5) (-0.2,0.5) (0.4,0.5) (0.4,0.5) (-0.4,0.4) (-0.3,0.4) (-0.3,0.4) (-0.3,0.4) (-0.2,0.4) (-0.2,0.4) ...
<!-- measured:end -->
