---
id: module_generator_1x1
name: Module Generator 1X1
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A generator on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: an upright hexagonal reactor drum with radiator fins, an amber core (`mod_power_glow`). A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.67 cells (across x along x height); lowest z 0, highest z 0.67.
- Triangles: 244.
- Materials by surface area: `metal_dark` 56%, `deck_plate` 14%, `mod_power` 14%, `metal_mid` 9%, `metal_light` 5%, `mod_power_glow` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
0..........0
..1......1..
.1..7..7..1.
.77.8..8.77.
.....99.....
.7789..9877.
.77......77.
.....99.....
.77.8..8.77.
.1..7..7..1.
..1......1..
11111......0
```
Paint map of what is seen from above:
```
............
............
............
......c.....
.e.c....c.e.
.....ab.....
............
.c.c....c.c.
......c.....
............
............
fghi........
```
Key: `a` = `metal_dark`, `b` = `deck_plate`, `c` = `metal_mid`, `e` = `metal_light`, `f` = `level_1`, `g` = `level_2`, `h` = `level_3`, `i` = `level_4`.

### Lit faces (the only glow)
- `mod_power_glow`: 8 faces, e.g. (0.0,0.1) (-0.1,0.0) (-0.1,-0.0) (0.0,0.0) (0.0,0.0) (0.1,0.0) (0.1,-0.0) (0.0,-0.1)
- `level_1`: 6 faces, e.g. (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.5) (-0.4,-0.5) (-0.4,-0.5)
- `level_2`: 6 faces, e.g. (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.5) (-0.3,-0.5) (-0.3,-0.5)
- `level_3`: 6 faces, e.g. (-0.3,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.2,-0.5)
- `level_4`: 6 faces, e.g. (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.1,-0.5)
<!-- measured:end -->
