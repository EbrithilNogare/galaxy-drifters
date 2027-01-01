---
id: module_repair_1x1
name: Repair Bot
family: gear
code: art/gear.py
---
## Job
Faster hull repair outside combat. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: asymmetric. Right of the middle a hexagonal drone pad (0.54 across, black landing mark) with the repair drone parked a little askew: a `mod_boost` violet hexagonal body, one glowing eye (`mod_boost_glow`), four arms with violet-topped tool pods. Left of it the welding arm, folded: a round turret, a violet upper arm, an elbow, a pale forearm reaching toward the pad with a glowing weld tip. In front a rack of five spare hull plates standing on edge.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 0.94 x 0.26 cells (across x along x height); lowest z 0, highest z 0.26.
- Triangles: 402.
- Materials by surface area: `mod_boost` 37%, `deck_plate` 21%, `metal_dark` 20%, `metal_mid` 9%, `metal_light` 6%, `metal_black` 4%, `metal` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.08 x 0.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.03.
```
22......6.22
21....2.6612
.569966.56..
.67966.776..
.55512577566
....99.56566
....9966.2..
.....966.1..
............
4....44....4
444444787872
444444787874
```
Paint map of what is seen from above:
```
d.....b....d
.........b..
....g...f...
..c..bfbb...
...bf..bcf..
b......fb.bb
....f.ab....
............
............
............
.khdijfbefl.
b.....b....d
```
Key: `a` = `deck_plate`, `b` = `mod_boost`, `c` = `metal_mid`, `d` = `metal_black`, `e` = `metal_dark`, `f` = `metal_light`, `g` = `mod_boost_glow`, `h` = `level_2`, `i` = `level_3`, `j` = `level_4`, `k` = `level_1`, `l` = `metal`.

### Lit faces (the only glow)
- `mod_boost_glow`: 2 faces, e.g. (-0.2,0.3) (0.2,0.1)
- `level_1`: 1 faces, e.g. (-0.4,-0.4)
- `level_2`: 1 faces, e.g. (-0.3,-0.4)
- `level_3`: 1 faces, e.g. (-0.1,-0.4)
- `level_4`: 1 faces, e.g. (-0.0,-0.4)
<!-- measured:end -->
