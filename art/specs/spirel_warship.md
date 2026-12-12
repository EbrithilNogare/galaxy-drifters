---
id: spirel_warship
name: Spirel Warship
family: races
code: art/race_spirel.py
---
## Job
The war shell: eleven chambers, a ring of glowing spines and a wide mouth that fires.

## Look in one line
A great coiled shell of eleven chambers with a spine on every chamber and a big glowing mouth in front.

## Size
About 12 cells across, 2.6 high. About 2,300 triangles.

## Layout
1. **Shell:** eleven chambers, radius 0.35 to 2.3 (ratio 1.27, 40 degrees apart).
2. **Spines:** on every chamber a cone spine 0.9 to 1.2 long standing out along the radius, with a glowing tip on the last six.
3. **Mouth:** the last chamber is open, a wide glowing disc with a thick `spirel_3` lip.

## Colour and light
Chambers `spirel_2`/`spirel_3`, bands `spirel_1`; `spirel_glow` for the mouth and the spine tips.

## Anchors
`laser` x3 at the three front spine tips; `engine` at the shell's heart (0, -3.0, 0.3).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10.47 x 8.59 x 3.05 cells (across x along x height); lowest z -0.57, highest z 2.49.
- Triangles: 1012.
- Materials by surface area: `spirel_1` 41%, `spirel_3` 34%, `spirel_2` 23%, `spirel_glow` 3%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.87 x 0.86 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.57 up in steps of 0.34.
```
..55.5......
.465665556..
566666560873
.66555649996
467555569976
5676554.867.
.674636..6..
.367738066..
.5566666.6..
.....5......
```
Paint map of what is seen from above:
```
..a..a......
...abc.a....
acbaccaabb..
.bcac.baad.a
.aacaab..a..
aab.cba.bb..
..bc...c....
..cbbabbca..
..a.bab.....
.....a......
```
Key: `a` = `spirel_3`, `b` = `spirel_1`, `c` = `spirel_2`, `d` = `spirel_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (-0.50, -4.00, 0.30)
- `laser_0` at (5.23, 0.91, 1.56)
- `laser_1` at (3.32, -2.78, 1.49)
- `laser_2` at (-0.17, -4.26, 1.42)

### Lit faces (the only glow)
- `spirel_glow`: 15 faces, e.g. (3.1,2.6) (-4.9,2.3) (2.8,1.6) (2.2,1.3) (3.4,1.3) (2.8,0.9) (2.8,0.9) (5.2,0.9) (2.2,0.6) (3.4,0.6) ...
<!-- measured:end -->
