---
id: hole_black
name: Hole Black
family: space
code: art/space.py
---
## Job
The black hole in the play plane, 30 cells across.

## Look
A black faceted ball with a flat disc of three glowing rings round it (hot white inside to dull orange outside), tilted a little toward the camera, and one thin bright ring tight round the ball.

## Never
Anything bright outside the disc.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 30.08 x 28.18 x 9.26 cells (across x along x height); lowest z -4.58, highest z 4.67.
- Triangles: 1232.
- Materials by surface area: `hole_disc_2` 43%, `hole_disc_3` 29%, `hole_disc_1` 22%, `hole` 5%, `hole_ring` 1%.
- Anchors: none.
### Top view (front = top row, one character = 2.51 x 2.56 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.58 up in steps of 1.03.
```
..0.0.000...
.1.11.111.1.
2.12222221.2
.23333333323
33344564433.
444446644444
555555555555
.6666666666.
.677776777.6
.7.78.787.7.
..8.8.98.8..
```
Paint map of what is seen from above:
```
...b.bb.b...
..b.aaaa.b..
.baaaaaaaab.
ba.acccca.ab
baaccddccaab
.aaccddccaa.
b.acccccca.b
.aaaccccaaab
.b.aaaaaa.b.
..b.aaaa.b..
...b.bb.b...
```
Key: `a` = `hole_disc_2`, `b` = `hole_disc_3`, `c` = `hole_disc_1`, `d` = `hole`.

### Lit faces (the only glow)
- `hole_disc_1`: 192 faces, e.g. (-1.0,7.2) (1.0,7.0) (-2.9,6.7) (2.8,6.4) (-0.9,6.2) (-0.9,6.2) (0.8,6.1) (0.8,6.0) (-2.5,5.8) (-2.5,5.7) ...
- `hole_disc_2`: 192 faces, e.g. (1.7,12.0) (-1.6,11.8) (-4.8,11.0) (1.5,10.9) (-1.5,10.8) (-1.5,10.8) (1.5,10.8) (4.7,10.8) (-4.4,10.0) (-4.4,10.0) ...
- `hole_ring`: 96 faces, e.g. (0.4,2.9) (-0.4,2.8) (-0.4,2.7) (0.4,2.7) (0.4,2.7) (-1.1,2.6) (-0.4,2.6) (1.1,2.6) (-1.1,2.5) (-0.3,2.5) ...
- `hole_disc_3`: 96 faces, e.g. (-1.9,13.8) (1.9,13.6) (-5.7,13.1) (-1.8,12.9) (-1.8,12.9) (1.8,12.9) (1.8,12.8) (5.5,12.6) (-5.3,12.2) (-5.3,12.1) ...
<!-- measured:end -->
