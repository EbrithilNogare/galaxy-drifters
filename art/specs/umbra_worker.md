---
id: umbra_worker
name: Umbra Worker
family: races
code: art/race_umbra.py
---
## Job
The cave hauler: a thick body with four listening ears, a hold slung at the back.

## Look in one line
A long thick body with two pairs of ear fans and a short horn in front, a round cargo sac behind.

## Size
About 7 cells long, 6 wide, 1.0 high. About 800 triangles.

## Layout
1. **Body:** a rod y -2.6 to 2.6, radius 0.5 in the middle.
2. **Horn:** at the front, y 2.2 to 3.4, flaring to radius 0.7, with two glowing rings.
3. **Ears:** two pairs of fans of radius 2.6, apex at y 1.2 and -0.4, pointing out at +-100 degrees.
4. **Sac:** a faceted ellipsoid 2.4 long, 1.6 wide at the rear (y -3.8 to -1.4), `umbra_1`, with a faint `umbra_3` band.

## Colour and light
Body and sac `umbra_1`, ears and horn `umbra_2`, ribs `umbra_3`; `umbra_glow` on the horn rings.

## Anchors
`laser` at the horn mouth; `engine` at the sac (0, -3.8, 0.2).

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.07 x 7.2 x 1.7 cells (across x along x height); lowest z -0.65, highest z 1.05.
- Triangles: 892.
- Materials by surface area: `umbra_2` 52%, `umbra_3` 25%, `umbra_1` 21%, `umbra_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.61 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.65 up in steps of 0.19.
```
.4.4784.4.
....55....
4...55...4
44..76..44
4........4
4........4
44..44..44
4.4.76.4.4
....66....
.4.4894.4.
..468964..
....66....
```
Paint map of what is seen from above:
```
....cc....
c...aa...c
c.c.bb.c.c
..c....c..
cac....cac
c.ccbbcc.c
.ac....ca.
c.c....c.c
c..cbbc..c
.c..ba..c.
....aa....
....ab....
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.80, 0.20)
- `laser_0` at (0.00, 3.40, 0.20)

### Lit faces (the only glow)
- `umbra_glow`: 20 faces, e.g. (-0.4,3.1) (-0.4,3.1) (-0.2,3.1) (-0.2,3.1) (0.0,3.1) (0.2,3.1) (0.2,3.1) (0.4,3.1) (0.4,3.1) (-0.0,3.0) ...
<!-- measured:end -->
