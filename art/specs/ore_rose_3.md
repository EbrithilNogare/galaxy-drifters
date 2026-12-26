---
id: ore_rose_3
name: Quartz Rose 3
family: ores
code: art/ores.py
---
## Job
Rose Quartz (tier 2): the name taken at its word: a desert rose of pink crystal, nothing else in the game is a flower.

## Look
Curved broad leaves (`ore_quartz`) in rings, the outer ones lying open, the inner ones closed round a small bright heart (`vein_hot`), some rims lit (`vein`). A richer one has more rings and leaves. The middle size.

## Never
Thin pointed leaves (a lotus), a stone under it, leaves all alike.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.95 x 1.32 cells (across x along x height); lowest z -0.41, highest z 0.91.
- Triangles: 560.
- Materials by surface area: `ore_quartz` 96%, `vein` 3%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.41 up in steps of 0.15.
```
..786.676...
.85..88..7..
.6.77.687.6.
6.48598584..
7.85885988.6
7.878888.8.8
..88477857.7
7.88876858.8
6.487885886.
.5.78687..7.
.6.4.8..68..
..66.5787...
```
Paint map of what is seen from above:
```
..c....a....
....a.a..a..
..a..a.aa...
...a.aaaa...
.acaaaaa.c..
..aaaaaaa.a.
..aaaaaaa..c
.acaaaaa.aa.
...a.aaa.c..
..a.a.a.a...
..b.aca.....
...b....c...
```
Key: `a` = `ore_quartz`, `b` = `vein`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.91)

### Lit faces (the only glow)
- `ore_quartz`: 250 faces, e.g. (0.4,1.4) (0.4,1.4) (-0.6,1.3) (-0.6,1.3) (0.2,1.2) (0.8,1.2) (0.8,1.2) (-1.0,1.1) (-1.0,1.1) (-0.4,1.1) ...
- `vein_hot`: 40 faces, e.g. (0.6,1.4) (-0.9,1.3) (0.0,1.0) (0.2,0.5) (-0.9,0.4) (0.8,0.4) (-0.4,0.3) (-0.1,0.1) (-0.1,0.1) (-0.0,0.1) ...
- `vein`: 10 faces, e.g. (-0.3,0.4) (-0.5,0.2) (-0.2,0.1) (1.4,0.1) (-0.2,-0.1) (-0.8,-0.2) (1.4,-0.3) (-0.7,-0.6) (-0.9,-1.2) (-0.6,-1.4) ...
<!-- measured:end -->
