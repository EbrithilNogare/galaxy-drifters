---
id: merrow_transporter
name: Merrow Transporter
family: races
code: art/race_merrow.py
---
## Job
The ferry: a giant flat manta that carries cargo in four sacs and passengers in a row of bulbs. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A very wide manta with two pairs of long cargo sacs on its back, a row of three passenger bulbs along the ridge and two harpoon bundles on the shoulders.

## Size
About 15 cells long (wingspan 15, body 10, tail 5), 2.2 high. About 2,000 triangles.

## Layout
1. **Wing:** diamond, nose (0, 5.4), tips (+-7.5, -0.6), rear corners (+-3.4, -4.8), notch (0, -3.8).
2. **Hold:** four sacs (4.2 long, 2.6 wide) at x +-2.8, y 2.0 and y -2.2, `merrow_2` with glowing seam rings; about 60 % of the body.
3. **Passengers:** three bulbs of radius 0.7 along the ridge at y 4.0, 1.0 and -2.0, glowing rings: forty passengers.
4. **Weapon:** two bundles of 3 harpoons at x +-5.0, y 0.5.
5. **Tail:** a rod to y -8.5 with a fin.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the harpoon mouths; `engine` at the tail root (0, -4.0, 0).

## Never
Lasers; a hold that is a box.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 15 x 14.7 x 2.75 cells (across x along x height); lowest z -0.5, highest z 2.25.
- Triangles: 904.
- Materials by surface area: `merrow_1` 43%, `merrow_2` 41%, `merrow_glow` 11%, `merrow_3` 5%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 1.25 x 1.23 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.31.
```
.....44.....
..48756784..
.3797..7973.
.3487567843.
2..4.34.4..2
..47644674..
..48756784..
..47622674..
...1....1...
............
............
.....22.....
```
Paint map of what is seen from above:
```
.....cc.....
...a.cc.a...
.ccdb..bdcc.
.aabbccbbaa.
...a....a...
...abcaba...
...bbccbb...
...a....a...
............
.....aa.....
............
......c.....
```
Key: `a` = `merrow_1`, `b` = `merrow_2`, `c` = `merrow_3`, `d` = `merrow_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.00, 0.00)
- `laser_0` at (-5.26, 2.35, 0.35)
- `laser_1` at (-5.00, 2.35, 0.35)
- `laser_2` at (-4.74, 2.35, 0.35)
- `laser_3` at (4.74, 2.35, 0.35)
- `laser_4` at (5.00, 2.35, 0.35)
- `laser_5` at (5.26, 2.35, 0.35)

### Lit faces (the only glow)
- `merrow_glow`: 112 faces, e.g. (0.0,5.2) (-0.6,4.0) (-0.6,4.0) (-0.3,4.0) (-0.3,4.0) (-0.0,4.0) (0.0,4.0) (0.3,4.0) (0.3,4.0) (0.6,4.0) ...
<!-- measured:end -->
