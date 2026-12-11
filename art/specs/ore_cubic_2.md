---
id: ore_cubic_2
name: Ore Cubic 2
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): intergrown blocks, every third one ore (the chosen "Cubic" look). Size 2 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.48 x 1.23 cells (across x along x height); lowest z -0.48, highest z 0.76.
- Triangles: 96.
- Materials by surface area: `rock_dark` 30%, `rock` 27%, `vein_dark` 20%, `vein` 14%, `vein_hot` 7%, `rock_light` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.48 up in steps of 0.14.
```
.....51.14..
...7.2426...
..3.9.4.75..
....40.1141.
570..8.5..5.
..2.48663..3
..07..20...0
.56....6.44.
....465.2...
```
Paint map of what is seen from above:
```
............
............
......a.c...
............
..a...b.....
.........b..
...a........
.....c......
............
```
Key: `a` = `rock`, `b` = `vein_hot`, `c` = `rock_light`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.76)

### Lit faces (the only glow)
- `vein_dark`: 9 faces, e.g. (-0.2,0.2) (-0.4,0.1) (0.3,0.1) (0.3,0.0) (0.3,0.0) (0.5,-0.1) (0.8,-0.1) (0.2,-0.2) (0.7,-0.3)
- `vein`: 6 faces, e.g. (-0.0,0.4) (0.7,0.2) (0.5,0.1) (-0.1,-0.3) (0.3,-0.3) (0.6,-0.4)
- `vein_hot`: 3 faces, e.g. (0.0,-0.1) (0.6,-0.1) (0.5,-0.2)
<!-- measured:end -->
