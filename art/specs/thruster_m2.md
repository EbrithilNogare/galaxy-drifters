---
id: thruster_m2
name: Thruster M2
family: gear
code: art/gear.py
---
## Job
The inside of a mark 2 engine, placed in Fit behind the grid.

## Look
One wide turbine: intake dome, three teal compressor rings, a copper combustion band, a flat duct into the stern wall.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.8 x 1.28 x 0.56 cells (across x along x height); lowest z 0, highest z 0.56.
- Triangles: 374.
- Materials by surface area: `metal_mid` 25%, `metal_dark` 20%, `mod_engine` 18%, `deck_plate` 11%, `lab_copper` 8%, `metal` 7%, `metal_black` 4%, `metal_light` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
16.88.60
1658856.
.629926.
.628826.
.6.88.6.
.658856.
...88...
.669966.
0.2..2.0
0.5775.0
16....61
16577561
```
Paint map of what is seen from above:
```
h...g...
l.h.hh..
..d.dd..
..c.cc..
...ai...
..d.dd..
..f.ff..
........
..e.ee..
........
...bb...
....b...
```
Key: `a` = `deck_plate`, `b` = `metal_dark`, `c` = `metal_mid`, `d` = `mod_engine`, `e` = `metal`, `f` = `lab_copper`, `g` = `metal_light`, `h` = `metal_black`, `i` = `mod_power`, `l` = `level_2`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.3,0.3)
- `level_2`: 1 faces, e.g. (-0.3,0.4)
- `level_3`: 1 faces, e.g. (-0.3,0.4)
- `level_4`: 1 faces, e.g. (-0.3,0.5)
- `engine_glow`: 1 faces, e.g. (0.0,-0.2)
<!-- measured:end -->
