---
id: module_cargo_1x1
name: Cargo M1
family: gear
code: art/gear.py
---
## Job
More space for what you collect. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: straight rows of rectangles. A rack of four bays side by side (0.22 apart), containers 0.19 wide and 0.2 tall with ribbed tops in `mod_cargo` olive: a long one (0.62), two short ones (0.3) with a third stacked on the back one, one bay empty (black floor, two hazard-yellow clamps), two long ones stacked. Now and then a container is plain steel (another company's). Dark kerbs at both ends of the rack, a hazard-yellow post on each corner. In front a hazard-striped loading apron.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.45 cells (across x along x height); lowest z 0, highest z 0.45.
- Triangles: 356.
- Materials by surface area: `mod_cargo` 36%, `metal_dark` 27%, `deck_plate` 15%, `metal` 10%, `hazard` 5%, `metal_black` 5%, `metal_mid` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.05.
```
8148.80.0818
4149.91.1919
4.49.91.19.9
4.49.9...9.9
4.49.9...9.9
4.44.4...9.9
4.44.4...9.9
4.44.41.19.9
8.44.40.09.9
8..........8
222211111111
222211111111
```
Paint map of what is seen from above:
```
c.....d....c
.d..d..f..d.
.d..b.....d.
....d.......
.b.....c..b.
.d..d.....d.
.d..b.a...d.
.......f....
fd..d.d...df
............
.....f.cf.f.
.hck.......c
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `c` = `metal_black`, `d` = `metal_dark`, `f` = `hazard`, `h` = `level_1`, `k` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.3,-0.4)
- `level_4`: 1 faces, e.g. (-0.2,-0.4)
<!-- measured:end -->
