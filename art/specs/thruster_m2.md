---
id: thruster_m2
name: Thruster M2
family: gear
code: art/gear.py
---
## Job
The inside of a mark 2 engine, placed in Fit behind the grid.

## Look
One wide turbine: intake dome, three teal compressor rings, a copper combustion band, a flat duct into the stern wall. A spine on top of it carries the four level lamps.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.8 x 1.27 x 0.58 cells (across x along x height); lowest z 0, highest z 0.58.
- Triangles: 378.
- Materials by surface area: `mod_engine` 37%, `metal_mid` 24%, `deck_plate` 11%, `lab_copper` 8%, `metal` 7%, `metal_dark` 6%, `metal_black` 4%, `metal_light` 3%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
06.88.60
06588560
.629926.
.629926.
.6.99.6.
.659956.
...99...
.658856.
0.2..2.0
0.5665.0
16....61
16566561
```
Paint map of what is seen from above:
```
b...b..b
..e.ee..
..b.cb..
..d.dd..
b.baeb.b
....k...
..g.gg..
........
b.f.bf.b
........
...cc...
....c...
```
Key: `a` = `deck_plate`, `b` = `mod_engine`, `c` = `metal_dark`, `d` = `metal_mid`, `e` = `metal_black`, `f` = `metal`, `g` = `lab_copper`, `k` = `level_1`.

### Lit faces (the only glow)
- `engine_glow`: 1 faces, e.g. (0.0,-0.2)
- `level_1`: 1 faces, e.g. (0.0,-0.1)
- `level_2`: 1 faces, e.g. (0.0,-0.0)
- `level_3`: 1 faces, e.g. (0.0,0.1)
- `level_4`: 1 faces, e.g. (0.0,0.2)
<!-- measured:end -->
