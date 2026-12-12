---
id: aerith_warship
name: Aerith Warship
family: races
code: art/race_aerith.py
---
## Job
The sky fortress: a wide flat envelope ringed by smaller lobes, a belt of gun gondolas hanging past its rim.

## Look in one line
A wide oblate balloon with six smaller balloons round it and a ring deck with eight gun pods reaching past the rim.

## Size
About 12 cells across, 3 high. About 1,700 triangles.

## Layout
1. **Main envelope:** a flattened ellipsoid, radius 4.0, 1.8 high.
2. **Lobes:** six smaller envelopes (radius 1.4) at radius 4.6, joined by straps.
3. **Ring deck:** a flat ring from radius 3.4 to 5.6 under everything, `aerith_1`, with eight pods (0.7 box) at radius 5.8 each with a pink lamp; the front three are the guns.

## Colour and light
Envelopes `aerith_3`/`aerith_2`, deck and pods `aerith_1`; `aerith_glow` lamps.

## Anchors
`laser` x3 at the front pods; `engine` at the rear pod (0, -6.0, -0.3).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.5 x 12.5 x 3.75 cells (across x along x height); lowest z -0.55, highest z 3.2.
- Triangles: 720.
- Materials by surface area: `aerith_3` 44%, `aerith_2` 32%, `aerith_1` 24%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 1.04 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.55 up in steps of 0.42.
```
....1111....
.1525..5521.
.1576146751.
.1.65..45.1.
154281816451
5761..9.8675
544......542
154281816451
.1.65..45.1.
.1576146751.
.1525..5521.
....1111....
```
Paint map of what is seen from above:
```
.....da.....
.adbbaa.bda.
.ddaa.aaadd.
..aaabab.a..
..ab.b.a.a..
babba.b.bbaa
dab...a.a.ad
..ab.b.b.a..
..abbabb.a..
.ddaa.baadd.
.adbbaa.bda.
.....da.....
```
Key: `a` = `aerith_2`, `b` = `aerith_3`, `d` = `aerith_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.90, -0.30)
- `laser_0` at (0.00, 5.90, -0.30)
- `laser_1` at (-4.17, 4.17, -0.30)
- `laser_2` at (4.17, 4.17, -0.30)

### Lit faces (the only glow)
- `aerith_glow`: 160 faces, e.g. (-0.1,6.0) (-0.0,6.0) (-0.0,6.0) (0.0,6.0) (0.0,6.0) (0.1,6.0) (-0.1,5.9) (-0.1,5.9) (-0.0,5.9) (-0.0,5.9) ...
<!-- measured:end -->
