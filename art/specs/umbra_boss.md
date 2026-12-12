---
id: umbra_boss
name: Umbra Boss
family: races
code: art/race_umbra.py
---
## Job
The Great Ear: a huge body with three horns and three pairs of giant ears, sacs and a hall of chambers. Umbra weapon: the sonic horn, a flaring trumpet that sends a shock of sound as glowing rings.

## Look in one line
A long body, one great horn and two smaller ones in front, three pairs of huge ear fans, four big echo sacs and four chambers.

## Size
About 22 cells long, 14 wide, 2.4 high. About 2,800 triangles.

## Layout
1. **Body:** y -10 to 10, radius 0.9.
2. **Horns:** the great one y 9 to 13, radius 1.6, four rings; two side horns at x +-2.0, y 8 to 11.5, radius 0.9.
3. **Ears:** three pairs of fans of radius 6.0 (110 degrees) at y 5, 1.5 and -2, pointing out at +-100 degrees, ribs 8.
4. **Sacs and chambers:** four sacs (4 x 2.6) at y -2, -5.5, -9 along the sides and four chambers (radius 1.0) at y 6, 3, 0, -3.

## Colour and light
As the miner.

## Anchors
`laser` x3 at the horn mouths; `engine` at the rear (0, -10.5, 0.2).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.66 x 24.09 x 3.65 cells (across x along x height); lowest z -1.62, highest z 2.02.
- Triangles: 2528.
- Materials by surface area: `umbra_2` 52%, `umbra_1` 19%, `umbra_3` 15%, `umbra_glow` 14%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 1.95 x 2.01 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.62 up in steps of 0.41.
```
..797..
4.555.4
4.454.4
4.685.4
4..7..4
4.685.4
4468644
4488854
4468644
4487854
.48784.
.48785.
```
Paint map of what is seen from above:
```
...c...
..cac..
c.a.a.c
cc.b.cc
accccca
ccccccc
acbbbca
acbbbca
ccbcbcc
c.bbb.c
.cbbbc.
..bbb..
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -10.50, 0.20)
- `laser_0` at (0.00, 13.00, 0.20)
- `laser_1` at (-2.00, 11.50, 0.20)
- `laser_2` at (2.00, 11.50, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 172 faces, e.g. (-0.0,13.1) (-1.6,13.0) (-1.6,13.0) (-0.6,13.0) (-0.6,13.0) (0.0,13.0) (0.6,13.0) (0.6,13.0) (1.6,13.0) (1.6,13.0) ...
<!-- measured:end -->
