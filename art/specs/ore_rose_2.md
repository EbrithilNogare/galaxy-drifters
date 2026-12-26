---
id: ore_rose_2
name: Quartz Rose 2
family: ores
code: art/ores.py
---
## Job
Rose Quartz (tier 2): the name taken at its word: a desert rose of pink crystal, nothing else in the game is a flower.

## Look
Curved broad leaves (`ore_quartz`) in rings, the outer ones lying open, the inner ones closed round a small bright heart (`vein_hot`), some rims lit (`vein`). A richer one has more rings and leaves. The smallest size.

## Never
Thin pointed leaves (a lotus), a stone under it, leaves all alike.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.97 x 2 x 0.99 cells (across x along x height); lowest z -0.31, highest z 0.68.
- Triangles: 378.
- Materials by surface area: `ore_quartz` 95%, `vein` 3%, `vein_hot` 2%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.16 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.31 up in steps of 0.11.
```
...76.777...
..8.88.7.6..
.8.88437.46.
8.7754..88..
7..8477758.7
.58876775776
7..8777795.7
8.47.64784..
55..8889.4.6
7..5..73....
.87..4....6.
.....67577..
```
Paint map of what is seen from above:
```
.......b....
.....a..a...
.b.ab.a.....
....aaaaab..
.a.aaa.aa.a.
...baaabaa.b
...aaaaaa.a.
.a..a.aab...
.....baa....
b.a.....a...
......a.....
............
```
Key: `a` = `ore_quartz`, `b` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.68)

### Lit faces (the only glow)
- `ore_quartz`: 168 faces, e.g. (0.1,1.0) (0.1,1.0) (0.4,0.9) (0.4,0.9) (-0.0,0.8) (-0.0,0.8) (-0.7,0.7) (-0.7,0.7) (-0.5,0.7) (-0.5,0.7) ...
- `vein_hot`: 33 faces, e.g. (0.2,1.0) (-0.8,0.6) (-0.2,0.6) (0.5,0.4) (-0.1,0.2) (-0.1,0.1) (-0.0,0.1) (-0.0,0.1) (-0.0,0.1) (0.0,0.1) ...
- `vein`: 8 faces, e.g. (0.9,0.3) (-0.2,-0.1) (0.9,-0.1) (0.0,-0.2) (-0.2,-0.4) (0.0,-0.4) (0.5,-0.8) (0.2,-0.9)
<!-- measured:end -->
