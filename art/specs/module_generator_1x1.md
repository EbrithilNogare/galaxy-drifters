---
id: module_generator_1x1
name: Generator M1
family: gear
code: art/gear.py
---
## Job
Makes power and stores it in its own battery. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a gunmetal plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top), a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.3 x 0.1 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a hexagon. An upright hexagonal reactor drum (0.62 across, 0.52 tall) behind the middle: dark foot, gunmetal body, a `mod_power` yellow band, a hexagonal throat with the amber core (`mod_power_glow`) seen from above behind two grille bars. In front right a row of 4 battery cells (0.11 x 0.2 x 0.2, a yellow terminal each) on a pale bus bar fed from the drum.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.52 cells (across x along x height); lowest z 0, highest z 0.52.
- Triangles: 360.
- Materials by surface area: `metal_dark` 34%, `metal_mid` 31%, `deck_plate` 16%, `mod_power` 12%, `metal_light` 4%, `metal` 2%, `mod_power_glow` 1%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
00.0...0..00
00.69..9..00
....9.9.....
...8....8...
.099...989..
...8....8...
....9.9..11.
...69..9....
.....44.4144
.....4444444
222204444444
222204444444
```
Paint map of what is seen from above:
```
g..........g
.....e......
............
...e.b.e....
.....c......
...e.b.e....
.....ea.....
.........h..
........h...
......cc.cc.
......bb.bb.
.igl.......g
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `c` = `mod_power`, `e` = `metal`, `g` = `metal_black`, `h` = `metal_light`, `i` = `level_1`, `l` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.3,-0.4)
- `level_4`: 1 faces, e.g. (-0.2,-0.4)
- `mod_power_glow`: 1 faces, e.g. (-0.0,0.1)
<!-- measured:end -->
