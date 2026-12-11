---
id: oolm_boss
name: Oolm Boss
family: aliens
code: art/aliens.py
---
## Job
A Oolm boss, hostile.

## Look
Oolm boss, 22 cells long: a colony of many bells. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 14.98 x 21.65 x 5.33 cells (across x along x height); lowest z -2.1, highest z 3.23.
- Triangles: 1730.
- Materials by surface area: `oolm_1` 49%, `oolm_2` 27%, `oolm_3` 23%, `oolm_glow` 1%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 1.87 x 1.8 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.10 up in steps of 0.59.
```
..2442..
.246642.
55455454
56577565
44599544
55577554
56555465
44466444
.346633.
.333333.
.333333.
.333333.
```
Paint map of what is seen from above:
```
...a.b..
.b.aa...
.abaabaa
aaaaaaaa
bbaaaa..
ba.aaaaa
aaa.aaaa
babaa.ab
.bbaabb.
.bbbbbb.
.bbbbbb.
.bbbbbb.
```
Key: `a` = `oolm_3`, `b` = `oolm_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.00, 0.00)
- `laser_0` at (0.00, 8.50, 0.80)
- `laser_1` at (-5.63, 5.25, 0.80)
- `laser_2` at (5.63, 5.25, 0.80)
- `laser_3` at (-5.63, -1.25, 0.80)
- `laser_4` at (5.63, -1.25, 0.80)
- `laser_5` at (-0.00, -4.50, 0.80)

### Lit faces (the only glow)
- `oolm_glow`: 56 faces, e.g. (0.0,7.8) (-0.2,7.7) (0.2,7.7) (0.0,7.6) (0.0,7.6) (-0.2,7.5) (0.2,7.5) (0.0,7.4) (-4.8,5.0) (4.8,5.0) ...
<!-- measured:end -->
