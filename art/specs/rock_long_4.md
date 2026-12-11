---
id: rock_long_4
name: Rock Long 4
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): a long faceted stone. Size 4 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.24 x 2.51 x 2.64 cells (across x along x height); lowest z -1.04, highest z 1.6.
- Triangles: 498.
- Materials by surface area: `vein` 44%, `rock_dark` 27%, `rock` 26%, `rock_light` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.35 x 0.36 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.04 up in steps of 0.29.
```
..3.5.3.....
.5..20.6.3..
3.2.977874.3
5..1878886.5
3...678605.3
.14.2086....
..3.5.34.3..
```
Paint map of what is seen from above:
```
......a.....
...a.abbb...
..b..a.ba...
..a.abbbb.c.
a.b..abca..b
.b.a.aa.abb.
......b.....
```
Key: `a` = `rock`, `b` = `vein`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.60)

### Lit faces (the only glow)
- `vein`: 263 faces, e.g. (0.1,0.8) (0.9,0.7) (-1.6,0.6) (0.7,0.6) (0.1,0.4) (0.1,0.4) (0.1,0.4) (0.2,0.4) (0.2,0.4) (0.4,0.4) ...
<!-- measured:end -->
