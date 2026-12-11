---
id: rock_round_4
name: Rock Round 4
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a roundish faceted stone. Size 4 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.07 x 3.63 x 3.33 cells (across x along x height); lowest z -1.45, highest z 1.88.
- Triangles: 520.
- Materials by surface area: `vein` 38%, `rock_dark` 30%, `rock` 26%, `rock_light` 6%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.34 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.45 up in steps of 0.37.
```
..3.5.3.5.3.
........2...
.5....88....
3..6.8877523
....878888..
.50.797877.5
......8.86..
3..7....1..3
.5...0.6.2.5
...3...2.3..
....5.3.5...
```
Paint map of what is seen from above:
```
......b.....
........bb..
...b.c.a..a.
.aa..a..a...
....aaabaaba
..c.a.aaaa..
......ab..a.
..c..a...a..
.....b......
...b..b.a...
............
```
Key: `a` = `vein`, `b` = `rock`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.60)

### Lit faces (the only glow)
- `vein`: 277 faces, e.g. (0.0,1.8) (-0.6,1.7) (-1.1,1.4) (-1.7,1.1) (-0.0,1.0) (0.0,1.0) (0.1,1.0) (0.1,1.0) (0.3,1.0) (1.4,1.0) ...
<!-- measured:end -->
