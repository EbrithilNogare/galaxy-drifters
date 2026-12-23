---
id: ore_eye_3
name: The Held Eye 3
family: ores
code: art/ores.py
---
## Job
Voidglass (tier 4): somebody or something shaped it.

## Look
A smooth ball of black glass with a sky of its own (`ore_void`), held in a dark stone cup by five bent stone claws whose tips lean in over it; a ring of light where glass and stone meet (`vein`), small flames of it behind every claw. The middle size.

## Never
Facets on the ball, claws that cover its top, light on the stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.79 x 1.7 cells (across x along x height); lowest z -0.38, highest z 1.32.
- Triangles: 688.
- Materials by surface area: `basalt` 59%, `ore_void` 22%, `vein` 19%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.38 up in steps of 0.19.
```
.....44.....
.....784....
...334672...
.4356796534.
487677876774
476978889684
..577887643.
..469779612.
..76676667..
.478455784..
.434.2..44..
```
Paint map of what is seen from above:
```
......a.....
............
...abaaa....
...acaaa....
aaaacaccaa.a
.aaccccacaa.
..aaabcaca..
..aacaccab..
..aaaaaaa...
...aaa.aa...
..a....a.a..
```
Key: `a` = `basalt`, `b` = `vein`, `c` = `ore_void`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.32)

### Lit faces (the only glow)
- `ore_void`: 320 faces, e.g. (-0.2,0.6) (-0.2,0.6) (-0.2,0.6) (-0.1,0.6) (-0.1,0.6) (-0.1,0.6) (-0.0,0.6) (-0.0,0.6) (-0.0,0.6) (0.0,0.6) ...
- `vein`: 55 faces, e.g. (0.1,0.8) (0.1,0.8) (0.1,0.8) (-0.3,0.7) (-0.3,0.7) (0.0,0.7) (0.1,0.7) (0.1,0.7) (0.1,0.7) (0.5,0.6) ...
<!-- measured:end -->
