---
id: module_generator_2x2_m4
name: Generator M4
family: gear
code: art/gear.py
---
## Job
Makes power and stores it in its own battery. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a hexagon. The M3 ring reactor with a second ring inside it: six cowled housings (dark with a yellow bevelled collar, 0.48 tall), the outer tube ring, then an inner hexagonal ring (gunmetal, 0.72 across); the amber light (`mod_power_glow`) shows only in the gap between the two rings. A yellow cap and a pale injector post in the middle. Coolers of 3 slats in the back corners, 6 battery cells front right, two steps front middle.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.49 cells (across x along x height); lowest z 0, highest z 0.49.
- Triangles: 778.
- Materials by surface area: `mod_power` 27%, `metal_mid` 23%, `metal_dark` 23%, `deck_plate` 19%, `metal_light` 3%, `mod_power_glow` 2%, `metal` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.05.
```
2.2.7..7.2.2
2.788..887.2
...887788...
...75..57...
.88..55..88.
.8855665588.
.77..55..77.
...75..57...
...887788...
..7.8..8.7..
2..2.44.9998
2222.22.8888
```
Paint map of what is seen from above:
```
hg....b...gh
.e.bc.ccb.e.
...bb.cbb...
..cc..f.cc..
..b.f..f.b..
bbb...a..bbb
..bcf.ffcb..
..c......c..
...bb.cbb...
...bb.cbb...
......g..bb.
jhm...b..eeh
```
Key: `a` = `deck_plate`, `b` = `mod_power`, `c` = `metal_mid`, `e` = `metal_dark`, `f` = `metal`, `g` = `metal_light`, `h` = `metal_black`, `j` = `level_1`, `m` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.6,-0.9)
- `level_4`: 1 faces, e.g. (-0.5,-0.9)
- `mod_power_glow`: 1 faces, e.g. (0.0,0.1)
<!-- measured:end -->
