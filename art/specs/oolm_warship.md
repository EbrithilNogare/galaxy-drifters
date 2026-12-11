---
id: oolm_warship
name: Oolm Warship
family: aliens
code: art/aliens.py
---
## Job
A Oolm warship, hostile.

## Look
Oolm warship, 12 cells long: three bells fused. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.45 x 12.47 x 3.3 cells (across x along x height); lowest z -1.3, highest z 2.
- Triangles: 796.
- Materials by surface area: `oolm_1` 49%, `oolm_2` 27%, `oolm_3` 23%, `oolm_glow` 1%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 1.05 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.30 up in steps of 0.37.
```
...112...
.0257510.
..579751.
.1579751.
255575551
568625865
568526865
165525652
.3333333.
.3333333.
.3333333.
.2333333.
```
Paint map of what is seen from above:
```
.........
....a....
...aaa...
....aab..
..baa....
baaabaaa.
.aaa.aaa.
..a.b..ab
.bbbbbbb.
.bbbbbbb.
..bbbbbb.
.........
```
Key: `a` = `oolm_3`, `b` = `oolm_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.00, 0.00)
- `laser_0` at (0.00, 5.08, 0.60)
- `laser_1` at (-2.40, 1.56, 0.60)
- `laser_2` at (2.40, 1.56, 0.60)

### Lit faces (the only glow)
- `oolm_glow`: 24 faces, e.g. (0.0,3.2) (-0.2,3.1) (0.2,3.1) (-0.0,3.0) (0.0,3.0) (-0.2,2.9) (0.2,2.9) (0.0,2.8) (-2.4,-0.0) (2.4,-0.0) ...
<!-- measured:end -->
