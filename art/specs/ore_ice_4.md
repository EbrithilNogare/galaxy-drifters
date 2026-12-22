---
id: ore_ice_4
name: Blue Ice 4
family: ores
code: art/ores.py
---
## Job
Cryonite (tier 3): cold and clear, seen at once among grey stones.

## Look
A few big blocks of frosted ice (`ore_ice`, every facet its own depth) leaning on each other, a little ore light in the clefts under them (`vein`), small dark stones (`basalt`) frozen in at the edge. The rich size: most of everything.

## Never
Thin spikes (that is Voidglass), white ice, stone on top.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.85 x 2.16 cells (across x along x height); lowest z -0.5, highest z 1.66.
- Triangles: 308.
- Materials by surface area: `ore_ice` 81%, `basalt` 14%, `vein` 5%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.24.
```
.030.3.131..
3...0054.03.
05530.303221
3221.....232
.333.9..5.20
.12....3....
..53...005.3
.3...0513.0.
.0.403133321
.30.3.311132
..0..1042231
......3131..
```
Paint map of what is seen from above:
```
.......a....
.aa...a.a...
.aa....a..bb
.ab.a..a.bbb
.bba........
.......a.aa.
....a...a...
..a.a....aa.
..a.a.bbab..
...a...aabb.
......a.abb.
.......a....
```
Key: `a` = `ore_ice`, `b` = `basalt`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.66)

### Lit faces (the only glow)
- `ore_ice`: 112 faces, e.g. (-1.5,1.8) (-1.2,1.8) (0.4,1.8) (0.3,1.7) (0.5,1.7) (0.8,1.7) (1.1,1.7) (-1.8,1.6) (-0.9,1.6) (0.0,1.6) ...
- `vein`: 12 faces, e.g. (0.8,1.8) (0.5,1.0) (-1.0,0.9) (-1.2,0.8) (-1.5,0.7) (0.6,0.2) (0.4,-0.3) (-1.4,-0.4) (1.4,-0.8) (0.8,-0.9) ...
<!-- measured:end -->
