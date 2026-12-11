---
id: krett_scout
name: Krett Scout
family: aliens
code: art/aliens.py
---
## Job
A Krett scout, hostile.

## Look
Krett scout, 4 cells long: one arrowhead and two blades. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.35 x 4.66 x 0.93 cells (across x along x height); lowest z -0.3, highest z 0.63.
- Triangles: 100.
- Materials by surface area: `krett_1` 56%, `krett_2` 24%, `krett_3` 17%, `krett_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.37 x 0.39 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.30 up in steps of 0.10.
```
....7....
....9....
.........
...383...
..82728..
...898...
3.3.0.3.3
.47...74.
.........
36.....63
.4.....4.
7.......7
```
Paint map of what is seen from above:
```
.........
.........
.........
...bab...
.........
.a..b....
....a....
..b...b..
.........
.........
.b.....b.
.........
```
Key: `a` = `krett_2`, `b` = `krett_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -0.60, 0.00)
- `laser_0` at (0.00, 2.00, 0.20)

### Lit faces (the only glow)
- `krett_glow`: 6 faces, e.g. (0.0,1.3) (-0.1,0.5) (0.0,0.5) (0.0,0.5) (0.1,0.5) (0.0,-0.3)
<!-- measured:end -->
