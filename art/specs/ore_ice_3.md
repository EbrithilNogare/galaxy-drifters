---
id: ore_ice_3
name: Blue Ice 3
family: ores
code: art/ores.py
---
## Job
Cryonite (tier 3): cold and clear, seen at once among grey stones.

## Look
A few big blocks of frosted ice (`ore_ice`, every facet its own depth) leaning on each other, a little ore light in the clefts under them (`vein`), small dark stones (`basalt`) frozen in at the edge. The middle size.

## Never
Thin spikes (that is Voidglass), white ice, stone on top.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.64 x 1.79 cells (across x along x height); lowest z -0.42, highest z 1.37.
- Triangles: 216.
- Materials by surface area: `ore_ice` 82%, `basalt` 14%, `vein` 4%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.42 up in steps of 0.20.
```
.....31.31..
...00054.03.
15.0.3003221
221.....1132
133.9...5321
321....30..0
.5......0...
30.30.0305.3
0.4033531.0.
3..011.333..
.003.2121...
```
Paint map of what is seen from above:
```
......a.a...
......a.a...
.......a..b.
.b..a.a..bb.
bba.........
......a.a...
....a.....a.
..a....a..a.
.a.a..bba...
..aa..bba...
......b.....
```
Key: `a` = `ore_ice`, `b` = `basalt`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.37)

### Lit faces (the only glow)
- `ore_ice`: 76 faces, e.g. (0.2,1.3) (0.1,1.2) (0.2,1.2) (0.5,1.2) (0.8,1.2) (-0.1,1.1) (0.6,1.1) (0.8,1.1) (-0.2,1.0) (0.0,1.0) ...
- `vein`: 8 faces, e.g. (0.5,1.3) (-1.0,0.6) (0.2,0.6) (0.4,-0.1) (-1.3,-0.5) (0.2,-0.5) (1.0,-0.8) (-0.6,-1.1)
<!-- measured:end -->
