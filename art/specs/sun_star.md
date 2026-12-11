---
id: sun_star
name: Sun Star
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A faceted ball with patches of three shades (`sun`, `sun_hot`, `sun_dark`, tinted by the star colour); the glow round it is the game.

## Never
Detail that competes with ships.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.12 x 10.2 x 10.11 cells (across x along x height); lowest z -5.18, highest z 4.92.
- Triangles: 320.
- Materials by surface area: `sun` 66%, `sun_dark` 17%, `sun_hot` 16%.
- Anchors: none.
### Top view (front = top row, one character = 0.84 x 0.85 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -5.18 up in steps of 1.12.
```
...435645...
..457..7643.
.667.711.54.
5271088.765.
6.18.0980764
57..8..0.1.5
710888.80876
5718.0880764
527..80..1.5
46.70.81764.
.5626717653.
...535665...
```
Paint map of what is seen from above:
```
............
....abba....
..a.aaaaaa..
.a.a..aa.a..
.aa.ab.aa.a.
.bab.aaaaab.
.aa.aac.cac.
.aaaaa.ca.a.
.b.bb.aabb..
..b.babaaa..
..ccaaba....
.....c......
```
Key: `a` = `sun`, `b` = `sun_hot`, `c` = `sun_dark`.

### Lit faces (the only glow)
- `sun`: 211 faces, e.g. (-0.0,4.9) (0.0,4.9) (0.7,4.9) (0.8,4.9) (-0.1,4.7) (0.1,4.7) (-1.5,4.6) (-1.5,4.6) (1.5,4.6) (-0.8,4.5) ...
- `sun_dark`: 55 faces, e.g. (-0.8,4.9) (-0.8,4.9) (-3.1,3.2) (3.1,3.2) (-2.7,2.9) (-3.9,2.8) (3.8,2.8) (3.6,2.6) (-4.3,2.2) (1.6,2.2) ...
- `sun_hot`: 54 faces, e.g. (1.5,4.7) (-0.5,4.0) (0.5,4.0) (-2.9,3.9) (-2.0,3.9) (0.3,3.8) (-2.7,3.6) (-1.9,3.5) (1.1,3.5) (2.0,3.5) ...
<!-- measured:end -->
