---
id: merrow_worker
name: Merrow Worker
family: races
code: art/race_merrow.py
---
## Job
The hauler: a manta that swallows ore into a pouch slung under its belly.

## Look in one line
A broad manta ray with two big scoop horns at the nose and two fat cargo sacs on its back.

## Size
About 7 cells long counting the tail (wingspan 7.4, body 5, tail 2), 1.0 high with the sacs. About 700 triangles.

## Layout
1. **Wing:** the scout's diamond scaled to span 7.4, plan points nose (0, 2.4), tips (+-3.7, -0.2), rear corners (+-1.5, -1.8), notch (0, -1.3). Underside z -0.25 to 0, top z 0 to 0.24.
2. **Ridge:** a rounded spine from y 2 to -1.6, 0.35 radius, 0.5 high.
3. **Scoop horns:** two long flat horns from the nose, each curling outward and forward 1.8 long and 0.7 wide at the mouth, open sides facing inward, `merrow_3` rims.
4. **Cargo sacs:** two ellipsoids on the back, one each side of the ridge at x +-1.15, 2.6 long and 1.4 wide, rising 0.7 above the wing (z 0.2 centre), `merrow_1` ends and `merrow_2` middle, each with a glowing seam ring round its middle.
5. **Tail:** a rod from y -1.4 to -3.6, radius 0.18 to 0.03, ending in a small fin.
6. **Edge glow:** thin strips on the leading edges of the wing .

## Colour and light
Wing as the scout; `merrow_glow` on the leading edges and the sacs' seam rings.

## Anchors
`laser` at the nose between the horns (0, 2.4, 0.1); `engine` at the tail root (0, -1.5, 0).

## Never
A hard box for the hold: the sacs are round. No guns on the wings.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.4 x 7.72 x 1.44 cells (across x along x height); lowest z -0.52, highest z 0.92.
- Triangles: 368.
- Materials by surface area: `merrow_1` 42%, `merrow_2` 38%, `merrow_glow` 11%, `merrow_3` 9%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.62 x 0.64 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.52 up in steps of 0.16.
```
..34....43..
......3.....
...354453...
....5655....
...784487...
344794497443
...674476...
...456554...
...3.44.3...
............
.....34.....
.....33.....
```
Paint map of what is seen from above:
```
............
...aa..ac...
.....cc.....
............
...ab..ba...
...aaccaa...
..aaa.baaa..
...baccab...
............
.....bb.....
............
......c.....
```
Key: `a` = `merrow_2`, `b` = `merrow_1`, `c` = `merrow_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.50, 0.00)
- `laser_0` at (0.00, 2.40, 0.10)

### Lit faces (the only glow)
- `merrow_glow`: 32 faces, e.g. (0.0,2.2) (-1.8,1.1) (1.8,1.1) (-1.7,1.0) (-1.7,1.0) (1.7,1.0) (1.7,1.0) (-1.6,0.9) (1.6,0.9) (-1.1,0.1) ...
<!-- measured:end -->
