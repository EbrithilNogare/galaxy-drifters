---
id: umbra_fighter
name: Umbra Fighter
family: races
code: art/race_umbra.py
---
## Job
The sound skirmisher: two horns side by side and a swept ear pair, a small sac and a chamber. Umbra weapon: the sonic horn, a flaring trumpet that sends a shock of sound as glowing rings.

## Look in one line
A slim body with two forward horns, one ear fan each side swept far back, a small echo sac and a chamber for two.

## Size
About 8 cells long, 4.4 wide, 1.0 high. About 1,000 triangles.

## Layout
1. **Body:** y -3 to 3, radius 0.35.
2. **Horns:** two at x +-0.7, y 2.2 to 4.2, flaring to radius 0.7, two rings.
3. **Ears:** two fans of radius 2.2 at y 0.4, pointing out and back at +-140 degrees.
4. **Hold:** a small sac (1.6 x 1.0) at y -1.8. **Chamber:** a sphere (0.4) at y 0.2.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the horn mouths; `engine` at the rear (0, -3.0, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.07 x 7.2 x 1.4 cells (across x along x height); lowest z -0.5, highest z 0.9.
- Triangles: 680.
- Materials by surface area: `umbra_2` 42%, `umbra_1` 24%, `umbra_3` 22%, `umbra_glow` 12%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.63 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.16.
```
.497794.
..6556..
........
..5555..
........
...66...
4..88..4
4..66..4
...66...
.447844.
...78...
...65...
```
Paint map of what is seen from above:
```
..cccc..
..aaaa..
..a..a..
...bb...
........
........
.c.cc.c.
cccbbccc
c.acca.c
.c.aa.c.
...bb...
....a...
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.00, 0.20)
- `laser_0` at (-0.70, 4.20, 0.20)
- `laser_1` at (0.70, 4.20, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 58 faces, e.g. (-0.7,3.8) (0.7,3.8) (-1.1,3.7) (-1.1,3.7) (-0.9,3.7) (-0.9,3.7) (-0.5,3.7) (-0.5,3.7) (-0.3,3.7) (-0.3,3.7) ...
<!-- measured:end -->
