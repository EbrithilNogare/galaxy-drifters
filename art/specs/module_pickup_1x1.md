---
id: module_pickup_1x1
name: Module Pickup 1X1
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A pickup on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a ring of tractor coils round an upward funnel, a violet core. A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.59 cells (across x along x height); lowest z 0, highest z 0.59.
- Triangles: 220.
- Materials by surface area: `metal_dark` 33%, `mod_boost` 19%, `deck_plate` 18%, `metal_mid` 17%, `mod_boost_glow` 6%, `metal_black` 5%, `metal_light` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
0..........0
......2.....
...88.888...
.2.88.588.2.
....599.....
.88.92.9588.
.8852.2..88.
.....995....
.2.885.88.2.
...888.88...
.....2......
11111......0
```
Paint map of what is seen from above:
```
............
............
....d..d....
............
............
..d..ca..d..
............
............
............
....d..d....
............
fghi........
```
Key: `a` = `deck_plate`, `c` = `metal_black`, `d` = `metal_light`, `f` = `level_1`, `g` = `level_2`, `h` = `level_3`, `i` = `level_4`.

### Lit faces (the only glow)
- `mod_boost_glow`: 8 faces, e.g. (0.0,0.1) (-0.1,0.0) (-0.1,-0.0) (-0.0,0.0) (0.0,0.0) (0.1,0.0) (0.1,-0.0) (0.0,-0.1)
- `level_1`: 6 faces, e.g. (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.5) (-0.4,-0.5) (-0.4,-0.5)
- `level_2`: 6 faces, e.g. (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.5) (-0.3,-0.5) (-0.3,-0.5)
- `level_3`: 6 faces, e.g. (-0.3,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.2,-0.5)
- `level_4`: 6 faces, e.g. (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.1,-0.5)
<!-- measured:end -->
