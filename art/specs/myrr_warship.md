---
id: myrr_warship
name: Myrr Warship
family: races
code: art/race_myrr.py
---
## Job
The war bloom: one giant cap ringed by smaller ones, spore cannons growing from the rim.

## Look in one line
A giant domed cap with scale patches, ringed by twelve small caps on stalks, glowing spore tubes pointing out of the front.

## Size
About 12 cells across, 2.4 high. About 1,800 triangles.

## Layout
1. **Great cap:** radius 3.6, 1.6 high, two rings of raised scale patches, a `myrr_3` crown.
2. **Small caps:** twelve caps of radius 0.8 on short stalks in a ring at radius 5, each with a glowing rim.
3. **Spore tubes:** three slim tubes pointing forward from the great cap's front edge, with glowing mouths.

## Colour and light
Caps `myrr_2`, patches and crown `myrr_3`, stalks `myrr_1`; `myrr_glow` on rims and tube mouths.

## Anchors
`laser` x3 at the tube mouths; `engine` behind the great cap (0, -4.0, 0.3).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.26 x 11.26 x 2.05 cells (across x along x height); lowest z 0.05, highest z 2.1.
- Triangles: 1820.
- Materials by surface area: `myrr_glow` 42%, `myrr_2` 40%, `myrr_3` 12%, `myrr_1` 6%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.94 x 0.94 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.05 up in steps of 0.23.
```
...144441...
.22.2112.22.
.231.43.132.
1.13466441.1
32.467764.23
213679976312
21.659956.12
32.467764.23
1.13466431.1
.231..3.132.
.22.2112.22.
...132231...
```
Paint map of what is seen from above:
```
...babbab...
.bbbbbdbbbb.
.ba......ab.
bb..bbbb..bb
ab.bccccb.ba
bb.bccccb.bb
bb.bcaccb.bb
ab.bccccb.ba
bb..bbbb..bb
.ba......ab.
.bbbbbbbbbb.
...babbab...
```
Key: `a` = `myrr_glow`, `b` = `myrr_2`, `c` = `myrr_3`, `d` = `myrr_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.00, 0.30)
- `laser_0` at (-1.30, 5.20, 0.90)
- `laser_1` at (0.00, 5.20, 0.90)
- `laser_2` at (1.30, 5.20, 0.90)

### Lit faces (the only glow)
- `myrr_glow`: 133 faces, e.g. (-1.6,5.5) (-1.0,5.5) (1.0,5.5) (1.6,5.5) (-1.3,5.2) (-0.0,5.2) (1.3,5.2) (-2.0,5.1) (-0.6,5.1) (0.6,5.1) ...
<!-- measured:end -->
