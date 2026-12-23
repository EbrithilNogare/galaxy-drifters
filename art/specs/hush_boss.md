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

- Size: 23.21 x 21.05 x 8.14 cells (across x along x height); lowest z -4.88, highest z 3.25.
- Triangles: 3585.
- Materials by surface area: `hush_body` 35%, `hush_dark` 13%, `hush_light` 11%, `metal_dark` 11%, `paint_base_dark` 10%, `paint_base` 5%, `paint_1_dark` 5%, `paint_1` 3%.
- Anchors:  x1, laser_0_hush_boss_growth x1.
### Top view (front = top row, one character = 1.93 x 1.91 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.88 up in steps of 0.90.
```
...6.5.5....
..56765655..
...6676666..
.5.666666645
55667886774.
56676887665.
66566677665.
.56667776676
..7766676566
..77666555..
....6555....
```
Paint map of what is seen from above:
```
............
...clf.d....
...c.ccccf..
..jhabcahgb.
e.bfdaaaabb.
edebaaaaagb.
.bbaaaaacbb.
.ehdabaaecb.
..dcbfabgdc.
..cgchc.fh..
....ch.f....
```
Key: `a` = `hush_light`, `b` = `hush_body`, `c` = `paint_base`, `d` = `paint_1`, `e` = `paint_1_dark`, `f` = `metal_dark`, `g` = `paint_base_dark`, `h` = `metal_mid`, `j` = `hush_dark`, `l` = `metal_black`.

### Anchors (x, y, z in cells)
- `` at (0.00, 0.00, 0.00)
- `laser_0_hush_boss_growth` at (0.00, 11.10, 0.30)

### Lit faces (the only glow)
- `hush_glow`: 88 faces, e.g. (-0.3,4.1) (-0.7,3.9) (0.1,3.9) (-0.3,3.6) (-0.3,3.6) (0.0,3.6) (1.9,3.6) (-0.7,3.4) (0.1,3.4) (1.5,3.3) ...
<!-- measured:end -->
