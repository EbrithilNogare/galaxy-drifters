---
id: module_pickup_1x1
name: Pickup Booster
family: gear
code: art/gear.py
---
## Job
Faster cargo pickup. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a square. A square intake hopper (0.47 across, 0.36 tall) stepping down inside in three steps to a glowing throat (`mod_boost_glow`). A tractor coil on each corner of the hopper: a square post 0.46 tall with one thick `mod_boost` violet winding and a violet cap. From the hopper's front a dark chute with three pale rollers runs to the module's edge.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.5 cells (across x along x height); lowest z 0, highest z 0.5.
- Triangles: 384.
- Materials by surface area: `metal_dark` 44%, `mod_boost` 29%, `deck_plate` 14%, `metal_mid` 7%, `metal_black` 3%, `metal` 1%, `mod_boost_glow` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
19.9.....919
10........01
.9.96...69.9
....4..4....
.....2.2....
............
....42.4....
....6...6...
.9.9..2229.9
2.....222...
292922222909
222222222211
```
Paint map of what is seen from above:
```
c.b...b...bc
.bbb.....bbb
..b...d...b.
......e.....
............
b..decfced.b
......a.....
......d.....
..b.......b.
.bbb....cbbb
.khcij..g.b.
b.....b....c
```
Key: `a` = `deck_plate`, `b` = `mod_boost`, `c` = `metal_black`, `d` = `metal`, `e` = `metal_mid`, `f` = `mod_boost_glow`, `g` = `metal_light`, `h` = `level_2`, `i` = `level_3`, `j` = `level_4`, `k` = `level_1`.

### Lit faces (the only glow)
- `mod_boost_glow`: 6 faces, e.g. (-0.0,0.1) (0.0,0.1) (0.0,0.1) (0.0,0.1) (0.1,0.1) (0.0,-0.0)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.1,-0.4)
- `level_4`: 1 faces, e.g. (-0.0,-0.4)
<!-- measured:end -->
