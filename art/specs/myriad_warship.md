---
id: myriad_warship
name: Myriad Warship
family: races
code: art/race_myriad.py
---
## Job
The war flock: a hundred shards flying as one arrowhead, the front ones larger and lit.

## Look in one line
A hundred and ten shards in a chevron (a V that sweeps back) with a thick spine, eight large lit shards at the front as guns.

## Size
About 12 cells long, 8 wide, 1.4 high. About 560 triangles.

## Layout
1. **Chevron:** two arms from the tip (0, 6) sweeping back to (+-4, -5), each 2 thick, plus a spine band 1.2 wide along y 5 to -5; shards 0.8 long, 0.24 radius, at least 0.62 apart, heights -0.5 to 0.7.
2. **Guns:** eight shards 1.5 long, 0.3 radius, `myriad_3`, glowing tips, on the front two thirds of the arms and the spine.

## Colour and light
Shards `myriad_1` to `myriad_3` by position; `myriad_glow` on the gun tips.

## Anchors
`laser` x8 at the gun shards; `engine` at the rear of the spine (0, -5.0, 0).

## Never
Plates, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 8.6 x 12.54 x 1.65 cells (across x along x height); lowest z -0.74, highest z 0.91.
- Triangles: 452.
- Materials by surface area: `myriad_3` 44%, `myriad_2` 30%, `myriad_1` 24%, `myriad_glow` 2%.
- Anchors: engine x1, laser x8.
### Top view (front = top row, one character = 1.08 x 1.05 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.74 up in steps of 0.18.
```
..555...
..5657..
..6678..
.67787..
..78746.
.487767.
.788847.
76777577
55679646
56684666
76.55.66
88.77.68
```
Paint map of what is seen from above:
```
...a....
..aaaa..
..bbaa..
..bbba..
..cbbb..
.aacbbb.
.aaccbb.
baaacbbb
bb.aaccb
bb.aaacb
ac.bb.aa
aa.b..aa
```
Key: `a` = `myriad_3`, `b` = `myriad_2`, `c` = `myriad_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.00, 0.00)
- `laser_0` at (-0.10, 6.74, 0.20)
- `laser_1` at (-0.86, 6.72, 0.20)
- `laser_2` at (0.74, 6.67, 0.20)
- `laser_3` at (-1.17, 5.98, 0.20)
- `laser_4` at (-0.41, 5.92, 0.20)
- `laser_5` at (0.55, 5.86, 0.20)
- `laser_6` at (1.20, 5.81, 0.20)
- `laser_7` at (0.13, 5.29, 0.20)

### Lit faces (the only glow)
- `myriad_glow`: 40 faces, e.g. (-0.1,5.5) (-0.8,5.4) (-0.7,5.4) (-0.7,5.4) (-0.7,5.4) (-0.6,5.4) (-0.2,5.4) (-0.1,5.4) (-0.1,5.4) (0.0,5.4) ...
<!-- measured:end -->
