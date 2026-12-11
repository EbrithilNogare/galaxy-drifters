---
id: ore_cubic_4
name: Ore Cubic 4
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): intergrown blocks, every third one ore (the chosen "Cubic" look). Size 4 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.53 x 2.31 cells (across x along x height); lowest z -0.94, highest z 1.36.
- Triangles: 168.
- Materials by surface area: `rock_dark` 31%, `rock` 29%, `vein_dark` 19%, `vein` 13%, `vein_hot` 6%, `rock_light` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.94 up in steps of 0.26.
```
.....65.....
..60........
...7..7773..
..1.606666..
54.437172.21
0.686.656.55
..3595684.1.
..666035005.
..3251.0265.
...574...4.3
.....2.81...
```
Paint map of what is seen from above:
```
............
............
............
....ba......
..a..a.b....
....c...b...
....ca.b.b..
............
.....a.c....
.......a....
............
```
Key: `a` = `rock`, `b` = `vein_hot`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.36)

### Lit faces (the only glow)
- `vein_dark`: 15 faces, e.g. (0.2,0.6) (0.7,0.5) (0.7,0.5) (-1.1,0.4) (0.3,0.4) (1.4,0.4) (1.0,0.3) (-0.5,0.2) (-0.1,0.1) (1.0,0.0) ...
- `vein`: 10 faces, e.g. (-0.5,1.1) (0.1,0.7) (1.2,0.5) (0.6,0.2) (-0.4,-0.0) (0.7,-0.0) (-0.3,-0.1) (0.5,-0.1) (1.6,-0.4) (0.6,-1.1) ...
- `vein_hot`: 5 faces, e.g. (-0.4,0.8) (0.3,0.2) (1.0,0.1) (1.2,-0.2) (0.4,-0.5)
<!-- measured:end -->
