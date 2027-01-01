---
id: thruster
name: Thruster M1
family: gear
code: art/gear.py
---
## Job
The inside of a mark 1 engine, placed in Fit behind the grid.

## Look
The rocket: a grey and a copper tank, a pump with a blue port and a copper bell wound with cooling pipes, down to a collar on the stern wall. A name plate across both tanks carries the four level lamps.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.8 x 1.26 x 0.57 cells (across x along x height); lowest z 0, highest z 0.57.
- Triangles: 536.
- Materials by surface area: `mod_engine` 25%, `metal_mid` 23%, `lab_copper` 19%, `deck_plate` 11%, `metal_dark` 11%, `metal` 6%, `metal_light` 2%, `metal_black` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
58655685
58888885
58888885
.556655.
...77...
..5775..
...66...
.356653.
0.5775.0
06688660
16.88.61
169..961
```
Paint map of what is seen from above:
```
c.f.c.bc
f.ffgb.b
f.ffb.bb
..fhh.b.
c..ae..c
.c....c.
...bb...
...bb...
c.e.ce.c
..e.ee..
..b.bb..
..d.dd..
```
Key: `a` = `deck_plate`, `b` = `lab_copper`, `c` = `mod_engine`, `d` = `metal_dark`, `e` = `metal_mid`, `f` = `metal`, `g` = `metal_black`, `h` = `metal_light`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.2,0.3)
- `level_2`: 1 faces, e.g. (-0.1,0.3)
- `level_3`: 1 faces, e.g. (0.1,0.3)
- `level_4`: 1 faces, e.g. (0.2,0.3)
- `engine_glow`: 1 faces, e.g. (0.0,-0.0)
<!-- measured:end -->
