---
id: ore_star_3
name: Rutile Star 3
family: ores
code: art/ores.py
---
## Job
Titanium (tier 2): the clearest outline of all ores: a six-rayed star of bright metal, as rutile really grows.

## Look
Six bundles of four-sided metal blades (`ore_rutile`, some `vein`, tips `vein_hot`) grown out of one small heart, a few needles standing up. The bigger ones have a second star turned between the first. The middle size.

## Never
A stone under it (user, 2026-12-23), a flat snowflake, blades all of one length.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.59 x 0.97 cells (across x along x height); lowest z -0.2, highest z 0.77.
- Triangles: 512.
- Materials by surface area: `ore_rutile` 57%, `vein` 30%, `vein_hot` 13%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.26 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.20 up in steps of 0.11.
```
..132..343..
..1231333...
..12.54.3...
..25.1.551..
333.8897.232
343.287..232
.225.9..51..
...2.5423...
..1231344...
..131..333..
```
Paint map of what is seen from above:
```
...cc...c...
...cc.ccc...
...caabac...
...cbaabc...
.c.aacaabcc.
cccaaaaabccc
..ccaabbcc..
...caabac...
..ccc.ccc...
...c....c...
```
Key: `a` = `ore_rutile`, `b` = `vein`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 0.77)

### Lit faces (the only glow)
- `vein_hot`: 157 faces, e.g. (0.6,1.2) (0.6,1.2) (-0.7,1.1) (-0.7,1.1) (-0.6,1.1) (-0.6,1.1) (-0.5,1.1) (-0.5,1.1) (0.7,1.1) (0.7,1.1) ...
- `ore_rutile`: 127 faces, e.g. (-0.4,0.6) (-0.4,0.6) (-0.3,0.6) (-0.3,0.6) (-0.1,0.6) (-0.1,0.6) (0.0,0.6) (0.0,0.6) (0.3,0.6) (0.3,0.6) ...
- `vein`: 48 faces, e.g. (-0.3,0.6) (-0.3,0.6) (-0.2,0.6) (-0.2,0.6) (0.1,0.6) (0.2,0.6) (-0.5,0.5) (-0.5,0.5) (-0.4,0.5) (-0.4,0.5) ...
<!-- measured:end -->
