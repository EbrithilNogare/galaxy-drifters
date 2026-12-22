---
id: ore_burst_2
name: Held Together by Light 2
family: ores
code: art/ores.py
---
## Job
Nexium (tier 5): a rock that should have flown apart long ago.

## Look
A ball of green light (`ore_core`) and round it the shells of a broken stone (`basalt`), evenly spread, none touching, their inner faces lit (`vein`); the light shows through every gap. The poor size: fewest of everything.

## Never
Shells that touch, a core seen whole, shells below that nobody sees.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2 x 1.84 x 1.31 cells (across x along x height); lowest z -0.45, highest z 0.86.
- Triangles: 240.
- Materials by surface area: `basalt` 41%, `ore_core` 41%, `vein` 18%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.17 x 0.17 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.15.
```
..3435465...
.355.6775...
.27325738...
.688.09.6...
.5377..68734
.76808861653
46716.675856
.345.0577.34
5375.68.46..
..4.43657...
...2423.....
```
Paint map of what is seen from above:
```
...a.aaa....
.aa...aa....
......b.....
..a.bb.aa...
..ab.bbbba..
....b.b.a.a.
...b.b.b..a.
.aa.bbbba...
.......aa...
.....c.a....
....aaa.....
```
Key: `a` = `basalt`, `b` = `ore_core`, `c` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.86)

### Lit faces (the only glow)
- `ore_core`: 80 faces, e.g. (-0.2,0.6) (-0.2,0.6) (-0.0,0.6) (0.2,0.6) (-0.3,0.5) (-0.3,0.5) (-0.0,0.5) (0.0,0.5) (0.2,0.5) (0.3,0.5) ...
- `vein`: 40 faces, e.g. (-0.4,0.7) (-0.4,0.7) (0.0,0.7) (0.2,0.7) (0.3,0.7) (-0.5,0.6) (0.1,0.6) (0.2,0.6) (-0.6,0.5) (-0.5,0.5) ...
<!-- measured:end -->
