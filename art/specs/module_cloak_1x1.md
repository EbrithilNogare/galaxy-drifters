---
id: module_cloak_1x1
name: Cloak
family: gear
code: art/gear.py
---
## Job
Hides the ship while it burns xenon. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid (gunmetal plate, dark lock in three corners, the desk with the four level lamps at the front-left corner). Outline from above: a circle of blades, unlike the square hopper and the hexagonal drum. An eye that is shut: a low twelve-sided collar (0.33 radius, 0.3 tall) holds six dark blades that lie over each other like an iris, each turned a sixth further, and leave a small six-sided pupil that glows violet (`mod_boost_glow`). A thin violet line (`mod_boost`) runs round the collar. On its right a pale xenon flask lies along the module's side, held by two dark clamps, with one violet band, and a short pipe leads from it into the collar.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. An open, bright eye: the pupil is the only light besides the lamps.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.32 cells (across x along x height); lowest z 0, highest z 0.32.
- Triangles: 658.
- Materials by surface area: `mod_boost` 29%, `metal_dark` 28%, `metal_mid` 17%, `deck_plate` 16%, `metal_light` 5%, `metal_black` 3%, `metal` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.04.
```
11..7.....11
11979779..11
..79..97.454
.9......96.6
.7..77..3636
99..77..9954
.7..55...454
.97....796.6
..999.99.6.6
3.7.9.37.454
3333333...11
3333333...11
```
Paint map of what is seen from above:
```
g.....b....g
...b.cb.....
..b....b.ddd
...edcd...c.
.b.d...ebddd
b.c.h.d..e.b
.b.d..a.bbbb
..c.ed.c.ddd
..bc.c.b..c.
...b..b..ddd
.ligjk......
b.....b....g
```
Key: `a` = `deck_plate`, `b` = `mod_boost`, `c` = `metal_dark`, `d` = `metal_light`, `e` = `metal_mid`, `g` = `metal_black`, `h` = `mod_boost_glow`, `i` = `level_2`, `j` = `level_3`, `k` = `level_4`, `l` = `level_1`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.1,-0.4)
- `level_4`: 1 faces, e.g. (-0.0,-0.4)
- `mod_boost_glow`: 1 faces, e.g. (-0.1,0.1)
<!-- measured:end -->
