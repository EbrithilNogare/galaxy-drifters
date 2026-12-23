---
id: module_part
name: Module part
family: loot
code: art/loot.py
---
## Job
A part the lab's crafter prints; M3 and M4 modules are built with 2 and 5 of them. It lies on a pedestal of the Trade hall, one model for each part owned, up to ten.

## Look
A machined hexagon, 0.4 cell, so ten of them pack like a honeycomb: a dark foot, a violet body that narrows upward, three steel clamps round a lilac glowing core. Violet and lilac as the piece in the crafter's chamber.

## Never
Round shapes, a glow anywhere but in the core.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.4 x 0.35 x 0.2 cells (across x along x height); lowest z 0, highest z 0.2.
- Triangles: 96.
- Materials by surface area: `metal_dark` 40%, `mod_boost` 37%, `metal_light` 14%, `mod_boost_glow` 9%.
- Anchors: none.
### Top view (front = top row, one character = 0.05 x 0.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.02.
```
..6..62.
.8....8.
8..99..8
6.9..9.6
...99...
........
..68862.
```
Paint map of what is seen from above:
```
........
........
.c....c.
...ba...
........
....c...
........
```
Key: `a` = `metal_dark`, `b` = `mod_boost`, `c` = `metal_light`.

### Lit faces (the only glow)
- `mod_boost_glow`: 8 faces, e.g. (0.0,0.1) (-0.1,0.0) (-0.1,-0.0) (-0.0,0.0) (0.0,0.0) (0.1,0.0) (0.1,-0.0) (0.0,-0.1)
<!-- measured:end -->
