---
id: torin_transporter
name: Torin Transporter
family: races
code: art/race_torin.py
---
## Job
The field freighter: three big hoops each holding a cargo sphere, a passenger sphere ring at the front. Torin weapon: the coil gun, a barrel running through stacked magnet rings that throw a slug along the field.

## Look in one line
A long rod with three large hoops, each round a big cargo sphere, a ring of three passenger spheres at the front and two coil guns.

## Size
About 15 cells long, 6 wide, 4 high. About 2,800 triangles.

## Layout
1. **Rod:** y -7.5 to 7.5.
2. **Bottles:** three spheres (radius 1.5) at y 2, -2.2, -6.4, each in a hoop of radius 2.4 (tube 0.15), glowing bands: about 70 % of the length.
3. **Passengers:** three spheres (radius 0.6) round the rod at y 5.6, each in a small hoop, glowing.
4. **Weapon:** two coil guns at x +-1.0, y 5.0 to 7.6.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the muzzles; `engine` at the rear (0, -7.5, 2.0).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.06 x 16.8 x 3.71 cells (across x along x height); lowest z 0.65, highest z 4.35.
- Triangles: 2500.
- Materials by surface area: `torin_2` 32%, `torin_1` 26%, `torin_glow` 23%, `torin_3` 18%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.27 x 1.4 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.65 up in steps of 0.41.
```
4574
5694
4684
4774
6786
4664
4774
6786
4666
4776
6786
3666
```
Paint map of what is seen from above:
```
bbbb
baab
aaaa
acca
abba
aaaa
acca
abba
aaaa
acca
abba
aaaa
```
Key: `a` = `torin_2`, `b` = `torin_3`, `c` = `torin_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -7.50, 2.50)
- `laser_0` at (-1.00, 7.85, 2.30)
- `laser_1` at (1.00, 7.85, 2.30)

### Lit faces (the only glow)
- `torin_glow`: 64 faces, e.g. (-1.0,7.9) (-0.0,7.9) (1.0,7.9) (-1.0,5.7) (0.5,5.7) (0.5,5.7) (-1.5,5.6) (-1.5,5.6) (-1.2,5.6) (-1.2,5.6) ...
<!-- measured:end -->
