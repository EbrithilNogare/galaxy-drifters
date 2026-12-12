---
id: torin_warship
name: Torin Warship
family: races
code: art/race_torin.py
---
## Job
The war gyro: three hoops of growing size on one spine, coils along the spine.

## Look in one line
Three concentric hoops tilted against each other on a long spine, six small coil rings along the spine, a glowing core.

## Size
About 12 cells long and wide, 4 high. About 2,300 triangles.

## Layout
1. **Hoops:** radius 3.0, 4.5 and 5.9, tube 0.22, tilted 0, 28 and -28 degrees about the long axis.
2. **Spine:** a rod y -6 to 6, radius 0.2, with six small coil rings (radius 0.7, tube 0.12) at y 5, 3.2, 1.4, -1.4, -3.2, -5.
3. **Core:** a faceted sphere of radius 1.0 in the middle with a glowing band.

## Colour and light
Hoops `torin_2`, spine `torin_1`, coils `torin_3`; `torin_glow` for the core, the coil gaps and the front tip.

## Anchors
`laser` x2 at the front coils; `engine` at the rear (0, -6.0, 0.2).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.81 x 12.7 x 5.97 cells (across x along x height); lowest z -0.99, highest z 4.99.
- Triangles: 2508.
- Materials by surface area: `torin_2` 73%, `torin_3` 15%, `torin_glow` 8%, `torin_1` 4%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.08 x 1.06 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.99 up in steps of 0.66.
```
...6553...
..735552..
.72355661.
8144554771
8244554470
914.56.470
914.56.470
8244554470
8144554771
.72355661.
..735552..
...6553...
```
Paint map of what is seen from above:
```
..aabaa...
.aa.aa.aa.
.aaabbaaa.
aaaaaaaaa.
aaa.bb.aaa
aaaccacaaa
aaa.cc.aaa
aaa.bb.aaa
aaaaaaaaa.
.aaabbaaa.
.aa.ab.aa.
..aabaa...
```
Key: `a` = `torin_2`, `b` = `torin_3`, `c` = `torin_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -6.00, 2.00)
- `laser_0` at (-0.70, 5.00, 2.00)
- `laser_1` at (0.70, 5.00, 2.00)

### Lit faces (the only glow)
- `torin_glow`: 60 faces, e.g. (-0.0,6.3) (-0.0,5.1) (-0.4,5.0) (-0.3,5.0) (-0.1,5.0) (0.1,5.0) (0.3,5.0) (0.4,5.0) (0.0,4.9) (-0.0,3.3) ...
<!-- measured:end -->
