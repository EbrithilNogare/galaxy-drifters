---
id: krett_worker
name: Krett Worker
family: aliens
code: art/aliens.py
---
## Job
A Krett worker, hostile.

## Look
Krett worker, 7 cells long: a broad wedge with crystal mandibles for ore. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.74 x 7.81 x 1.23 cells (across x along x height); lowest z -0.4, highest z 0.83.
- Triangles: 136.
- Materials by surface area: `krett_1` 55%, `krett_2` 26%, `krett_3` 18%, `krett_glow` 1%.
- Anchors: engine x2, laser x1.
### Top view (front = top row, one character = 0.67 x 0.65 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.14.
```
..3....3..
....33....
.....8....
....99....
...5385...
.....8....
.35899853.
..7..0.7..
3.8....8.3
.57....75.
35......53
.7......7.
```
Paint map of what is seen from above:
```
..........
..........
.....a....
..........
...b.ab...
.....c....
..b..b.b..
.a...a....
.b......b.
..........
.b......b.
..........
```
Key: `a` = `krett_2`, `b` = `krett_3`, `c` = `krett_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (-1.20, -2.50, 0.00)
- `engine_1` at (1.20, -2.50, 0.00)
- `laser_0` at (0.00, 2.60, 0.50)

### Lit faces (the only glow)
- `krett_glow`: 6 faces, e.g. (0.0,1.3) (-0.1,0.2) (0.0,0.2) (0.0,0.2) (0.1,0.2) (0.0,-0.9)
<!-- measured:end -->
