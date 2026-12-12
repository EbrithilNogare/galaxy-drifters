---
id: umbra_scout
name: Umbra Scout
family: races
code: art/race_umbra.py
---
## Job
The smallest Umbra ship: a slim body with one horn to shout with and two ears to listen.

## Look in one line
A thin dark body with a flaring horn in front and two fan-shaped ears swept back, cold white rings along the horn.

## Size
About 4 cells long, 3.4 wide, 0.8 high. About 350 triangles.

## Layout
1. **Body:** a tapering rod 2.6 long, radius 0.3, y -1.2 to 1.4.
2. **Horn:** a flaring trumpet from y 1.0 to 2.1, radius 0.12 to 0.55.
3. **Rings:** two thin glowing rings round the horn at 60 % and 85 % of its length.
4. **Ears:** two flat fans of radius 1.6 (100 degrees wide), apex at the body at y 0, pointing out and back (+-130 degrees from forward), with five ribs each.

## Colour and light
Body `umbra_1`, horn `umbra_2`, ears `umbra_2` with `umbra_3` ribs; the only light is `umbra_glow` on the horn rings.

## Anchors
`laser` at the horn mouth (0, 2.1, 0.2); `engine` at the body end (0, -1.2, 0.1).

## Never
Windows, hard plates: the ship is all listening.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.62 x 3.73 x 1.1 cells (across x along x height); lowest z -0.35, highest z 0.75.
- Triangles: 416.
- Materials by surface area: `umbra_2` 45%, `umbra_3` 28%, `umbra_1` 21%, `umbra_glow` 6%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.3 x 0.31 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.35 up in steps of 0.12.
```
....7697....
....4674....
.....55.....
.....55.....
.....66.....
4..........4
.....44.....
4..........4
4....66....4
.4........4.
.4...55...4.
...4.44.4...
```
Paint map of what is seen from above:
```
.....bb.....
.....aa.....
.....aa.....
.....cc.....
............
............
b.b..cc..b.b
..b......b..
...b....b...
b.a.bccb.a.b
..b......b..
....b..b....
```
Key: `a` = `umbra_2`, `b` = `umbra_3`, `c` = `umbra_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.20, 0.10)
- `laser_0` at (0.00, 2.10, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 20 faces, e.g. (0.0,1.9) (-0.3,1.8) (-0.3,1.8) (-0.1,1.8) (-0.1,1.8) (0.0,1.8) (0.1,1.8) (0.1,1.8) (0.3,1.8) (0.3,1.8) ...
<!-- measured:end -->
