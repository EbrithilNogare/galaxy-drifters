---
id: myriad_scout
name: Myriad Scout
family: races
code: art/race_myriad.py
---
## Job
The smallest Myriad ship: fourteen shards that agree to be a dart.

## Look in one line
Fourteen small pyramid shards flying close in the outline of a dart, a few of them lit green.

## Size
About 4 cells long, 1.8 wide, 0.6 high. About 60 triangles.

## Layout
1. **Shards:** fourteen three-sided pyramids, 0.7 long, 0.21 radius, all pointing forward, tilted a little at random (up to 12 degrees).
2. **Formation:** a narrow dart: one at the tip (0, 1.9), then rows of 2, 3, 3, 3 and 2 back to y -1.9, rows 0.75 apart, spread at most 0.9 either side, each shard shifted by up to 0.15 in every direction and 0.25 in height.
3. **Lit shards:** three of the shards carry the glow.

## Colour and light
Shards in `myriad_1`, `myriad_2` and `myriad_3` by position; the only light is `myriad_glow` on the three lit ones.

## Anchors
`laser` at the tip shard (0, 1.9, 0.1); `engine` at the rear row (0, -1.9, 0).

## Never
Joining parts: nothing touches, the shards only agree.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.07 x 4.55 x 0.67 cells (across x along x height); lowest z -0.32, highest z 0.35.
- Triangles: 80.
- Materials by surface area: `myriad_2` 42%, `myriad_3` 36%, `myriad_1` 18%, `myriad_glow` 4%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.41 x 0.38 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.32 up in steps of 0.07.
```
..3..
..42.
.5.6.
..4..
66655
.67..
6..56
7.87.
..4.7
9.56.
.54.7
77.74
```
Paint map of what is seen from above:
```
.....
..a..
.....
.b.a.
.....
b.c.a
.....
b.b.a
.....
a.b.a
.....
.a.b.
```
Key: `a` = `myriad_2`, `b` = `myriad_3`, `c` = `myriad_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.90, 0.00)
- `laser_0` at (0.00, 1.90, 0.10)

### Lit faces (the only glow)
- `myriad_glow`: 15 faces, e.g. (0.2,1.7) (0.1,1.6) (0.1,1.6) (0.2,1.6) (0.2,1.6) (-0.0,-0.6) (0.0,-0.6) (0.0,-0.6) (0.0,-0.6) (0.1,-0.6) ...
<!-- measured:end -->
