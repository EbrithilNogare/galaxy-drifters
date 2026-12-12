---
id: spirel_worker
name: Spirel Worker
family: races
code: art/race_spirel.py
---
## Job
The hauler: a big shell riding on a flat foot, the chambers are the hold.

## Look in one line
A larger coiled shell of nine chambers on a flat oval foot, the mouth open and glowing forward.

## Size
About 7 cells across, 1.6 high. About 1,000 triangles.

## Layout
1. **Shell:** nine chambers on the same spiral (radius 0.25 to 1.35, ratio 1.3, 45 degrees apart).
2. **Foot:** a flat oval plate 5.6 long and 4 wide, 0.3 thick, under the shell, `spirel_1` with a `spirel_2` rim, with a scoop notch at the front.
3. **Mouth:** a glowing disc on the last chamber.

## Colour and light
As the scout; foot `spirel_1` and `spirel_2`.

## Anchors
`laser` at the mouth (0, 2.6, 0.5); `engine` at the foot's rear (0, -2.6, 0.1).

## Never
Boxes, straight walls.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.2 x 6.6 x 1.64 cells (across x along x height); lowest z -0.24, highest z 1.41.
- Triangles: 912.
- Materials by surface area: `spirel_1` 50%, `spirel_2` 33%, `spirel_3` 15%, `spirel_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.58 x 0.55 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.24 up in steps of 0.18.
```
..2.2.2..
.2.....2.
.5654....
266662664
655565997
675556992
67655.873
467668.6.
2.67763.2
...66....
.2.....2.
..2.2.2..
```
Paint map of what is seen from above:
```
...b.b...
..b...b..
b.ca....b
.bcab.bb.
baaacbc.b
.caca..c.
cbcaaabb.
baacbba.b
..b.cb...
b.......b
..b...b..
...b.b...
```
Key: `a` = `spirel_2`, `b` = `spirel_1`, `c` = `spirel_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.10)
- `laser_0` at (1.66, 1.41, 0.55)

### Lit faces (the only glow)
- `spirel_glow`: 9 faces, e.g. (1.7,1.4) (1.5,0.9) (1.2,0.7) (1.8,0.7) (1.5,0.5) (1.5,0.5) (1.2,0.3) (1.8,0.3) (1.5,0.1)
<!-- measured:end -->
