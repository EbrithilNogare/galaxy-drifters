---
id: ore_ice_2
name: Blue Ice 2
family: ores
code: art/ores.py
---
## Job
Cryonite (tier 3): cold and clear, seen at once among grey stones.

## Look
A few big blocks of frosted ice (`ore_ice`, every facet its own depth) leaning on each other, a little ore light in the clefts under them (`vein`), small dark stones (`basalt`) frozen in at the edge. The poor size: fewest of everything.

## Never
Thin spikes (that is Voidglass), white ice, stone on top.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.49 x 1.19 cells (across x along x height); lowest z -0.28, highest z 0.91.
- Triangles: 152.
- Materials by surface area: `ore_ice` 83%, `basalt` 12%, `vein` 5%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.28 up in steps of 0.13.
```
...0..5.0...
251.........
133.....03..
321.9..35..0
............
35.30.0305.3
0.4033531.0.
...011.333..
3003.2121...
```
Paint map of what is seen from above:
```
............
.b..a.......
bb....a.....
.ba.....a...
....a.a...a.
..a....a..a.
.a.a..bba...
..aa..bba...
......b.....
```
Key: `a` = `ore_ice`, `b` = `basalt`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.91)

### Lit faces (the only glow)
- `ore_ice`: 57 faces, e.g. (-0.4,0.7) (0.0,0.7) (0.0,0.7) (-0.6,0.5) (-0.3,0.5) (0.3,0.5) (0.1,0.4) (0.7,0.3) (-0.8,0.2) (-0.6,0.2) ...
- `vein`: 6 faces, e.g. (-0.7,0.5) (0.2,0.1) (-0.8,-0.2) (0.1,-0.2) (0.7,-0.4) (-0.4,-0.6)
<!-- measured:end -->
