---
id: umbra_warship
name: Umbra Warship
family: races
code: art/race_umbra.py
---
## Job
The sound cannon: three horns in front and two huge ears that gather the echo.

## Look in one line
A narrow body with a big central horn and two smaller ones, two very large fan ears swept back, glowing rings on every horn.

## Size
About 12 cells long, 11 wide, 1.4 high. About 1,300 triangles.

## Layout
1. **Body:** y -4 to 3.5, radius 0.7 in the middle.
2. **Horns:** a central horn y 2.5 to 6.0, flaring to radius 1.2; two side horns at x +-1.4, y 2.0 to 4.4, flaring to radius 0.7. Two to three glowing rings on each.
3. **Ears:** two fans of radius 4.8, 110 degrees wide, apex at y 0.5, pointing back and out (+-125 degrees), with eight ribs each.

## Colour and light
Body `umbra_1`, horns and ears `umbra_2`, ribs `umbra_3`; `umbra_glow` on the horn rings.

## Anchors
`laser` x3 at the horn mouths; `engine` at the body end (0, -4.0, 0.2).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.84 x 10.34 x 2.4 cells (across x along x height); lowest z -1, highest z 1.4.
- Triangles: 844.
- Materials by surface area: `umbra_2` 55%, `umbra_3` 19%, `umbra_1` 18%, `umbra_glow` 8%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.9 x 0.94 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.00 up in steps of 0.27.
```
....4794....
...676676...
...465564...
....5555....
4...5..5...4
4....76....4
4..........4
............
4....76....4
.4........4.
..44.55.44..
```
Paint map of what is seen from above:
```
.....cc.....
.....aa.....
....caac....
....abba....
c.c......c.c
..c......c..
c.c..bb..c.c
c.ac....ca.c
.c.cccccc.c.
..c..bb..c..
...cc..cc...
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.00, 0.20)
- `laser_0` at (0.00, 6.00, 0.20)
- `laser_1` at (-1.40, 4.40, 0.20)
- `laser_2` at (1.40, 4.40, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 70 faces, e.g. (-0.0,5.5) (-0.8,5.4) (-0.8,5.4) (-0.3,5.4) (-0.3,5.4) (0.0,5.4) (0.3,5.4) (0.3,5.4) (0.8,5.4) (0.8,5.4) ...
<!-- measured:end -->
