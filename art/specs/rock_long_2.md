---
id: rock_long_2
name: Rock Long 2
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a long faceted stone. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.02 x 1.1 x 1.28 cells (across x along x height); lowest z -0.51, highest z 0.77.
- Triangles: 212.
- Materials by surface area: `rock` 43%, `rock_dark` 35%, `vein` 18%, `rock_light` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.51 up in steps of 0.14.
```
....53.1....
.53..884.35.
3..6.79.1..3
14.1.8876.4.
.3.5..771..3
.5...187.52.
...353.5.3..
```
Paint map of what is seen from above:
```
.....c......
...ba.a.a...
.aa..a..a...
.c.aa.ba.a.a
..a..abaaaa.
...a.b.b..a.
......a.a...
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.80)

### Lit faces (the only glow)
- `vein`: 83 faces, e.g. (0.1,0.4) (0.5,0.4) (-0.5,0.3) (-0.1,0.3) (-0.1,0.3) (-0.1,0.3) (-0.1,0.3) (-0.0,0.3) (0.0,0.3) (0.0,0.3) ...
<!-- measured:end -->
