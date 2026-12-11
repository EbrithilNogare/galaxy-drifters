---
id: oolm_worker
name: Oolm Worker
family: aliens
code: art/aliens.py
---
## Job
A Oolm worker, hostile.

## Look
Oolm worker, 7 cells long: a bell with a long net of strips. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.23 x 8.64 x 2.54 cells (across x along x height); lowest z -1, highest z 1.54.
- Triangles: 648.
- Materials by surface area: `oolm_1` 53%, `oolm_2` 25%, `oolm_3` 20%, `oolm_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.7 x 0.72 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.00 up in steps of 0.28.
```
..12..
255551
1.77.4
579975
2.7741
255552
333333
333333
333333
333333
333333
.22222
```
Paint map of what is seen from above:
```
......
..a..c
.aaaa.
..aaa.
.a.a..
......
cccccc
cccbc.
......
.ccbcc
ccccc.
......
```
Key: `a` = `oolm_3`, `b` = `oolm_1`, `c` = `oolm_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, 0.00, 0.00)
- `laser_0` at (0.00, 3.00, 0.50)

### Lit faces (the only glow)
- `oolm_glow`: 8 faces, e.g. (0.0,2.0) (-0.1,1.9) (0.1,1.9) (0.0,1.8) (0.0,1.8) (-0.1,1.7) (0.1,1.7) (0.0,1.6)
<!-- measured:end -->
