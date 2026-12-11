---
id: krett_warship
name: Krett Warship
family: aliens
code: art/aliens.py
---
## Job
A Krett warship, hostile.

## Look
Krett warship, 12 cells long: stacked chevrons, a forest of blades. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.36 x 13.05 x 1.73 cells (across x along x height); lowest z -0.6, highest z 1.13.
- Triangles: 376.
- Materials by surface area: `krett_1` 63%, `krett_2` 20%, `krett_3` 16%, `krett_glow` 1%.
- Anchors: engine x3, laser x8.
### Top view (front = top row, one character = 1.11 x 1.09 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.60 up in steps of 0.19.
```
......8.....
....5995....
....4484....
...589985...
...783787...
..587.6785..
..78777787..
.5583.53855.
..86555568..
555...0..555
547......745
.6........6.
```
Paint map of what is seen from above:
```
............
.....bb.....
....b.ab....
......b.....
....bbbb....
...ab.bbb...
...bb.abb...
..a.b.ab....
...b..a.b.a.
..b......b..
..b......b..
.b........b.
```
Key: `a` = `krett_2`, `b` = `krett_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (-2.50, -5.20, 0.00)
- `engine_1` at (0.00, -5.20, 0.00)
- `engine_2` at (2.50, -5.20, 0.00)
- `laser_0` at (-1.20, 3.40, 0.90)
- `laser_1` at (1.20, 3.40, 0.90)
- `laser_2` at (-2.10, 1.40, 0.90)
- `laser_3` at (2.10, 1.40, 0.90)
- `laser_4` at (-3.00, -0.60, 0.90)
- `laser_5` at (3.00, -0.60, 0.90)
- `laser_6` at (-3.90, -2.60, 0.90)
- `laser_7` at (3.90, -2.60, 0.90)

### Lit faces (the only glow)
- `krett_glow`: 18 faces, e.g. (0.0,4.7) (-0.1,3.3) (0.0,3.3) (0.0,3.3) (0.1,3.3) (0.0,1.9) (0.0,1.7) (-0.1,0.3) (0.0,0.3) (0.0,0.3) ...
<!-- measured:end -->
