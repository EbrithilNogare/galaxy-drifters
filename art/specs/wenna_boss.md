---
id: wenna_boss
name: Wenna Boss
family: aliens
code: art/aliens.py
---
## Job
A Wenna boss, hostile.

## Look
Wenna boss, 22 cells long: a web cathedral round a big rock. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 21.99 x 21.63 x 6.31 cells (across x along x height); lowest z -2.41, highest z 3.9.
- Triangles: 3933.
- Materials by surface area: `wenna_3` 35%, `wenna_1` 32%, `wenna_2` 31%, `wenna_glow` 1%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.83 x 1.8 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.41 up in steps of 0.70.
```
.....54.....
.5543443454.
.4543553454.
.4455555543.
.3355665533.
444579955444
445579965444
.3355575533.
.4455555544.
.5543553455.
.4443443454.
.....44.....
```
Paint map of what is seen from above:
```
.....aa.....
.abbbabbaab.
.aabbbb.aaa.
.bacbbbcbbb.
.b.baaabbbb.
aabaaaaaa.aa
abbcaaaabbaa
.bbbbaabb.b.
.bbcbbbcbbb.
.aaa.b.bbaa.
.aaabaabaaa.
.....aa.....
```
Key: `a` = `wenna_2`, `b` = `wenna_3`, `c` = `wenna_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -9.50, 0.00)
- `laser_0` at (0.00, 9.50, 0.80)
- `laser_1` at (-9.50, -0.00, 0.80)
- `laser_2` at (9.50, 0.00, 0.80)
- `laser_3` at (0.00, -9.50, 0.80)

### Lit faces (the only glow)
- `wenna_glow`: 72 faces, e.g. (0.0,5.5) (-0.2,5.4) (0.2,5.4) (-0.0,5.2) (0.0,5.2) (-0.2,5.1) (0.2,5.1) (0.0,5.0) (-3.7,4.0) (3.7,4.0) ...
<!-- measured:end -->
