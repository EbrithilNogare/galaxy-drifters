---
id: gun_shard
name: Shard Laser
family: gear
code: art/gear.py
---
## Job
A Krett gun on a ship's laser slot: its beam splits on what it hits and jumps on to the next enemy. Seen all the time from above, small.

## Look
The same six-sided human mount as every gun, dark, so it belongs to the ship. On it two pale crystal blades grow forward side by side and part at the tip like a snake's tongue: the fork tells what it does. A thin mint seam burns between them from the root to the fork, and two short splinters sweep back from the root.

## Never
Reaching further than 1.2 cells from its origin (the ship swing check). A round barrel. More than 300 triangles.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 0.94 x 1.57 x 0.37 cells (across x along x height); lowest z 0, highest z 0.37.
- Triangles: 148.
- Materials by surface area: `krett_1` 43%, `metal_dark` 19%, `krett_2` 15%, `krett_3` 10%, `metal_mid` 10%, `krett_glow` 1%, `metal_light` 1%.
- Anchors: none.
### Top view (front = top row, one character = 0.13 x 0.13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.04.
```
.4...4.
.......
.......
3.....3
...5...
.3...3.
358.853
..3.3..
3339333
.63936.
..6.6..
3.2.2.3
```
Paint map of what is seen from above:
```
.......
.......
.......
..b.b..
.a...a.
a.....a
.b...b.
..aea..
.d.c.d.
d..e..d
.a.f.a.
.......
```
Key: `a` = `krett_2`, `b` = `krett_3`, `c` = `metal_mid`, `d` = `krett_1`, `e` = `krett_glow`, `f` = `metal_light`.

### Lit faces (the only glow)
- `krett_glow`: 2 faces, e.g. (0.0,0.2) (-0.0,-0.0)
<!-- measured:end -->
