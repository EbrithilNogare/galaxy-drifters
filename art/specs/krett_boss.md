---
id: krett_boss
name: Krett Boss
family: aliens
code: art/aliens.py
---
## Job
A Krett boss, hostile.

## Look
Krett boss, 22 cells long: a crown of huge blades round a glowing seam. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 17.73 x 18.12 x 2.8 cells (across x along x height); lowest z -0.8, highest z 2.
- Triangles: 312.
- Materials by surface area: `krett_1` 43%, `krett_2` 34%, `krett_3` 22%, `krett_glow` 1%.
- Anchors: engine x3, laser x4.
### Top view (front = top row, one character = 1.48 x 1.51 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.80 up in steps of 0.31.
```
.....37.....
.....77.....
....4334....
....4.74....
...436634...
...476674...
55.497794.55
..53999935..
5.65....56.5
.46.5..5.64.
.54......45.
.65.5..5.56.
```
Paint map of what is seen from above:
```
.....bb.....
.....bb.....
....b..b....
....b.ab....
....b.cb....
...b.cb.b...
...b..a.a...
..baaa...b..
..b......b..
..b......b..
.b........b.
.b........b.
```
Key: `a` = `krett_2`, `b` = `krett_3`, `c` = `krett_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (-3.00, -9.00, 0.00)
- `engine_1` at (0.00, -9.00, 0.00)
- `engine_2` at (3.00, -9.00, 0.00)
- `laser_0` at (-2.00, 1.40, 1.20)
- `laser_1` at (2.00, 1.40, 1.20)
- `laser_2` at (-4.00, -0.20, 1.20)
- `laser_3` at (4.00, -0.20, 1.20)

### Lit faces (the only glow)
- `krett_glow`: 14 faces, e.g. (0.0,6.3) (-0.1,3.0) (0.0,3.0) (0.0,3.0) (0.1,3.0) (0.0,2.0) (-0.4,1.8) (0.5,1.8) (-0.0,1.5) (0.0,1.5) ...
<!-- measured:end -->
