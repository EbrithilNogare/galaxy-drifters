---
id: module_cargo_1x1
name: Cargo M1
family: gear
code: art/gear.py
---
## Job
More space for what you collect. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: straight rows of rectangles. A rack of four bays side by side (0.22 apart), containers 0.19 wide and 0.2 tall with ribbed tops in `mod_cargo` olive: a long one (0.62), two short ones (0.3) with a third stacked on the back one, one bay empty (black floor, two hazard-yellow clamps), two long ones stacked. Now and then a container is plain steel (another company's). Dark kerbs at both ends of the rack, a hazard-yellow post on each corner. In front a hazard-striped loading apron.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.45 cells (across x along x height); lowest z 0, highest z 0.45.
- Triangles: 366.
- Materials by surface area: `mod_cargo` 54%, `deck_plate` 14%, `metal` 9%, `metal_dark` 9%, `metal_black` 5%, `hazard` 5%, `metal_mid` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.05.
```
8148.81.1818
4149.91.1919
4.49.91.19.9
4.49.9...9.9
4.49.9...9.9
4.44.4...9.9
4.44.4...9.9
4.44.41.19.9
8.44.41.19.9
8.....2....8
222222211111
222222211111
```
Paint map of what is seen from above:
```
c.....b....c
.d..d..f..d.
.d..b.....d.
....d.......
.b.....c..b.
bd..d.....db
.d..b.a...d.
.......f....
fd..d.d...df
............
.jgchi.cf.f.
b.....b....c
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `c` = `metal_black`, `d` = `metal_dark`, `f` = `hazard`, `g` = `level_2`, `h` = `level_3`, `i` = `level_4`, `j` = `level_1`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.1,-0.4)
- `level_4`: 1 faces, e.g. (-0.0,-0.4)
<!-- measured:end -->
