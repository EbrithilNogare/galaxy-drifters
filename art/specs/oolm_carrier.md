---
id: oolm_carrier
name: Oolm Carrier
family: aliens
code: art/aliens.py
---
## Job
A Oolm carrier, hostile.

## Look
Oolm carrier, 16 cells long: a big bell with buds on its skirt. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.39 x 16.59 x 6.35 cells (across x along x height); lowest z -2.5, highest z 3.85.
- Triangles: 1330.
- Materials by surface area: `oolm_1` 49%, `oolm_2` 27%, `oolm_3` 23%, `oolm_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 1.34 x 1.38 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.50 up in steps of 0.71.
```
..1..21...
..145451..
..5.77542.
024799754.
245.997542
344777.533
2345.54532
.33344333.
.13333331.
..333333..
..333333..
..333333..
```
Paint map of what is seen from above:
```
..b.......
..........
...aa.a.b.
b...aa.a..
b.aa.aa..b
aa.aaaa.aa
baa..a.aa.
.aaaaaaaa.
..babaab..
..bbbbbb..
..bbbbbb..
..bbbbbb..
```
Key: `a` = `oolm_3`, `b` = `oolm_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.00)
- `laser_0` at (0.00, 7.00, 1.00)

### Lit faces (the only glow)
- `oolm_glow`: 56 faces, e.g. (0.0,2.9) (-0.3,2.7) (0.3,2.7) (0.0,2.5) (0.0,2.5) (-0.3,2.3) (0.3,2.3) (0.0,2.1) (-5.6,0.9) (5.6,0.9) ...
<!-- measured:end -->
