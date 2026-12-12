---
id: dunar_scout
name: Dunar Scout
family: races
code: art/race_dunar.py
---
## Job
The smallest Dunar ship: one barchan dune that crawls on the wind.

## Look in one line
A small crescent dune with its horns pointing back, terraced in three steps, a hot line along the crest.

## Size
About 4 cells long, 4 wide, 0.7 high. About 250 triangles.

## Layout
1. **Plan:** a crescent, nose (0, 2.0), flanks widest (+-2.0, -0.8), horn tips (+-1.9, -2.0), the lee notch back to (0, 0).
2. **Terraces:** three layers (z 0 to 0.25, 0.25 to 0.5, 0.5 to 0.7), each pulled in 0.3.
3. **Crest:** a thin glowing line along the lee edge of the top layer.

## Colour and light
Terraces `dunar_1`, `dunar_2`, `dunar_3` from below; the only light is `dunar_glow` on the crest.

## Anchors
`laser` at the nose (0, 2.0, 0.3); `engine` between the horns (0, -0.5, 0.2).

## Never
Edges that look machined; windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4 x 4 x 0.76 cells (across x along x height); lowest z 0, highest z 0.76.
- Triangles: 240.
- Materials by surface area: `dunar_1` 37%, `dunar_2` 30%, `dunar_3` 30%, `dunar_glow` 3%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.08.
```
......8.....
..58....85..
............
............
05...88...50
.8.8..8.8.8.
...80..08...
............
88........98
.85......58.
8..........8
0..........0
```
Paint map of what is seen from above:
```
............
....a..a....
............
.a........a.
............
....d..d....
a...aa.a...a
..da....ad..
.d........d.
a..........a
.a........a.
............
```
Key: `a` = `dunar_1`, `d` = `dunar_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -0.50, 0.20)
- `laser_0` at (0.00, 1.80, 0.30)

### Lit faces (the only glow)
- `dunar_glow`: 42 faces, e.g. (0.0,0.3) (0.0,0.3) (-0.5,0.2) (0.5,0.2) (-0.5,0.1) (-0.4,0.1) (-0.4,0.1) (0.4,0.1) (0.4,0.1) (0.5,0.1) ...
<!-- measured:end -->
