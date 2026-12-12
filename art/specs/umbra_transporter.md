---
id: umbra_transporter
name: Umbra Transporter
family: races
code: art/race_umbra.py
---
## Job
The echo hauler: a long body with three echo sacs, two passenger chambers, two ear pairs and one defence horn. Umbra weapon: the sonic horn, a flaring trumpet that sends a shock of sound as glowing rings.

## Look in one line
A long body, three big sacs in a row at the rear, two chambers under the ears for passengers, two pairs of ear fans, a horn in front.

## Size
About 15 cells long, 7.4 wide, 1.8 high. About 2,000 triangles.

## Layout
1. **Body:** y -7 to 6.5, radius 0.55.
2. **Horn:** y 6.2 to 7.8, radius 0.9, three rings.
3. **Ears:** two pairs of fans of radius 3.2 at y 3.2 and 1.0, pointing out at +-100 degrees.
4. **Sacs:** three ellipsoids (3.0 long, 2.0 wide) at y -1.0, -3.8, -6.6 (sides alternately), glowing bands: about 60 % of the length.
5. **Passengers:** two chambers (radius 0.8, glowing) at y 4.8 and 2.0.

## Colour and light
As the miner.

## Anchors
`laser` x1 at the horn mouth; `engine` at the rear (0, -7.0, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.43 x 15.9 x 2.08 cells (across x along x height); lowest z -0.74, highest z 1.34.
- Triangles: 1328.
- Materials by surface area: `umbra_2` 40%, `umbra_1` 27%, `umbra_3` 18%, `umbra_glow` 15%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 1.24 x 1.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.74 up in steps of 0.23.
```
..67..
4.66.4
4.88.4
4.46.4
4.88.4
444644
4.4974
.4676.
.795..
.7764.
..497.
..476.
```
Paint map of what is seen from above:
```
..cc..
..c...
ccbbcc
ac..ca
cccccc
ac.aca
ccbbbc
.aabb.
.bb...
.bbb..
...bb.
...bb.
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -7.00, 0.20)
- `laser_0` at (0.00, 7.80, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 76 faces, e.g. (-0.0,7.6) (-0.6,7.5) (-0.6,7.5) (-0.3,7.5) (-0.3,7.5) (0.0,7.5) (0.3,7.5) (0.3,7.5) (0.6,7.5) (0.6,7.5) ...
<!-- measured:end -->
