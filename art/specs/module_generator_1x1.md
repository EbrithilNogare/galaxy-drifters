---
id: module_generator_1x1
name: Generator M1
family: gear
code: art/gear.py
---
## Job
Makes power and stores it in its own battery. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a hexagon. An upright hexagonal reactor drum (0.62 across, 0.52 tall) behind the middle: dark foot, gunmetal body, a `mod_power` yellow band, a hexagonal throat with the amber core (`mod_power_glow`) seen from above behind two grille bars. In front right a row of 4 battery cells (0.11 x 0.2 x 0.2, a yellow terminal each) on a pale bus bar fed from the drum.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.52 cells (across x along x height); lowest z 0, highest z 0.52.
- Triangles: 342.
- Materials by surface area: `mod_power` 33%, `metal_mid` 29%, `deck_plate` 15%, `metal_dark` 15%, `metal_light` 3%, `metal` 2%, `metal_black` 1%, `mod_power_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
11.0...0..11
10.69..9..01
....9.9.....
...8....8...
.099...989..
...8....8...
....9.9..11.
...69..9....
......4.4144
2.....244444
222222244444
222222444444
```
Paint map of what is seen from above:
```
f.....b....f
.....e......
............
...e.c.e....
.....b......
b..e.c.e...b
.....ea.....
.........h..
.........h..
.......b.bb.
.lifjk.c.cc.
b.....b....f
```
Key: `a` = `deck_plate`, `b` = `mod_power`, `c` = `metal_dark`, `e` = `metal`, `f` = `metal_black`, `h` = `metal_light`, `i` = `level_2`, `j` = `level_3`, `k` = `level_4`, `l` = `level_1`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.1,-0.4)
- `level_4`: 1 faces, e.g. (-0.0,-0.4)
- `mod_power_glow`: 1 faces, e.g. (-0.0,0.1)
<!-- measured:end -->
