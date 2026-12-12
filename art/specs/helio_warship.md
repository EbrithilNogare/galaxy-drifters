---
id: helio_warship
name: Helio Warship
family: races
code: art/race_helio.py
---
## Job
The solar cannon: two rings of mirror petals gathering light to one beam emitter.

## Look in one line
Six inner and twelve outer mirror petals in a double flower, a long beam emitter standing at the focus and aimed forward.

## Size
About 12 cells across, 3 high. About 1,500 triangles.

## Layout
1. **Inner petals:** six, 2.8 long and 1.3 wide, pivot radius 0.8, tilted 22 degrees.
2. **Outer petals:** twelve, 3.6 long and 1.7 wide, pivot radius 2.5 (so they overlap the inner ones), tilted 14 degrees, 0.15 higher.
3. **Emitter:** a barrel from the focus (z 1.4) forward 3.4, radius 0.3 with a glowing mouth and a golden core sphere (radius 0.5) at its root.

## Colour and light
Petals `helio_3`, backs and frame `helio_2`/`helio_1`; `helio_glow` for the core and the mouth.

## Anchors
`laser` at the emitter mouth (0, 3.4, 1.4); `engine` at the rear petal (0, -5.0, 0.3).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.84 x 11.84 x 1.75 cells (across x along x height); lowest z 0.15, highest z 1.9.
- Triangles: 804.
- Materials by surface area: `helio_3` 62%, `helio_2` 31%, `helio_1` 6%, `helio_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.99 x 0.99 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.15 up in steps of 0.19.
```
...66..66...
..6..44..6..
.6.448844.6.
6.48222284.6
6.87555578.6
.4.557955.4.
.4.557755.4.
6.87555578.6
6.48222284.6
.6.448844.6.
..6..44..6..
...66..66...
```
Paint map of what is seen from above:
```
............
....a..a....
............
...a..a.a...
.a..abba..a.
.....cb.....
.....cc.....
.a..a..a..a.
...a..a.a...
............
....a..a....
............
```
Key: `a` = `helio_3`, `b` = `helio_1`, `c` = `helio_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.00, 0.30)
- `laser_0` at (0.00, 3.40, 1.40)

### Lit faces (the only glow)
- `helio_glow`: 21 faces, e.g. (0.0,3.4) (-0.1,0.4) (0.1,0.4) (-0.3,0.2) (-0.1,0.2) (0.1,0.2) (0.3,0.2) (-0.2,0.1) (0.2,0.1) (-0.4,0.0) ...
<!-- measured:end -->
