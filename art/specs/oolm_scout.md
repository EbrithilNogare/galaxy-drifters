---
id: oolm_scout
name: Oolm Scout
family: aliens
code: art/aliens.py
---
## Job
A Oolm scout, hostile.

## Look
Oolm scout, 4 cells long: one small bell. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.75 x 5.19 x 1.65 cells (across x along x height); lowest z -0.65, highest z 1.
- Triangles: 356.
- Materials by surface area: `oolm_1` 50%, `oolm_2` 29%, `oolm_3` 21%, `oolm_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.46 x 0.43 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.65 up in steps of 0.18.
```
..12..
255551
1.77.2
5.9975
4777.4
155552
..44..
.22222
22222.
22222.
.22222
2222..
```
Paint map of what is seen from above:
```
......
.....b
b.a.a.
.aaa..
.aaaa.
b..a.b
...b..
.bbbb.
b.bbb.
......
.b.bbb
......
```
Key: `a` = `oolm_3`, `b` = `oolm_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -0.40, 0.00)
- `laser_0` at (0.00, 1.60, 0.30)

### Lit faces (the only glow)
- `oolm_glow`: 8 faces, e.g. (-0.1,0.9) (0.0,0.9) (0.1,0.9) (-0.0,0.8) (0.0,0.8) (-0.1,0.7) (0.0,0.7) (0.1,0.7)
<!-- measured:end -->
