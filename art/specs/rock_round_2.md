---
id: rock_round_2
name: Rock Round 2
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a roundish faceted stone. Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.1 x 1.97 x 1.54 cells (across x along x height); lowest z -0.6, highest z 0.94.
- Triangles: 256.
- Materials by surface area: `rock` 42%, `rock_dark` 34%, `vein` 16%, `rock_light` 7%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.18 x 0.18 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.60 up in steps of 0.17.
```
..3..3.1.3..
....5.84....
.5..088..25.
3..68980...3
.....66.....
15.0.77..715
3..6..760..3
..4..887.51.
.......4....
..3.5..1.3..
.....3......
```
Paint map of what is seen from above:
```
....aa.a....
..c.....c...
...a.ac.....
a.a..c..a..a
.......a..b.
..b.a.cb..a.
..b..a..a.c.
...aacc...b.
..c.....a...
....aa.a....
............
```
Key: `a` = `rock`, `b` = `rock_light`, `c` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.80)

### Lit faces (the only glow)
- `vein`: 109 faces, e.g. (0.5,0.7) (-0.5,0.6) (0.0,0.6) (-0.0,0.5) (0.0,0.5) (0.0,0.5) (0.1,0.5) (-0.0,0.4) (-0.0,0.4) (-0.0,0.4) ...
<!-- measured:end -->
