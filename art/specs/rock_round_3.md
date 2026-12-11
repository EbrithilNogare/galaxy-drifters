---
id: rock_round_3
name: Rock Round 3
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a roundish faceted stone. Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.06 x 2.63 x 2.26 cells (across x along x height); lowest z -0.88, highest z 1.38.
- Triangles: 410.
- Materials by surface area: `rock` 35%, `rock_dark` 32%, `vein` 27%, `rock_light` 6%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.26 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.88 up in steps of 0.25.
```
..3...35..3.
....5.......
.15..876.15.
3..878870..3
...768877...
5.0.87778.15
.3.69...0..3
.1...0.6..5.
.5.3......1.
....5.35.3..
```
Paint map of what is seen from above:
```
....b....b..
..c...a.b...
.a...a......
..abbabba..a
..cbabbab.b.
.....bb.....
..b.ba.aa.a.
............
...a.a..a...
......a.....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.20)

### Lit faces (the only glow)
- `vein`: 206 faces, e.g. (-0.5,1.2) (0.8,1.1) (0.6,0.9) (-0.2,0.7) (-0.1,0.7) (-0.1,0.7) (-0.1,0.7) (-0.2,0.6) (-0.1,0.6) (-0.1,0.6) ...
<!-- measured:end -->
