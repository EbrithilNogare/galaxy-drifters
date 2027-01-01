---
id: module_shield_2x2_m4
name: Shield M4
family: gear
code: art/gear.py
---
## Job
Takes hits first and recharges itself. Seen only on the Fit screen inside the ship, from nearly straight above, and as a small picture in the module list.

## Look
Stands on the shared skid: a plate of its cells (0.06 cell smaller, 0.04 tall, `deck_plate` top) whose sides and edge (0.085 wide) are painted in the category's colour, a dark hexagonal lock in three corners, and at the front-left corner (-x, -y, nearest the camera) a control desk 0.49 x 0.16 x 0.09 with the four level lamps in a row (`level_1` leftmost .. `level_4`). Outline from above: a round dome with three arms. The M3 projector in two stages: a lower blue ring and an upper dome floating over it, a ring of light (`shield_glow`) between them, the glowing cap and the seam at the foot. Six pylons in three pairs (0.16 x 0.13, 0.58 tall) instead of three. Capacitor cans in the back corners, the walkway with its handrail along the front.

## Never
More than 0.65 cell tall (it must fit under the deck above). More than 800 triangles. A second glow colour. Copies of the 1x1 machine instead of one bigger machine.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.94 x 1.94 x 0.62 cells (across x along x height); lowest z 0, highest z 0.62.
- Triangles: 750.
- Materials by surface area: `mod_defense` 33%, `metal_dark` 20%, `deck_plate` 16%, `metal_mid` 15%, `shield_glow` 14%, `metal_light` 2%, `metal` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.16 x 0.16 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
77..9999..77
77..9999..77
..2..55..2..
...557755...
.22.7..7.22.
...7.88.7...
.927.88.729.
99.677776.99
9.95.55.59.9
.99.2222.99.
1..12..2..1.
11113..2..30
```
Paint map of what is seen from above:
```
ee..c.cc..ee
ec.f..f.f.ce
....cdcc....
..f.c.cc.f..
...c.ee.c...
cfccebaeccfc
....e..e....
.cdcceeccdc.
..fdc.ccdf..
..cf..c.fc..
......f.....
jhm.d.cg..dh
```
Key: `a` = `deck_plate`, `b` = `shield_glow`, `c` = `mod_defense`, `d` = `metal_dark`, `e` = `metal_light`, `f` = `metal_mid`, `g` = `metal`, `h` = `metal_black`, `j` = `level_1`, `m` = `level_4`.

### Lit faces (the only glow)
- `shield_glow`: 16 faces, e.g. (0.0,0.7) (-0.3,0.6) (0.3,0.6) (-0.5,0.3) (0.5,0.3) (-0.6,0.0) (-0.0,0.0) (0.0,0.0) (0.0,0.0) (0.0,0.0) ...
- `level_1`: 1 faces, e.g. (-0.9,-0.9)
- `level_2`: 1 faces, e.g. (-0.8,-0.9)
- `level_3`: 1 faces, e.g. (-0.6,-0.9)
- `level_4`: 1 faces, e.g. (-0.5,-0.9)
<!-- measured:end -->
