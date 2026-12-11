---
id: wenna_warship
name: Wenna Warship
family: aliens
code: art/aliens.py
---
## Job
A Wenna warship, hostile.

## Look
Wenna warship, 12 cells long: three rocks and web sails. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.37 x 10.11 x 2.45 cells (across x along x height); lowest z -1.15, highest z 1.3.
- Triangles: 1034.
- Materials by surface area: `wenna_3` 41%, `wenna_2` 35%, `wenna_1` 22%, `wenna_glow` 2%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.86 x 0.84 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.15 up in steps of 0.27.
```
....5676....
....5775....
....4765....
....5665....
...5.55.....
..555...55..
.....66.55..
..5..66..5..
47755..55776
6976.5..6788
857655556756
4665.55.4684
```
Paint map of what is seen from above:
```
....baab....
....aaaa....
....abab....
....bbbb....
....bbb.....
...a....a...
...b.c..b...
..b.....bb..
bbab....bbab
aaaa....aaaa
baabbab.baab
.ba..c...ab.
```
Key: `a` = `wenna_2`, `b` = `wenna_3`, `c` = `wenna_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.00, 0.00)
- `laser_0` at (0.00, 4.20, 0.80)
- `laser_1` at (-3.60, -2.80, 0.80)
- `laser_2` at (3.60, -2.80, 0.80)

### Lit faces (the only glow)
- `wenna_glow`: 32 faces, e.g. (-2.4,1.1) (2.4,1.1) (-2.6,1.0) (-2.3,1.0) (2.3,1.0) (2.6,1.0) (-2.6,0.9) (-2.4,0.9) (-2.4,0.9) (-2.3,0.9) ...
<!-- measured:end -->
