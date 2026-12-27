---
id: thruster_m3
name: Thruster M3
family: gear
code: art/gear.py
---
## Job
The inside of a mark 3 engine, placed in Fit behind the grid.

## Look
Two turbines side by side with a yellow spine between them, blowing into one flat duct.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.84 x 1.28 x 0.5 cells (across x along x height); lowest z 0, highest z 0.5.
- Triangles: 712.
- Materials by surface area: `metal_mid` 27%, `metal_dark` 17%, `mod_engine` 17%, `deck_plate` 9%, `lab_copper` 9%, `metal` 7%, `metal_light` 5%, `metal_black` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
68866886
68899886
68866886
68866886
68866886
68866886
.88..88.
68899886
3..88..3
07777770
6......6
67777776
```
Paint map of what is seen from above:
```
hdd..dd.
h.hhhh.h
.eeeeee.
.bbeebb.
....a...
.eeeeee.
.gggggg.
....g...
.ff..ff.
........
.cc.dcc.
....c...
```
Key: `a` = `deck_plate`, `b` = `metal_mid`, `c` = `metal_dark`, `d` = `metal_light`, `e` = `mod_engine`, `f` = `metal`, `g` = `lab_copper`, `h` = `metal_black`.

### Lit faces (the only glow)
- `engine_glow`: 2 faces, e.g. (-0.2,-0.2) (0.2,-0.2)
- `level_1`: 1 faces, e.g. (-0.3,0.3)
- `level_2`: 1 faces, e.g. (-0.3,0.4)
- `level_3`: 1 faces, e.g. (-0.3,0.4)
- `level_4`: 1 faces, e.g. (-0.3,0.5)
<!-- measured:end -->
