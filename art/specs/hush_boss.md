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

- Size: 23.19 x 21.98 x 8.1 cells (across x along x height); lowest z -4.87, highest z 3.24.
- Triangles: 3625.
- Materials by surface area: `metal_dark` 29%, `hush_body` 18%, `hush_dark` 12%, `hush_light` 11%, `paint_base_dark` 10%, `paint_1_dark` 5%, `paint_base` 5%, `metal_mid` 3%.
- Anchors:  x1, laser_0_hush_boss_growth x1.
### Top view (front = top row, one character = 1.93 x 2 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.87 up in steps of 0.90.
```
....55.5....
..56765635..
...6666677..
.5.666666745
5.667886774.
46666887665.
66566667662.
.46667776666
..77666665..
..66666544..
......154...
```
Paint map of what is seen from above:
```
............
...ebkhd....
...fbddddb..
..k.acdahfb.
gbbbaaaaabb.
gebbaaaaafb.
.bbaaaaadbb.
..heacaa.db.
..dbfhacfe..
..ffehdb.b..
.......b....
```
Key: `a` = `hush_light`, `b` = `metal_dark`, `c` = `hush_body`, `d` = `paint_base`, `e` = `paint_1`, `f` = `paint_base_dark`, `g` = `paint_1_dark`, `h` = `metal_mid`, `k` = `hush_dark`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_boss_growth` at (0.00, 11.10, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 88 faces, e.g. (-0.3,4.1) (-0.7,3.9) (0.1,3.9) (-0.3,3.6) (-0.3,3.6) (0.0,3.6) (1.9,3.6) (-0.7,3.4) (0.1,3.4) (1.5,3.3) ...
<!-- measured:end -->
