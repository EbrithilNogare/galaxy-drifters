---
id: ore_star_4
name: Rutile Star 4
family: ores
code: art/ores.py
---
## Job
Titanium (tier 2): the clearest outline of all ores: a six-rayed star of bright metal, as rutile really grows.

## Look
Six bundles of four-sided metal blades (`ore_rutile`, some `vein`, tips `vein_hot`) grown out of one small heart, a few needles standing up. The bigger ones have a second star turned between the first. The biggest size.

## Never
A stone under it (user, 2026-12-23), a flat snowflake, blades all of one length.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 3.67 x 1.41 cells (across x along x height); lowest z -0.27, highest z 1.14.
- Triangles: 668.
- Materials by surface area: `ore_rutile` 54%, `vein` 33%, `vein_hot` 13%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.27 up in steps of 0.16.
```
...32....3..
...3252342..
...2154332..
..55444445..
.334788.521.
332374893122
.255.79.5522
..55344455..
..1215523...
..12215342..
...1....33..
```
Paint map of what is seen from above:
```
...c........
...ccc.cc...
...cacc.c...
..ccbbabcc..
.ccaaaaacc..
cc.aacaaa.cc
.ccbaacaacc.
..ccbaabcc..
...c.ccac...
..ccc.ccc...
...c....c...
```
Key: `a` = `ore_rutile`, `b` = `vein`, `c` = `vein_hot`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.14)

### Lit faces (the only glow)
- `vein_hot`: 209 faces, e.g. (-0.9,1.6) (-0.9,1.6) (-0.8,1.6) (-0.8,1.6) (0.9,1.5) (0.9,1.5) (1.0,1.5) (-0.5,1.4) (-0.5,1.4) (1.0,1.4) ...
- `ore_rutile`: 155 faces, e.g. (-0.4,0.9) (-0.4,0.9) (-0.5,0.8) (-0.5,0.8) (0.1,0.8) (0.4,0.8) (0.4,0.8) (-0.2,0.7) (-0.2,0.7) (-0.1,0.7) ...
- `vein`: 72 faces, e.g. (-0.2,0.8) (-0.2,0.8) (0.3,0.8) (-0.5,0.7) (-0.5,0.7) (-0.3,0.7) (-0.3,0.7) (-0.1,0.7) (0.0,0.7) (0.2,0.7) ...
<!-- measured:end -->
