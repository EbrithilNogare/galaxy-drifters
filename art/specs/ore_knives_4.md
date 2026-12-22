---
id: ore_knives_4
name: Black Glass Knives 4
family: ores
code: art/ores.py
---
## Job
Voidglass (tier 4): dangerous to touch.

## Look
Long blades of black glass with stars in it (`ore_void`) standing out of a small dark stone in every direction, every other one steeper, some faces and every point glowing (`vein`), a hot heart where they meet (`vein_hot`). The rich size: most of everything.

## Never
Blades of one length and angle, blunt ends, a stone that hides the heart.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.74 x 4 x 1.41 cells (across x along x height); lowest z -0.24, highest z 1.17.
- Triangles: 402.
- Materials by surface area: `ore_void` 53%, `basalt` 35%, `vein_hot` 10%, `vein` 3%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.34 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.24 up in steps of 0.16.
```
.6...8.66..
..6688.6688
..6.7777.8.
8857.3657..
8.7.6443766
.6734946566
66566443516
.677337746.
..81757.866
.8.80..8...
....66..8..
....6......
```
Paint map of what is seen from above:
```
....da.aa..
..a....a..d
..abdb.ad.a
a.abaaab.a.
.dba.ccabaa
..bab..a.aa
aaaa.baaba.
..bbaaa.a.a
..ab.b.b...
..a.aa.ad..
...........
....a......
```
Key: `a` = `ore_void`, `b` = `basalt`, `c` = `vein_hot`, `d` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.17)

### Lit faces (the only glow)
- `ore_void`: 122 faces, e.g. (0.8,1.8) (0.8,1.8) (0.9,1.8) (0.9,1.8) (-0.2,1.7) (-0.1,1.7) (-0.1,1.7) (-1.2,1.6) (-1.2,1.6) (-1.1,1.6) ...
- `vein`: 21 faces, e.g. (1.0,2.0) (-0.1,1.9) (-1.3,1.8) (-0.2,1.7) (1.8,1.5) (1.5,1.4) (-0.2,1.3) (1.0,1.1) (-1.9,0.9) (-1.7,0.8) ...
- `vein_hot`: 16 faces, e.g. (0.2,0.7) (-0.1,0.6) (-0.1,0.5) (0.5,0.5) (-0.4,0.4) (0.3,0.3) (-0.5,0.1) (-0.3,0.1) (0.0,0.1) (0.6,0.1) ...
<!-- measured:end -->
