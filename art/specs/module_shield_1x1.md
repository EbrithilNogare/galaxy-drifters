---
id: module_shield_1x1
name: Module Shield 1X1
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A shield on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a hexagonal emitter dish facing up in a gunmetal frame, a blue core (`shield_glow`). A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.64 cells (across x along x height); lowest z 0, highest z 0.64.
- Triangles: 192.
- Materials by surface area: `metal_dark` 44%, `deck_plate` 20%, `mod_defense` 15%, `metal_light` 8%, `metal` 5%, `shield_glow` 4%, `metal_mid` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
0..........0
.....22.....
.....26.....
.026..3..20.
..23.88.32..
....7777.6..
..6.9778....
..23.3..32..
.02..3..620.
.....6......
.....2......
11111......0
```
Paint map of what is seen from above:
```
............
............
............
............
......f.....
......a.....
....fc.f....
............
............
............
............
ghij........
```
Key: `a` = `deck_plate`, `c` = `metal_dark`, `f` = `metal`, `g` = `level_1`, `h` = `level_2`, `i` = `level_3`, `j` = `level_4`.

### Lit faces (the only glow)
- `shield_glow`: 8 faces, e.g. (0.0,0.1) (-0.1,0.0) (-0.1,-0.0) (0.0,0.0) (0.0,0.0) (0.1,0.0) (0.1,-0.0) (0.0,-0.1)
- `level_1`: 6 faces, e.g. (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.5) (-0.4,-0.5) (-0.4,-0.5)
- `level_2`: 6 faces, e.g. (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.5) (-0.3,-0.5) (-0.3,-0.5)
- `level_3`: 6 faces, e.g. (-0.3,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.2,-0.5)
- `level_4`: 6 faces, e.g. (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.1,-0.5)
<!-- measured:end -->
