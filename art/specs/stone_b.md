---
id: stone_b
name: Stone B
family: rocks
code: art/rocks.py
---
## Job
The field round the ore rocks and the Belt.

## Look
A plain rock without ore, 1 to 6 cells, very few triangles (variant b).

## Never
Glow, symmetry.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.76 x 2.61 x 1.68 cells (across x along x height); lowest z -0.86, highest z 0.82.
- Triangles: 80.
- Materials by surface area: `rock` 59%, `rock_dark` 39%, `rock_light` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.31 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.86 up in steps of 0.19.
```
....24.6.4..
.64.7..2..2.
.2.80.8..6..
.4.....1..4.
26.1.8...826
.429.0..16.4
.6.....84.2.
..4.74.2....
```
Paint map of what is seen from above:
```
.....a......
..a...aa.a..
.a..a.....a.
.....a.aa.a.
a.a.a..a..a.
.a...a..a..a
...ba.......
..a..a.a....
```
Key: `a` = `rock`, `b` = `rock_light`.
<!-- measured:end -->
