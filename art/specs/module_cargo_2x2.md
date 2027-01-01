---
id: module_cargo_2x2
name: Cargo M3
family: gear
code: art/gear.py
---
## Job
More space for what you collect. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: straight rows of rectangles. A container yard: two rows of seven bays, long and short containers one and two high, one bay empty. A bridge crane spans the whole module: rails along both sides at 0.5 on four posts, a hazard-yellow bridge, the hook trolley off-centre. The striped apron along the front.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.64 cells (across x along x height); lowest z 0, highest z 0.64.
- Triangles: 798.
- Materials by surface area: `mod_cargo` 54%, `deck_plate` 18%, `metal` 11%, `metal_dark` 7%, `hazard` 4%, `metal_mid` 3%, `metal_black` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
746633336667
.3663333666.
.3663663666.
.3663663.66.
.3663663.66.
8.3399633338
8.3399633338
.663.663333.
.663066.333.
7663066.3347
1..111111111
111111111110
```
Paint map of what is seen from above:
```
ef....b...fe
.d.db..db.d.
.b.bd..bd.b.
.d.db.bd..d.
.d.dd.dd..d.
b..d..add.db
...dh.fbd.c.
.d.ce.bdb.d.
.b.df.d.d.c.
dd.d..d.d.dd
............
iel.f.be.ffe
```
Key: `a` = `deck_plate`, `b` = `mod_cargo`, `c` = `metal`, `d` = `metal_dark`, `e` = `metal_black`, `f` = `hazard`, `h` = `metal_light`, `i` = `level_1`, `l` = `level_4`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.6,-0.9)
- `level_4`: 1 faces, e.g. (-0.5,-0.9)
<!-- measured:end -->
