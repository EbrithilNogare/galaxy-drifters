---
id: module_cargo_1x1
name: Module Cargo 1X1
family: gear
code: art/gear.py
---
## Job
Seen only on the fit screen, inside the ship.

## Look
A cargo on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: a stack of containers held by a gantry, no glow. A bigger mark is the same machine with more of it, not scaled up.

## Never
More than 0.69 cell tall (it must fit under the deck above).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.68 cells (across x along x height); lowest z 0, highest z 0.68.
- Triangles: 220.
- Materials by surface area: `mod_cargo` 29%, `metal_dark` 26%, `deck_plate` 15%, `metal` 13%, `metal_mid` 13%, `metal_light` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.08.
```
0..........0
.9........9.
..7..74..4..
............
............
..4..44..4..
..4..44..4..
............
............
..7..74..4..
.9........9.
11111......0
```
Paint map of what is seen from above:
```
............
.e....e...e.
............
............
....d..b....
....c.a.....
............
....b..d....
............
............
.e....e...e.
fghi........
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `c` = `metal_dark`, `d` = `metal_light`, `e` = `metal`, `f` = `level_1`, `g` = `level_2`, `h` = `level_3`, `i` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 6 faces, e.g. (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.4) (-0.4,-0.5) (-0.4,-0.5) (-0.4,-0.5)
- `level_2`: 6 faces, e.g. (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.4) (-0.3,-0.5) (-0.3,-0.5) (-0.3,-0.5)
- `level_3`: 6 faces, e.g. (-0.3,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.2,-0.5)
- `level_4`: 6 faces, e.g. (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.4) (-0.2,-0.5) (-0.2,-0.5) (-0.1,-0.5)
<!-- measured:end -->
