---
id: torin_fighter
name: Torin Fighter
family: races
code: art/race_torin.py
---
## Job
The gyro lancer: three tilted rings on a rod with two long coil guns. Torin weapon: the coil gun, a barrel running through stacked magnet rings that throw a slug along the field.

## Look in one line
A rod with three tilted hoops, a core sphere, a small hold sphere in a hoop, a cabin sphere and two long coil-gun barrels along the sides.

## Size
About 8 cells long, 3.4 wide, 2.6 high. About 1,900 triangles.

## Layout
1. **Rod:** y -3.6 to 3.8.
2. **Hoops:** radius 1.2 at y 1.4, 0 and -1.4, tilted 0, 40, -40 degrees.
3. **Hold:** a sphere (0.6) in a hoop (0.9) at y -2.4. **Cabin:** a sphere (0.4) at y 2.4.
4. **Weapon:** two coil guns, barrels 3.6 long with six rings, at x +-1.5, y 0.5 to 4.1.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the muzzles; `engine` at the rear (0, -3.6, 2.0).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.68 x 8.3 x 1.79 cells (across x along x height); lowest z 0.9, highest z 2.69.
- Triangles: 1888.
- Materials by surface area: `torin_2` 55%, `torin_3` 23%, `torin_1` 15%, `torin_glow` 7%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 0.74 x 0.69 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.90 up in steps of 0.20.
```
5.5.5
6...6
65556
65256
65676
65586
.768.
.868.
.956.
.876.
.664.
.454.
```
Paint map of what is seen from above:
```
b.b.b
b...b
cabac
babab
baaab
baaab
.aaa.
.aaa.
.aaa.
.aba.
.aba.
..b..
```
Key: `a` = `torin_2`, `b` = `torin_3`, `c` = `torin_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.60, 1.80)
- `laser_0` at (-1.50, 4.35, 1.80)
- `laser_1` at (1.50, 4.35, 1.80)

### Lit faces (the only glow)
- `torin_glow`: 24 faces, e.g. (-1.5,4.3) (1.5,4.3) (-0.0,4.2) (0.0,0.1) (-0.4,0.0) (-0.4,0.0) (-0.1,0.0) (-0.1,0.0) (0.1,0.0) (0.1,0.0) ...
<!-- measured:end -->
