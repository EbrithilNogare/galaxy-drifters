---
id: tesk_scout
name: Tesk Scout
family: aliens
code: art/aliens.py
---
## Job
A Tesk scout, hostile.

## Look
Tesk scout, 4 cells long: one diamond, two steps. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.8 x 3.92 x 0.86 cells (across x along x height); lowest z -0.4, highest z 0.46.
- Triangles: 324.
- Materials by surface area: `tesk_1` 84%, `tesk_3` 13%, `tesk_2` 2%, `tesk_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.31 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.10.
```
....6....
....6....
...484...
..4...4..
.4.....4.
68.999.86
6...9...6
.4.....4.
..4...4..
...484...
....6....
....6....
```
Paint map of what is seen from above:
```
.........
....b....
...d.d...
..c...c..
.d.....d.
b...a...b
.........
.d.....d.
..c...c..
...d.d...
....b....
.........
```
Key: `a` = `tesk_1`, `b` = `tesk_3`, `c` = `tesk_2`, `d` = `tesk_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.00)
- `laser_0` at (0.00, 2.00, 0.00)

### Lit faces (the only glow)
- `tesk_glow`: 96 faces, e.g. (-0.0,1.6) (0.0,1.6) (0.0,1.6) (0.0,1.6) (-0.0,1.5) (0.0,1.5) (-0.3,1.2) (-0.3,1.2) (-0.3,1.2) (-0.3,1.2) ...
<!-- measured:end -->
