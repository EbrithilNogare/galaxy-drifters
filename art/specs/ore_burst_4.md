---
id: ore_burst_4
name: Held Together by Light 4
family: ores
code: art/ores.py
---
## Job
Nexium (tier 5): a rock that should have flown apart long ago.

## Look
A ball of green light (`ore_core`) and round it the shells of a broken stone (`basalt`), evenly spread, none touching, their inner faces lit (`vein`); the light shows through every gap. The rich size: most of everything.

## Never
Shells that touch, a core seen whole, shells below that nobody sees.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.73 x 2.65 cells (across x along x height); lowest z -0.93, highest z 1.72.
- Triangles: 380.
- Materials by surface area: `basalt` 42%, `ore_core` 40%, `vein` 18%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.34 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.93 up in steps of 0.29.
```
....454.....
..676667455.
.577.688764.
346780787653
54788.888334
55289.887775
677.7..78576
.687.078866.
..7736787535
.4645667354.
..336565.4..
```
Paint map of what is seen from above:
```
.....aa.....
...a.aa..a..
.aaaa.aa.aa.
.a..bbbb..aa
.aababbab..a
aaaabbaaaa.a
a..b.bbbb.a.
..aabb.a..a.
..a...baaca.
..aa.aa..a..
...a.aa.....
```
Key: `a` = `basalt`, `b` = `ore_core`, `c` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.72)

### Lit faces (the only glow)
- `ore_core`: 80 faces, e.g. (-0.3,1.1) (-0.3,1.1) (0.0,1.0) (0.0,1.0) (0.4,1.0) (0.4,1.0) (-0.6,0.8) (-0.6,0.8) (-0.0,0.8) (0.1,0.8) ...
- `vein`: 75 faces, e.g. (-0.3,1.5) (-0.2,1.5) (-0.2,1.5) (0.0,1.5) (0.0,1.5) (-0.7,1.2) (0.4,1.2) (-0.9,1.1) (0.1,1.1) (0.9,1.1) ...
<!-- measured:end -->
