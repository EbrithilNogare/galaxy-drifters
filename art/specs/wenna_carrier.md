---
id: wenna_carrier
name: Wenna Carrier
family: aliens
code: art/aliens.py
---
## Job
A Wenna carrier, hostile.

## Look
Wenna carrier, 16 cells long: a web wheel between five rocks with egg sacs (its scouts). Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 15.11 x 14.57 x 2.11 cells (across x along x height); lowest z -1.03, highest z 1.08.
- Triangles: 2299.
- Materials by surface area: `wenna_1` 43%, `wenna_3` 36%, `wenna_2` 21%.
- Anchors: laser x5.
### Top view (front = top row, one character = 1.26 x 1.21 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.03 up in steps of 0.23.
```
.....77.....
.....67.....
.....55.....
54..6556....
87.585585.77
765547755576
..56689565..
..58567584..
...556655...
...558855...
..76.55.764.
.477....785.
```
Paint map of what is seen from above:
```
.....bb.....
.....bb.....
.....c......
....cc.c....
cb.ca..ac.bb
bbcc.ba.ccbb
..c.bbbc.c..
..cacbbcac..
...cca.cc...
...c.cc.c...
..bb....bb..
..bb....bb..
```
Key: `a` = `wenna_1`, `b` = `wenna_2`, `c` = `wenna_3`.

### Anchors (x, y, z in cells)
- `laser_0` at (0.00, 6.80, 0.50)
- `laser_1` at (-6.47, 2.10, 0.50)
- `laser_2` at (6.47, 2.10, 0.50)
- `laser_3` at (-4.00, -5.50, 0.50)
- `laser_4` at (4.00, -5.50, 0.50)

### Lit faces (the only glow)
- `wenna_glow`: 40 faces, e.g. (-1.9,2.8) (1.9,2.8) (-2.0,2.7) (-1.9,2.7) (-1.9,2.7) (-1.9,2.7) (1.9,2.7) (1.9,2.7) (1.9,2.7) (2.0,2.7) ...
<!-- measured:end -->
