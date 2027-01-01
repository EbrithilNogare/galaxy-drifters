---
id: module_cargo_2x2_m4
name: Cargo M4
family: gear
code: art/gear.py
---
## Job
More space for what you collect. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: straight rows of rectangles. The automated store: two closed dark racks (0.74 x 1.5, 0.34 tall) left and right of a central aisle, 12 shelves each of small containers (0.3 long) lying across at two heights, a few shelves free. In the aisle two pale rails and a stacker crane: a hazard-yellow mast 0.52 tall with a fork. No bridge crane, no glow. The striped apron along the front.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.62 cells (across x along x height); lowest z 0, highest z 0.62.
- Triangles: 600.
- Materials by surface area: `mod_cargo` 45%, `metal_dark` 23%, `deck_plate` 16%, `metal_black` 12%, `metal_light` 1%, `hazard` 1%, `metal_mid` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
666665566666
66666..66666
66666..66666
66.7799.6677
66.7799.6677
667774467777
66776..677..
66776..77766
..666..77666
5.6665577666
1..111111111
111111111111
```
Paint map of what is seen from above:
```
b.....c....b
.cc.c..c.cc.
.dd.d..d.dd.
.d..d....dd.
.c..c.d..cc.
cdb.dead.b.c
.cc.c..c.c..
..d.d..d.dd.
..c.c..c.cc.
..d.d..d.dd.
............
gbj.f.cb.ffb
```
Key: `a` = `deck_plate`, `b` = `metal_black`, `c` = `mod_cargo`, `d` = `metal_dark`, `e` = `metal_light`, `f` = `hazard`, `g` = `level_1`, `j` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.6,-0.9)
- `level_4`: 1 faces, e.g. (-0.5,-0.9)
<!-- measured:end -->
