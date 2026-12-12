---
id: torin_boss
name: Torin Boss
family: races
code: art/race_torin.py
---
## Job
The Great Gyre: five nested hoops round a spine, cargo spheres in the field, a ring of passenger chambers and four coil cannons. Torin weapon: the coil gun, a barrel running through stacked magnet rings that throw a slug along the field.

## Look in one line
A very long spine with five hoops of rising size, five cargo spheres, three passenger spheres at the front, a big core and four long coil guns.

## Size
About 22 cells long, 10 wide, 6 high. About 4,500 triangles.

## Layout
1. **Spine:** y -11 to 11, radius 0.25.
2. **Hoops:** five at y 6, 3, 0, -3, -6, radius 2.5, 3.4, 4.5, 3.4, 2.5, alternately tilted 0 and 30 degrees.
3. **Bottles:** five spheres (radius 1.0 to 2.2) inside them; the middle one is the core with a glowing band.
4. **Passengers:** three spheres (0.7) at y 9, in hoops (no band: the core carries the light).
5. **Weapon:** four coil guns at x +-1.2 and +-2.4, y 4 to 9, barrels 5 long with five rings.

## Colour and light
As the miner.

## Anchors
`laser` x4 at the muzzles; `engine` at the rear (0, -11.0, 3.0).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.43 x 22.7 x 4.75 cells (across x along x height); lowest z 0.73, highest z 5.49.
- Triangles: 4792.
- Materials by surface area: `torin_2` 54%, `torin_3` 23%, `torin_1` 17%, `torin_glow` 6%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.89 x 1.89 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.73 up in steps of 0.53.
```
.484.
.797.
.767.
17776
45777
47876
47876
45777
15776
.566.
.444.
..4..
```
Paint map of what is seen from above:
```
.aaa.
.aba.
.aba.
.aca.
aacaa
aaaaa
aabaa
aacaa
.aca.
.aba.
.aaa.
..b..
```
Key: `a` = `torin_2`, `b` = `torin_3`, `c` = `torin_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -11.00, 3.00)
- `laser_0` at (-2.40, 9.25, 1.60)
- `laser_1` at (-1.20, 9.25, 4.40)
- `laser_2` at (1.20, 9.25, 4.40)
- `laser_3` at (2.40, 9.25, 1.60)

### Lit faces (the only glow)
- `torin_glow`: 16 faces, e.g. (-0.0,11.4) (-2.4,9.2) (-1.2,9.2) (1.2,9.2) (2.4,9.2) (0.0,0.1) (-1.9,0.0) (-1.9,0.0) (-0.8,0.0) (-0.8,0.0) ...
<!-- measured:end -->
