---
id: aerith_scout
name: Aerith Scout
family: races
code: art/race_aerith.py
---
## Job
The smallest Aerith ship: a little blimp with a lamp.

## Look in one line
A smooth pale airship envelope with crossed rear fins and a small gondola hanging out in front, one pink lamp.

## Size
About 4 cells long, 2.2 wide, 1.4 high. About 250 triangles.

## Layout
1. **Envelope:** an eight-sided ellipsoid 3.4 long, 1.8 wide, 1.4 high, banded `aerith_3` and `aerith_2`.
2. **Fins:** two thin triangular fins at the rear, one up-and-down and one side to side, 1.0 high, `aerith_1`.
3. **Gondola:** a small box 0.5 x 0.7 slung under the nose and forward of it, with a pink lamp.

## Colour and light
Envelope `aerith_3`/`aerith_2` bands, fins and gondola `aerith_1`; the only light is `aerith_glow` at the gondola lamp.

## Anchors
`laser` at the gondola (0, 2.0, -0.4); `engine` at the rear (0, -1.7, 0.2).

## Never
Hard edges on the envelope.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.8 x 4.19 x 2 cells (across x along x height); lowest z -0.2, highest z 1.8.
- Triangles: 184.
- Materials by surface area: `aerith_2` 34%, `aerith_1` 33%, `aerith_3` 32%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.36 x 0.35 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.20 up in steps of 0.22.
```
.202.
..4..
45654
.....
6.7.6
.....
6.7.6
.....
6.9.6
.444.
45654
44944
```
Paint map of what is seen from above:
```
..d..
..a..
..b..
.a.a.
.....
.b.b.
.....
.a.a.
.....
.b.b.
..c..
.....
```
Key: `a` = `aerith_2`, `b` = `aerith_3`, `c` = `aerith_1`, `d` = `aerith_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.70, 0.80)
- `laser_0` at (0.00, 2.00, -0.20)

### Lit faces (the only glow)
- `aerith_glow`: 20 faces, e.g. (-0.1,2.3) (-0.0,2.3) (-0.0,2.3) (-0.0,2.3) (0.0,2.3) (0.0,2.3) (0.0,2.3) (0.1,2.3) (-0.1,2.2) (-0.1,2.2) ...
<!-- measured:end -->
