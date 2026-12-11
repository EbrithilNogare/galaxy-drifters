---
id: ore_cubic_3
name: Ore Cubic 3
family: rocks
code: art/rocks.py
---
## Job
The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.

## Look
A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): intergrown blocks, every third one ore (the chosen "Cubic" look). Size 3 of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).

## Never
Straight edges everywhere, symmetry, textures.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.95 x 1.75 cells (across x along x height); lowest z -0.78, highest z 0.97.
- Triangles: 132.
- Materials by surface area: `rock_dark` 30%, `rock` 25%, `vein_dark` 20%, `vein` 13%, `vein_hot` 7%, `rock_light` 5%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.78 up in steps of 0.19.
```
....6.7.4...
....0.6.....
.6.5..263...
...2.8...6..
..7.....7.3.
..366558.6..
.0.957263..3
5...42.4...6
..37168.22..
...52.6.5.4.
....12601...
.....436....
```
Paint map of what is seen from above:
```
............
............
......c.....
.....ab.....
....a.......
............
..c.b.......
.....a...b..
......a.b...
............
......c.....
............
```
Key: `a` = `vein_hot`, `b` = `rock_light`, `c` = `rock`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.97)

### Lit faces (the only glow)
- `vein_dark`: 12 faces, e.g. (0.6,0.9) (0.4,0.8) (-0.3,0.6) (0.3,0.5) (-0.2,0.1) (-0.8,0.0) (-0.6,-0.3) (-0.2,-0.4) (0.2,-0.5) (-0.0,-0.6) ...
- `vein`: 8 faces, e.g. (-0.0,1.2) (-0.5,0.8) (0.4,0.3) (-0.1,-0.0) (-0.0,-0.2) (0.4,-0.7) (-0.3,-0.8) (-0.0,-1.1)
- `vein_hot`: 4 faces, e.g. (-0.0,0.6) (-0.3,0.5) (-0.2,-0.4) (0.2,-0.7)
<!-- measured:end -->
