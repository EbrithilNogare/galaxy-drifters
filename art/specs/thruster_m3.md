---
id: thruster_m3
name: Thruster M3
family: gear
code: art/gear.py
---
## Job
The inside of a mark 3 engine, placed in Fit behind the grid.

## Look
Two turbines side by side with a spine between them that carries the level lamps, blowing into one flat duct.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.84 x 1.27 x 0.53 cells (across x along x height); lowest z 0, highest z 0.53.
- Triangles: 716.
- Materials by surface area: `mod_engine` 34%, `metal_mid` 26%, `deck_plate` 9%, `lab_copper` 9%, `metal` 7%, `metal_dark` 6%, `metal_light` 5%, `metal_black` 4%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
68866886
68899886
67799776
67799776
67799776
68899886
........
68888886
3..88..3
07777670
6......6
67777676
```
Paint map of what is seen from above:
```
bee.beeb
g.gggg.g
.bdbbdb.
.ccbgcc.
bbbbabbb
....k...
.hhhhhh.
....h...
bff.bffb
........
.dd.edd.
....d...
```
Key: `a` = `deck_plate`, `b` = `mod_engine`, `c` = `metal_mid`, `d` = `metal_dark`, `e` = `metal_light`, `f` = `metal`, `g` = `metal_black`, `h` = `lab_copper`, `k` = `level_1`.

### Lit faces (the only glow)
- `engine_glow`: 2 faces, e.g. (-0.2,-0.2) (0.2,-0.2)
- `level_1`: 1 faces, e.g. (0.0,-0.1)
- `level_2`: 1 faces, e.g. (0.0,0.0)
- `level_3`: 1 faces, e.g. (0.0,0.2)
- `level_4`: 1 faces, e.g. (0.0,0.3)
<!-- measured:end -->
