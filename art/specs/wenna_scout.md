---
id: wenna_scout
name: Wenna Scout
family: aliens
code: art/aliens.py
---
## Job
A Wenna scout, hostile.

## Look
Wenna scout, 4 cells long: one rock under a kite of web. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.67 x 4.13 x 1.23 cells (across x along x height); lowest z -0.61, highest z 0.63.
- Triangles: 311.
- Materials by surface area: `wenna_2` 43%, `wenna_3` 38%, `wenna_1` 17%, `wenna_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.33 x 0.34 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.61 up in steps of 0.14.
```
...66...
........
..6..6..
.6.66.6.
........
6..66..6
..6.565.
..57674.
.590827.
.606876.
.670764.
.44764..
```
Paint map of what is seen from above:
```
....d...
........
........
...bbb..
..ab.a..
........
........
..bacb..
.b.a.ab.
.abaaaa.
.aaaaab.
..bbab..
```
Key: `a` = `wenna_2`, `b` = `wenna_3`, `c` = `wenna_1`, `d` = `wenna_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.00)
- `laser_0` at (0.00, 1.90, 0.20)

### Lit faces (the only glow)
- `wenna_glow`: 8 faces, e.g. (0.0,2.1) (-0.1,2.0) (0.1,2.0) (0.0,1.9) (0.0,1.9) (-0.1,1.8) (0.1,1.8) (0.0,1.7)
<!-- measured:end -->
