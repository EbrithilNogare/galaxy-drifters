---
id: hush_warship
name: Hush Warship
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. four chunks, claws to the front. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.4 x 12.54 x 4.34 cells (across x along x height); lowest z -2.22, highest z 2.12.
- Triangles: 995.
- Materials by surface area: `hush_body` 21%, `metal_dark` 19%, `krett_1` 14%, `hush_dark` 12%, `hush_light` 11%, `paint_base_dark` 5%, `krett_2` 4%, `krett_3` 3%.
- Anchors:  x1, laser_0_hush_warship_growth x1.
### Top view (front = top row, one character = 1.04 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.22 up in steps of 0.48.
```
.5555.5.57.
..5655..567
..555..666.
.06555555..
046554653..
.665655443.
6665557....
5535567....
25..355....
....2554...
....2433...
....33.....
```
Paint map of what is seen from above:
```
...m.......
.l.fil.l...
..dicc..e..
..cac.cee..
..baaaab...
.baa..aa...
ggaaaac....
.b..cad....
gg....f....
.....ii....
.....jh....
....jj.....
```
Key: `a` = `hush_light`, `b` = `krett_2`, `c` = `hush_body`, `d` = `paint_base`, `e` = `krett_3`, `f` = `paint_1`, `g` = `krett_1`, `h` = `metal_mid`, `i` = `paint_1_dark`, `j` = `paint_2`, `l` = `hush_dark`, `m` = `metal_black`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_warship_growth` at (0.00, 6.00, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 32 faces, e.g. (-0.8,2.1) (-1.0,1.9) (-0.6,1.9) (-0.8,1.8) (-0.8,1.8) (-1.0,1.7) (-0.6,1.7) (-0.8,1.6) (1.8,1.0) (1.6,0.9) ...
<!-- measured:end -->
