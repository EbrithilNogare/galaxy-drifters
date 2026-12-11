---
id: astation_wenna
name: Wenna Station
family: aliens
code: art/aliens.py
---
## Job
The station of one species: sell, buy, save, respawn.

## Look
The species' shape rule at station size (150 cells) with a dock in the middle: a web between asteroids, threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 144.22 x 143.99 x 16.78 cells (across x along x height); lowest z -8.38, highest z 8.4.
- Triangles: 9388.
- Materials by surface area: `wenna_1` 37%, `wenna_3` 36%, `wenna_2` 26%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.02 x 12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -8.38 up in steps of 1.86.
```
.....776....
..664795366.
.577345.576.
..753333466.
.3333333333.
775333333376
786333333367
66.333333334
..433333377.
.6763333688.
..763763686.
.....775....
```
Paint map of what is seen from above:
```
.....aaa....
..bbbaab.a..
.aaabaa.aaa.
..abbbbbbab.
.bbbbbbbbbb.
aabbbbbbbbaa
aaabbbabbbba
ab.bbbbbbbb.
..abbbbbbab.
.baabbbbaaa.
..aabaabaaa.
.....ba.....
```
Key: `a` = `wenna_2`, `b` = `wenna_3`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -2.70)

### Lit faces (the only glow)
- `wenna_glow`: 64 faces, e.g. (0.0,43.0) (-0.9,42.5) (0.9,42.5) (-0.0,42.0) (0.0,42.0) (-0.9,41.5) (0.9,41.5) (0.0,41.0) (-29.7,30.7) (29.7,30.7) ...
<!-- measured:end -->
