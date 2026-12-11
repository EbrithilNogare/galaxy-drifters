---
id: stone_c
name: Stone C
family: rocks
code: art/rocks.py
---
## Job
The field round the ore rocks and the Belt.

## Look
A plain rock without ore, 1 to 6 cells, very few triangles (variant c).

## Never
Glow, symmetry.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.63 x 4.69 x 2.67 cells (across x along x height); lowest z -1.36, highest z 1.32.
- Triangles: 80.
- Materials by surface area: `rock` 49%, `rock_dark` 40%, `rock_light` 11%.
- Anchors: none.
### Top view (front = top row, one character = 0.47 x 0.47 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.36 up in steps of 0.30.
```
..4.74.6.4..
....2.....7.
.6....8...2.
.4.7....1..4
26.1.9..8.6.
............
4..8....0..4
.26.0.7..6..
....2....4..
..4.74.6....
```
Paint map of what is seen from above:
```
......a.....
...aa...a...
............
..a..a..aaa.
..a.b..a...a
.......a.a..
.ab..b..a.b.
.a.ab.......
..a...b.a...
............
```
Key: `a` = `rock`, `b` = `rock_light`.
<!-- measured:end -->
