---
id: umbra_miner
name: Umbra Miner
family: races
code: art/race_umbra.py
---
## Job
The resonance cracker: a horn shatters rock by sound, a big echo sac keeps the pieces, a listening chamber holds the crew. Umbra weapon: the sonic horn, a flaring trumpet that sends a shock of sound as glowing rings.

## Look in one line
A body with a large horn in front, two ear fans, a large echo sac at the rear and a chamber for the crew under the ears, a small second horn for defence.

## Size
About 9 cells long, 5.4 wide, 1.4 high. About 1,500 triangles.

## Layout
1. **Body:** y -3.4 to 3.4, radius 0.5.
2. **Cracker horn:** y 3.0 to 5.0, flaring to radius 0.95, three glowing rings.
3. **Ears:** two fans of radius 2.4 at y 1.4, pointing out and back at +-110 degrees.
4. **Hold:** an echo sac (faceted ellipsoid 3.2 long, 2.2 wide, 1.4 high) at the rear, y -1.6, with a glowing band: about 40 % of the body.
5. **Chamber:** a faceted sphere (radius 0.65) at y 0.4, `umbra_3`, glowing band: the crew.
6. **Weapon:** a small sonic horn (to radius 0.5) on each side at x +-1.0, y 2.4 to 3.6.

## Colour and light
Body `umbra_1`, horns and ears `umbra_2`, ribs `umbra_3`; the only light is `umbra_glow` on horn rings and the chamber and sac bands.

## Anchors
`laser` x3 at the horn mouths; `engine` at the rear (0, -3.4, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.6 x 8.4 x 2.29 cells (across x along x height); lowest z -0.84, highest z 1.44.
- Triangles: 824.
- Materials by surface area: `umbra_2` 33%, `umbra_1` 31%, `umbra_3` 19%, `umbra_glow` 18%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.7 x 0.7 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.84 up in steps of 0.25.
```
..4674..
...56...
.465564.
4.4..4.4
4......4
4..66..4
4..77..4
.4.66.4.
..5665..
..7697..
..5665..
...55...
```
Paint map of what is seen from above:
```
...cc...
...aa...
..caac..
c.abba.c
.c....c.
ca....ac
c.cccc.c
c..bb..c
.cbbb.c.
...bbb..
..bbb...
...aa...
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.40, 0.20)
- `laser_0` at (0.00, 5.00, 0.20)
- `laser_1` at (-1.00, 3.60, 0.20)
- `laser_2` at (1.00, 3.60, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 68 faces, e.g. (-0.6,4.7) (-0.6,4.7) (-0.3,4.7) (-0.3,4.7) (0.0,4.7) (0.3,4.7) (0.3,4.7) (0.6,4.7) (0.6,4.7) (-0.0,4.6) ...
<!-- measured:end -->
