---
id: tesk_boss
name: Tesk Boss
family: aliens
code: art/aliens.py
---
## Job
A Tesk boss, hostile.

## Look
Tesk boss, 22 cells long: a five-step diamond inside a ring of diamonds. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 22.2 x 22.2 x 2.1 cells (across x along x height); lowest z -0.8, highest z 1.3.
- Triangles: 1812.
- Materials by surface area: `tesk_1` 74%, `tesk_3` 13%, `tesk_2` 12%, `tesk_glow` 1%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.85 x 1.85 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.80 up in steps of 0.23.
```
.....44.....
..4..44..4..
.444.33.444.
..4..66..4..
....1881....
443689986344
44368.986344
....1881....
..4..66..4..
.444.33.444.
..4..44..4..
.....44.....
```
Paint map of what is seen from above:
```
.....ba.....
..c.bbbb.c..
.ca...c..ac.
.....dc.....
.b..b.cb..b.
abcccbacccba
bb.d.bb.d.bb
.b..b.cb..b.
.....dc.....
.ca...c..ac.
..c.bbbb.c..
.....ba.....
```
Key: `a` = `tesk_1`, `b` = `tesk_2`, `c` = `tesk_3`, `d` = `tesk_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -11.00, 0.00)
- `laser_0` at (0.00, 9.60, 0.30)
- `laser_1` at (-9.60, -0.00, 0.30)
- `laser_2` at (9.60, 0.00, 0.30)
- `laser_3` at (0.00, -9.60, 0.30)

### Lit faces (the only glow)
- `tesk_glow`: 102 faces, e.g. (-0.1,6.4) (0.0,6.4) (0.0,6.4) (0.1,6.4) (-0.1,6.3) (0.1,6.3) (-1.7,4.8) (-1.6,4.8) (-1.6,4.8) (-1.5,4.8) ...
<!-- measured:end -->
