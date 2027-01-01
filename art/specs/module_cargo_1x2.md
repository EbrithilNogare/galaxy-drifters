---
id: module_cargo_1x2
name: Cargo M2
family: gear
code: art/gear.py
---
## Job
More space for what you collect. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: straight rows of rectangles. Two rows of three bays, one bay empty, containers one and two high. Over them a travelling hoist: two rails on four posts along the sides at 0.5, a hazard-yellow bridge across with a hook trolley. The striped apron in front.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 1.94 x 0.64 cells (across x along x height); lowest z 0, highest z 0.64.
- Triangles: 534.
- Materials by surface area: `mod_cargo` 60%, `deck_plate` 17%, `metal_dark` 8%, `metal_mid` 6%, `hazard` 5%, `metal_black` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
743647
.3366.
.3666.
.3666.
336666
833998
.3333.
333333
.3333.
743347
1..1..
111111
```
Paint map of what is seen from above:
```
c..b.c
.d..d.
.b..b.
.d.bd.
.d.dd.
bd.adb
.b.fb.
.d.cb.
.b.fd.
fd.ddf
......
icjbfc
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `c` = `metal_black`, `d` = `metal_dark`, `f` = `hazard`, `i` = `level_1`, `j` = `level_3`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.9)
- `level_2`: 1 faces, e.g. (-0.3,-0.9)
- `level_3`: 1 faces, e.g. (-0.1,-0.9)
- `level_4`: 1 faces, e.g. (-0.0,-0.9)
<!-- measured:end -->
