---
id: tesk_carrier
name: Tesk Carrier
family: aliens
code: art/aliens.py
---
## Job
A Tesk carrier, hostile.

## Look
Tesk carrier, 16 cells long: a 3 x 3 lattice of diamonds. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 15.68 x 15.68 x 1.11 cells (across x along x height); lowest z -0.5, highest z 0.61.
- Triangles: 1620.
- Materials by surface area: `tesk_1` 82%, `tesk_3` 10%, `tesk_2` 8%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 1.31 x 1.31 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.12.
```
.....45.....
....4664....
...5.45.5...
..56544565..
.4.5.77.5.4.
565479974565
464473974464
.4.5.77.5.4.
..56544565..
...5.45.5...
....4664....
.....45.....
```
Paint map of what is seen from above:
```
.....cc.....
....b.ab....
...bccccb...
..bac..cab..
.bcccdbcccb.
cac.bcab.cac
c.c.dccd.c.c
.bcccdbcccb.
..bac..cab..
...bccccb...
....b.ab....
.....cc.....
```
Key: `a` = `tesk_1`, `b` = `tesk_3`, `c` = `tesk_2`, `d` = `tesk_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -6.50, 0.00)
- `laser_0` at (0.00, 6.50, 0.20)

### Lit faces (the only glow)
- `tesk_glow`: 96 faces, e.g. (-0.0,2.2) (0.0,2.2) (-0.0,2.1) (0.0,2.1) (0.0,2.1) (0.0,2.1) (-0.6,1.7) (-0.5,1.7) (0.5,1.7) (0.6,1.7) ...
<!-- measured:end -->
