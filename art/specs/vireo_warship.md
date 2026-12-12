---
id: vireo_warship
name: Vireo Warship
family: races
code: art/race_vireo.py
---
## Job
The war frond: a huge pinnate leaf with thorn guns and a flower bud at its tip.

## Look in one line
A long central stem with seven pairs of leaves shrinking toward the front, thorn cannons at the leaf bases and a pink bud on top.

## Size
About 12 cells long, 8 wide, 1.0 high. About 1,300 triangles.

## Layout
1. **Stem:** y -5.5 to 5.5, radius 0.3 to 0.12.
2. **Leaves:** seven pairs from y -4 to 4, lengths 4.0 down to 1.6, width 1.3 down to 0.6, angled 50 degrees out and forward.
3. **Thorns:** a cone gun (radius 0.2, 1.1 long) at the base of each of the front four leaves, pink tipped.
4. **Bud:** an ovoid bud of radius 0.7 at the front tip with a pink glow.

## Colour and light
Leaves `vireo_2`/`vireo_3`, stem `vireo_1`; `vireo_glow` on the bud and thorn tips.

## Anchors
`laser` x4 at the thorn tips; `engine` at the stem end (0, -5.5, 0).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.37 x 11.91 x 1.15 cells (across x along x height); lowest z -0.32, highest z 0.82.
- Triangles: 2316.
- Materials by surface area: `vireo_2` 49%, `vireo_3` 26%, `vireo_1` 24%, `vireo_glow` 2%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.06 x 0.99 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.32 up in steps of 0.13.
```
..98..
.4664.
.4554.
.4554.
445544
444444
445544
444444
444444
444444
.4444.
..55..
```
Paint map of what is seen from above:
```
..bb..
.caac.
.cbbc.
.caac.
.caac.
.abba.
.abba.
cccccc
caccac
.acca.
..cc..
......
```
Key: `a` = `vireo_3`, `b` = `vireo_1`, `c` = `vireo_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.50, 0.10)
- `laser_0` at (-0.90, 5.30, 0.25)
- `laser_1` at (0.90, 5.30, 0.25)
- `laser_2` at (-0.90, 3.97, 0.25)
- `laser_3` at (0.90, 3.97, 0.25)

### Lit faces (the only glow)
- `vireo_glow`: 16 faces, e.g. (0.0,5.8) (-0.5,5.7) (-0.4,5.7) (-0.1,5.7) (0.0,5.7) (0.1,5.7) (0.4,5.7) (0.5,5.7) (-0.9,5.3) (0.9,5.3) ...
<!-- measured:end -->
