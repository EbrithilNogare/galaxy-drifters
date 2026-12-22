---
id: ore_knives_2
name: Black Glass Knives 2
family: ores
code: art/ores.py
---
## Job
Voidglass (tier 4): dangerous to touch.

## Look
Long blades of black glass with stars in it (`ore_void`) standing out of a small dark stone in every direction, every other one steeper, some faces and every point glowing (`vein`), a hot heart where they meet (`vein_hot`). The poor size: fewest of everything.

## Never
Blades of one length and angle, blunt ends, a stone that hides the heart.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.96 x 2 x 0.76 cells (across x along x height); lowest z -0.13, highest z 0.63.
- Triangles: 272.
- Materials by surface area: `ore_void` 44%, `basalt` 42%, `vein_hot` 12%, `vein` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.13 up in steps of 0.08.
```
.......88...
...66...8...
..66474.1...
..0.5.677...
.1753333516.
.8.364435066
88736946.36.
.876335375..
..55.3670...
...1457088..
.66....8.8..
.666........
```
Paint map of what is seen from above:
```
........d...
...a...d....
....a...a...
..bb.aab....
..b.a..a.a.a
aa.a.ccab..a
dd.ab.caba..
..ba.b.a.b..
..bbbaabd...
..a....ad...
...a....a...
..a.........
```
Key: `a` = `ore_void`, `b` = `basalt`, `c` = `vein_hot`, `d` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.63)

### Lit faces (the only glow)
- `ore_void`: 66 faces, e.g. (0.4,0.9) (0.4,0.9) (0.4,0.9) (-0.4,0.8) (-0.4,0.8) (-0.4,0.7) (-0.4,0.7) (0.2,0.7) (-0.2,0.6) (-0.2,0.6) ...
- `vein_hot`: 16 faces, e.g. (-0.1,0.3) (0.1,0.3) (-0.1,0.2) (0.2,0.2) (-0.3,0.1) (0.1,0.1) (-0.3,-0.0) (-0.2,-0.0) (-0.0,-0.0) (0.3,-0.0) ...
- `vein`: 12 faces, e.g. (0.4,1.0) (0.4,0.9) (-0.4,0.8) (0.2,0.7) (1.0,0.1) (-1.0,-0.0) (-0.9,-0.1) (-0.7,-0.1) (0.4,-0.4) (0.5,-0.7) ...
<!-- measured:end -->
