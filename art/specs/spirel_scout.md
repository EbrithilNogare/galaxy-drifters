---
id: spirel_scout
name: Spirel Scout
family: races
code: art/race_spirel.py
---
## Job
The smallest Spirel ship: a young shell with seven chambers and one open mouth.

## Look in one line
A small coiled shell (a nautilus in plan) of seven chambers growing outward, its glowing mouth facing forward.

## Size
About 4 cells across, 0.9 high. About 600 triangles.

## Layout
1. **Chambers:** seven rounded cells on a logarithmic spiral, each 1.35 times the one before, from radius 0.17 to 0.75, turned 51 degrees from each other, each 2.2 times its own radius long and lying along the spiral.
2. **Bands:** a dark ring (`spirel_1`) between every two chambers; the chambers alternate `spirel_2` and `spirel_3`.
3. **Mouth:** the last chamber ends in a flat glowing disc facing forward.

## Colour and light
Chambers `spirel_2` and `spirel_3`, bands `spirel_1`; the only light is `spirel_glow` in the mouth.

## Anchors
`laser` at the mouth (0, 1.9, 0.3); `engine` at the shell's heart (0, -1.2, 0.2).

## Never
Corners: a shell has none.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.47 x 2.64 x 1.17 cells (across x along x height); lowest z -0.21, highest z 0.96.
- Triangles: 748.
- Materials by surface area: `spirel_1` 43%, `spirel_3` 30%, `spirel_2` 24%, `spirel_glow` 3%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.29 x 0.29 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.21 up in steps of 0.13.
```
..5664......
.665665.6864
6.45.565.997
6755.5549.9.
.3355556699.
6775553.5873
46.56365.06.
3..77.78....
..656.656...
```
Paint map of what is seen from above:
```
..a.bc......
..bacba..bb.
.cc..ab.....
.b.c..c.ada.
aaabcab.b...
.bb.cb.cbb..
.b.c.a..c...
..cbb.bb....
...b.ab.....
```
Key: `a` = `spirel_3`, `b` = `spirel_1`, `c` = `spirel_2`, `d` = `spirel_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.40, -1.20, 0.20)
- `laser_0` at (1.19, 1.00, 0.35)

### Lit faces (the only glow)
- `spirel_glow`: 9 faces, e.g. (1.2,1.0) (1.1,0.6) (0.8,0.5) (1.3,0.5) (1.1,0.4) (1.1,0.4) (0.8,0.2) (1.3,0.2) (1.1,0.1)
<!-- measured:end -->
