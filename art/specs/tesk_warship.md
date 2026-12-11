---
id: tesk_warship
name: Tesk Warship
family: aliens
code: art/aliens.py
---
## Job
A Tesk warship, hostile.

## Look
Tesk warship, 12 cells long: a diamond with a gun diamond at each corner. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.2 x 12.2 x 1.46 cells (across x along x height); lowest z -0.6, highest z 0.86.
- Triangles: 1500.
- Materials by surface area: `tesk_1` 76%, `tesk_2` 13%, `tesk_3` 11%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.02 x 1.02 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.60 up in steps of 0.16.
```
.....56.....
....3663....
.....46.....
....2682....
.3.228822.3.
666889988666
56468.986465
.3.228822.3.
....2682....
.....46.....
....3663....
.....56.....
```
Paint map of what is seen from above:
```
.....bb.....
....cbac....
......c.....
.....dc.....
.c..b.cb..c.
bacccbacccab
bb.d.bb.d.bb
.c..b.cb..c.
.....dc.....
......c.....
....cbac....
.....bb.....
```
Key: `a` = `tesk_1`, `b` = `tesk_2`, `c` = `tesk_3`, `d` = `tesk_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -6.00, 0.00)
- `laser_0` at (0.00, 4.90, 0.40)
- `laser_1` at (-4.90, 0.00, 0.40)
- `laser_2` at (4.90, 0.00, 0.40)
- `laser_3` at (0.00, -4.90, 0.40)

### Lit faces (the only glow)
- `tesk_glow`: 96 faces, e.g. (-0.1,4.0) (0.1,4.0) (-0.1,3.9) (0.0,3.9) (0.0,3.9) (0.1,3.9) (-1.0,3.0) (-0.9,3.0) (0.9,3.0) (1.0,3.0) ...
<!-- measured:end -->
