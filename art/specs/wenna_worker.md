---
id: wenna_worker
name: Wenna Worker
family: aliens
code: art/aliens.py
---
## Job
A Wenna worker, hostile.

## Look
Wenna worker, 7 cells long: two rocks with a net hanging between them. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.06 x 6.48 x 1.71 cells (across x along x height); lowest z -0.85, highest z 0.85.
- Triangles: 782.
- Materials by surface area: `wenna_1` 47%, `wenna_3` 34%, `wenna_2` 18%, `wenna_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.59 x 0.59 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.85 up in steps of 0.19.
```
...444.4....
..4......4..
...44444....
.4.444444.4.
.4......4...
..44444.4...
.4...4....4.
4774....4775
6776.4..6886
8886.4.46798
6666....6686
```
Paint map of what is seen from above:
```
....ca.c....
..a......a..
....a.......
..aa.a.a....
...a.a..a...
..aa.a..a...
.a......a.a.
.aa..aa..aa.
bbbb....bbba
bbbb....baba
bbb......bb.
```
Key: `a` = `wenna_3`, `b` = `wenna_2`, `c` = `wenna_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.00, 0.00)
- `laser_0` at (0.00, 3.40, 0.00)

### Lit faces (the only glow)
- `wenna_glow`: 16 faces, e.g. (-1.0,3.6) (1.0,3.6) (-1.1,3.5) (-0.9,3.5) (0.9,3.5) (1.1,3.5) (-1.0,3.4) (-1.0,3.4) (1.0,3.4) (1.0,3.4) ...
<!-- measured:end -->
