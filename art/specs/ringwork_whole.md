---
id: ringwork_whole
name: Ringwork Whole
family: space
code: art/aliens.py
---
## Job
What the Tesk have finished round the star of Setik, their home. A player who has seen the half-built one at Tessar understands at once: this is what they mean to build everywhere, and here it is done.

## Look
Two squares, one inside the other, the inner one turned against the outer: the Tesk shape at the size of a star. The outer one stands on its corner and is built of the same stepped blocks and corner towers as `ringwork_half`. The inner one lies straight, lower and slimmer: a stepped wall with a small tower on each corner, and each of these towers touches the middle of an outer side. A row of small square lights runs along every side toward the star, and all eight towers are lit on top.

## Never
Gaps, frames, pegs or spare parts (that is Tessar), anything crooked, round shapes, human windows, hazard stripes or hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 89.1 x 89.1 x 5.1 cells (across x along x height); lowest z -3, highest z 2.1.
- Triangles: 2816.
- Materials by surface area: `tesk_1` 71%, `tesk_2` 25%, `tesk_3` 4%.
- Anchors: none.
### Top view (front = top row, one character = 7.42 x 7.42 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -3.00 up in steps of 0.57.
```
.....99.....
....6996....
...366663...
..364..463..
.6645445466.
996.4..4.699
996.4..4.699
.6645445466.
..364..463..
...366663...
....6996....
.....99.....
```
Paint map of what is seen from above:
```
.....aa.....
....aaaa....
...aaaaaa...
..aaa..aaa..
.aaaaaaaaaa.
aaa.a..a.aaa
aaa.a..a.aaa
.aaaaaaaaaa.
..aaa..aaa..
...aaaaaa...
....aaaa....
.....aa.....
```
Key: `a` = `tesk_2`.

### Lit faces (the only glow)
- `tesk_glow`: 52 faces, e.g. (0.0,36.8) (3.5,33.2) (-4.4,27.5) (4.4,27.5) (-10.2,21.7) (10.2,21.7) (-16.0,16.0) (16.0,16.0) (-13.4,13.4) (13.4,13.4) ...
<!-- measured:end -->
