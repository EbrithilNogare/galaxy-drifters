---
id: ore_eye_2
name: The Held Eye 2
family: ores
code: art/ores.py
---
## Job
Voidglass (tier 4): somebody or something shaped it.

## Look
A smooth ball of black glass with a sky of its own (`ore_void`), held in a dark stone cup by four bent stone claws whose tips lean in over it; a ring of light where glass and stone meet (`vein`). The poor size: fewest of everything.

## Never
Facets on the ball, claws that cover its top, light on the stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.99 x 1.12 cells (across x along x height); lowest z -0.25, highest z 0.87.
- Triangles: 608.
- Materials by surface area: `basalt` 60%, `ore_void` 24%, `vein` 17%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.25 up in steps of 0.12.
```
...442......
..4.871.....
..1765532...
..358966434.
..4677776784
.2577888967.
4769788763.4
48767797612.
.423566613..
....32672...
.....784....
.....434....
```
Paint map of what is seen from above:
```
...a........
....aa.a....
...aa.ab....
...acacab...
..aacaccaaa.
..aaabacca..
.aacccacca..
.aaacacca...
...abaaab...
....aaaaa...
......a.....
............
```
Key: `a` = `basalt`, `b` = `vein`, `c` = `ore_void`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.87)

### Lit faces (the only glow)
- `ore_void`: 320 faces, e.g. (-0.3,0.5) (-0.3,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.2,0.5) (-0.1,0.5) (-0.1,0.5) (-0.1,0.5) ...
- `vein`: 30 faces, e.g. (-0.2,0.6) (-0.2,0.6) (0.0,0.6) (0.0,0.6) (0.3,0.5) (0.3,0.5) (-0.4,0.4) (-0.4,0.4) (0.5,0.3) (0.5,0.3) ...
<!-- measured:end -->
