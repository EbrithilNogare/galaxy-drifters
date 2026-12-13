---
id: hush_boss
name: Hush Boss
family: hush
code: art/hush.py
---
## Job
The Hush: other ships stuck together.

## Look
Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. the Hive: a ball of a dozen chunks round a growth core with a glowing mouth. No engines, no windows of its own.

## Never
Straight lines of its own, lit windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 22.71 x 22.02 x 8.1 cells (across x along x height); lowest z -4.91, highest z 3.2.
- Triangles: 3592.
- Materials by surface area: `metal_dark` 28%, `hush_body` 19%, `hush_dark` 12%, `hush_light` 11%, `paint_base_dark` 10%, `paint_1_dark` 5%, `paint_base` 5%, `paint_1` 3%.
- Anchors:  x1, laser_0_hush_boss_growth x1.
### Top view (front = top row, one character = 1.89 x 1.83 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.91 up in steps of 0.90.
```
...4.55.....
..56764635..
...6665677..
5..6666677.5
55667886774.
6.677887664.
56466677655.
66666667666.
..7667776676
..77666665..
..666665.4..
......15....
```
Paint map of what is seen from above:
```
............
...bdlld....
..ldjbgbdg..
...gebfebi..
dl.eaaaadcc.
fdfaaaaaac..
jcccaaaaafc.
bbddaaaabcc.
..gfaeaaf.b.
..bbegdccd..
..d.bgb..c..
.......d....
```
Key: `a` = `hush_light`, `b` = `paint_base`, `c` = `metal_dark`, `d` = `paint_1`, `e` = `hush_body`, `f` = `paint_1_dark`, `g` = `metal_mid`, `i` = `paint_base_dark`, `j` = `metal_black`, `l` = `hush_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_boss_growth` at (0.00, 11.10, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 88 faces, e.g. (-0.3,4.1) (-0.7,3.9) (0.1,3.9) (-0.3,3.6) (-0.3,3.6) (0.0,3.6) (1.9,3.6) (-0.7,3.4) (0.1,3.4) (1.5,3.3) ...
<!-- measured:end -->
