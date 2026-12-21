---
id: module_generator_1x2
name: Generator M2
family: gear
code: art/gear.py
---
## Job
Makes power and stores it in its own battery. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a hexagon. The same drum at the back. In the middle a cooler of 5 slats, in front a battery bank of 8 cells (4 x 2), and along the left side one thick bus bar with a hazard-yellow top joining bank and drum.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 1.94 x 0.52 cells (across x along x height); lowest z 0, highest z 0.52.
- Triangles: 544.
- Materials by surface area: `metal_dark` 37%, `metal_mid` 24%, `deck_plate` 19%, `metal_light` 9%, `mod_power` 7%, `metal` 1%, `mod_power_glow` 1%, `hazard` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
0.66.0
..99..
.9..9.
2.99..
.166.1
.1...1
.1...1
.14444
..4444
2.4444
..4444
220..0
```
Paint map of what is seen from above:
```
i....i
.e.ee.
..bc..
.e.ee.
...f..
...a..
h..f..
......
..bbb.
..bbb.
..eee.
ki...i
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `c` = `mod_power`, `e` = `metal`, `f` = `metal_light`, `h` = `hazard`, `i` = `metal_black`, `k` = `level_1`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.9)
- `level_2`: 1 faces, e.g. (-0.3,-0.9)
- `level_3`: 1 faces, e.g. (-0.3,-0.9)
- `level_4`: 1 faces, e.g. (-0.2,-0.9)
- `mod_power_glow`: 1 faces, e.g. (-0.0,0.6)
<!-- measured:end -->
