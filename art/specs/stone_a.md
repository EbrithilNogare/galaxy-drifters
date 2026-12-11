---
id: stone_a
name: Stone A
family: rocks
code: art/rocks.py
---
## Job
The field round the ore rocks and the Belt.

## Look
A plain rock without ore, 1 to 6 cells, very few triangles (variant a).

## Never
Glow, symmetry.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.28 x 1 x 0.82 cells (across x along x height); lowest z -0.4, highest z 0.42.
- Triangles: 80.
- Materials by surface area: `rock` 58%, `rock_dark` 37%, `rock_light` 5%.
- Anchors: none.
### Top view (front = top row, one character = 0.11 x 0.11 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.09.
```
....7.4.....
..4.2..6.4..
.16..082..7.
4..9....02.4
260...8.7.26
............
4..7..7.0..4
.61..0..462.
..4.7.46....
```
Paint map of what is seen from above:
```
.....a.b....
......a.....
.b..a...a...
.a...a..a...
a.b.a..a..a.
.....a.a..a.
a.a.....a...
...a.aa.a...
............
```
Key: `a` = `rock`, `b` = `rock_light`.
<!-- measured:end -->
