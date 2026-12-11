---
id: module_repair_1x1
name: Module Repair 1X1
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A repair on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a docking cradle with a folded robot arm and a small drone on top, one violet lamp. A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.58 cells (across x along x height); lowest z 0, highest z 0.58.
- Triangles: 192.
- Materials by surface area: `metal_dark` 50%, `deck_plate` 23%, `mod_boost` 16%, `metal_mid` 6%, `metal_light` 3%, `mod_boost_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
0..........0
..2......2..
.2.....44.2.
......8444..
......944...
.......44...
..4.4...67..
...54.......
..454.......
.2......332.
..2......2..
11111......0
```
Paint map of what is seen from above:
```
............
............
............
........c...
......b.....
......ac....
.....b......
...d........
............
.........e..
............
fghi........
```
Key: `a` = `deck_plate`, `b` = `mod_boost`, `c` = `metal_light`, `d` = `metal_mid`, `e` = `mod_boost_glow`, `f` = `level_1`, `g` = `level_2`, `h` = `level_3`, `i` = `level_4`.

### Lit faces (the only glow)
- `mod_boost_glow`: 14 faces, e.g. (0.1,0.2) (0.2,0.2) (0.2,0.2) (0.2,0.2) (0.2,0.2) (0.1,0.1) (0.2,0.1) (0.2,0.1) (0.3,-0.2) (0.2,-0.3) ...
- `level_1`: 6 faces, e.g. (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.5) (-0.4,-0.5) (-0.4,-0.5)
- `level_2`: 6 faces, e.g. (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.5) (-0.3,-0.5) (-0.3,-0.5)
- `level_3`: 6 faces, e.g. (-0.3,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.2,-0.5)
- `level_4`: 6 faces, e.g. (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.1,-0.5)
<!-- measured:end -->
