---
id: planet_moon
name: Planet Moon
family: space
code: art/space.py
---
## Job
Background: where you are. Dull and simple, so ships and rocks stand out.

## Look
A faceted ball with flat colour patches, no textures: small and grey.

## Never
Detail that competes with ships, glow.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.37 x 2.3 x 2.27 cells (across x along x height); lowest z -1.16, highest z 1.11.
- Triangles: 80.
- Materials by surface area: `moon_1` 43%, `moon_2` 29%, `moon_3` 28%.
- Anchors: none.
### Top view (front = top row, one character = 0.2 x 0.19 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.16 up in steps of 0.25.
```
....24.6.4..
..4.6..2....
.1........7.
.6..0.8.....
4..8....0..4
............
260..9..8.6.
............
4..8....0..4
.6..0.8..27.
....6..2.4..
..4.24.6....
```
Paint map of what is seen from above:
```
............
......a.....
...ba...c...
............
..a..b..c...
.......a.a..
..a.b.......
.a...a.b.a..
........b...
...ca...c...
......a.....
............
```
Key: `a` = `moon_1`, `b` = `moon_3`, `c` = `moon_2`.
<!-- measured:end -->
