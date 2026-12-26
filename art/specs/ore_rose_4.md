---
id: ore_rose_4
name: Quartz Rose 4
family: ores
code: art/ores.py
---
## Job
Rose Quartz (tier 2): the name taken at its word: a desert rose of pink crystal, nothing else in the game is a flower.

## Look
Curved broad leaves (`ore_quartz`) in rings, the outer ones lying open, the inner ones closed round a small bright heart (`vein_hot`), some rims lit (`vein`). A richer one has more rings and leaves. The biggest size.

## Never
Thin pointed leaves (a lotus), a stone under it, leaves all alike.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.89 x 1.77 cells (across x along x height); lowest z -0.51, highest z 1.26.
- Triangles: 768.
- Materials by surface area: `ore_quartz` 97%, `vein` 2%, `vein_hot` 1%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.51 up in steps of 0.20.
```
...7776566..
..6.7677746.
.788.7746.5.
75888899575.
785788877577
684887888476
586887888877
675888887575
5784888857..
6.86554.6.6.
..587777.57.
....666676..
```
Paint map of what is seen from above:
```
....c...a...
......aa..a.
..aca.aa.a..
c.a.aaaca...
.aaaaaaaa.ab
.c.aaaaaaa..
..aaaaaaaaab
ba.aaaaaa.c.
..a.aaaaa...
.ba.aa.a.a..
....a.aa.c..
............
```
Key: `a` = `ore_quartz`, `b` = `vein`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.26)

### Lit faces (the only glow)
- `ore_quartz`: 344 faces, e.g. (0.9,1.8) (0.9,1.8) (-0.1,1.7) (-0.1,1.7) (-0.6,1.6) (-0.6,1.6) (0.2,1.5) (0.2,1.5) (0.6,1.5) (0.6,1.5) ...
- `vein_hot`: 48 faces, e.g. (1.2,1.8) (-0.4,1.7) (0.4,1.5) (-1.0,1.1) (-1.8,0.9) (-0.5,0.9) (0.4,0.8) (-0.2,0.5) (1.4,0.5) (0.3,0.3) ...
- `vein`: 12 faces, e.g. (-0.3,0.9) (-0.6,0.8) (-0.0,0.6) (-0.3,0.5) (-1.5,0.4) (1.8,0.4) (0.2,0.1) (-1.5,-0.1) (1.9,-0.1) (0.2,-0.2) ...
<!-- measured:end -->
