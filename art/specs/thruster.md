---
id: thruster
name: Thruster M1
family: gear
code: art/gear.py
---
## Job
The inside of a mark 1 engine, placed in Fit behind the grid.

## Look
The rocket: a grey and a copper tank, a pump with a blue port and a copper bell wound with cooling pipes, down to a collar on the stern wall.

## Never
A gap between the engine and the stern wall.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.8 x 1.28 x 0.57 cells (across x along x height); lowest z 0, highest z 0.57.
- Triangles: 520.
- Materials by surface area: `metal_dark` 26%, `metal_mid` 26%, `lab_copper` 21%, `deck_plate` 12%, `mod_engine` 7%, `metal` 6%, `metal_light` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.1 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.06.
```
56655665
56655665
56655665
.556655.
...77...
..5775..
...66...
.356653.
0.5775.0
0.6776.0
16.88.61
169..961
```
Paint map of what is seen from above:
```
h.e...b.
e.eebb.b
e.eeb.bb
..egg.b.
...ad...
.f....f.
...bb...
...bb...
..d.dd..
..d.dd..
..b.bb..
..c.cc..
```
Key: `a` = `deck_plate`, `b` = `lab_copper`, `c` = `metal_dark`, `d` = `metal_mid`, `e` = `metal`, `f` = `mod_engine`, `g` = `metal_light`, `h` = `metal_black`.

### Lit faces (the only glow)
- `level_1`: 1 faces, e.g. (-0.3,0.3)
- `level_2`: 1 faces, e.g. (-0.3,0.4)
- `level_3`: 1 faces, e.g. (-0.3,0.4)
- `level_4`: 1 faces, e.g. (-0.3,0.5)
- `engine_glow`: 1 faces, e.g. (0.0,-0.0)
<!-- measured:end -->
