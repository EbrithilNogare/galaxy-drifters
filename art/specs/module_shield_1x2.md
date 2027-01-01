---
id: module_shield_1x2
name: Shield M2
family: gear
code: art/gear.py
---
## Job
Takes hits first and recharges itself. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a round dome with three arms. The M1 dome with its three pylons at the back. In front a capacitor bank: three ribbed cans (0.22 across, 0.48 tall, blue caps) on a dark frame, and one pale waveguide pipe from the bank to the dome.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 1.94 x 0.57 cells (across x along x height); lowest z 0, highest z 0.57.
- Triangles: 642.
- Materials by surface area: `mod_defense` 34%, `deck_plate` 19%, `metal_dark` 19%, `metal_mid` 18%, `shield_glow` 6%, `metal_light` 3%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
0.77.0
.1553.
136651
.7667.
773377
......
......
183881
999999
898998
2..2..
2222.0
```
Paint map of what is seen from above:
```
f..b.f
..bb..
.becb.
.bbbb.
b.b..b
b..a.b
..ee..
.cccc.
eeecee
.eeee.
......
hfib.f
```
Key: `a` = `deck_plate`, `b` = `mod_defense`, `c` = `metal_dark`, `e` = `metal_light`, `f` = `metal_black`, `h` = `level_1`, `i` = `level_3`.

### Lit faces (the only glow)
- `shield_glow`: 12 faces, e.g. (-0.1,0.8) (0.1,0.8) (-0.2,0.7) (0.3,0.6) (-0.3,0.5) (0.0,0.5) (0.0,0.5) (0.0,0.5) (0.3,0.4) (-0.2,0.3) ...
- `level_1`: 1 faces, e.g. (-0.4,-0.9)
- `level_2`: 1 faces, e.g. (-0.3,-0.9)
- `level_3`: 1 faces, e.g. (-0.1,-0.9)
- `level_4`: 1 faces, e.g. (-0.0,-0.9)
<!-- measured:end -->
