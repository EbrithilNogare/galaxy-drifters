---
id: vireo_worker
name: Vireo Worker
family: races
code: art/race_vireo.py
---
## Job
The gatherer: a stem with three leaves and two big seed pods as cargo.

## Look in one line
A long stem with three leaf pairs, two ovoid pods hanging at the stem's end, pink glow in the pods.

## Size
About 7 cells long, 5 wide, 0.8 high. About 600 triangles.

## Layout
1. **Stem:** a lathe along the ship, y -3.3 to 3.3, radius 0.18 to 0.1.
2. **Leaves:** three pairs at y 1.8, 0.2, -1.4, each 2.2 to 1.8 long, 1.0 wide, angled 55 degrees out from the stem.
3. **Pods:** two ovoid pods of radius 0.75 at the rear, at x +-0.8, each with a pink glow band.

## Colour and light
Leaves `vireo_2`/`vireo_3`, stem `vireo_1`, pods `vireo_1`; `vireo_glow` bands.

## Anchors
`laser` at the stem tip; `engine` between the pods (0, -3.4, 0).

## Never
Boxes.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.8 x 7.17 x 1.23 cells (across x along x height); lowest z -0.32, highest z 0.92.
- Triangles: 1012.
- Materials by surface area: `vireo_2` 37%, `vireo_1` 34%, `vireo_3` 18%, `vireo_glow` 11%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.63 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.32 up in steps of 0.14.
```
334333
333333
333333
333333
333333
.3333.
333333
333333
.3333.
.6266.
597596
.6466.
```
Paint map of what is seen from above:
```
c....c
caccac
..cc..
cc..cc
.acca.
..bb..
cc..cc
.acca.
......
......
.bbbb.
.bb.b.
```
Key: `a` = `vireo_3`, `b` = `vireo_1`, `c` = `vireo_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.40, 0.10)
- `laser_0` at (0.00, 3.30, 0.15)

### Lit faces (the only glow)
- `vireo_glow`: 16 faces, e.g. (-0.8,-3.0) (0.8,-3.0) (-1.3,-3.1) (-1.2,-3.1) (-0.9,-3.1) (-0.7,-3.1) (-0.4,-3.1) (-0.3,-3.1) (0.3,-3.1) (0.4,-3.1) ...
<!-- measured:end -->
