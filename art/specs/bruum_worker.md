---
id: bruum_worker
name: Bruum Worker
family: races
code: art/race_bruum.py
---
## Job
The builder-hauler: a flower of seven cells, the middle one a tall silo, some capped with wax lids.

## Look in one line
Seven hexagonal cells in a flower, a tall silo in the middle, four cells capped with wax and three open and glowing.

## Size
About 7 cells long, 6.4 wide, 1.4 high. About 700 triangles.

## Layout
1. **Flower:** one centre cell and six round it, all hexagons of radius 1.2, flat-topped, centres 2.08 apart.
2. **Silo:** the centre cell is 1.4 high with a thick `bruum_3` rim and a small cap in the middle.
3. **Outer cells:** 0.6 high; the four rear cells carry flat wax lids (`bruum_2`, 0.1 thick, with a `bruum_3` bar), the front three are open with honey glow.
4. **Scoops:** the three front cells are open, ready to take ore.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims and lids `bruum_3`; the honey of the open cells is `bruum_glow`.

## Anchors
`laser` at the front cell (0, 2.1, 0.6); `engine` at the rear (0, -3.2, 0.1).

## Never
Anything round or smooth.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6 x 6.24 x 1.65 cells (across x along x height); lowest z 0, highest z 1.65.
- Triangles: 636.
- Materials by surface area: `bruum_2` 63%, `bruum_1` 20%, `bruum_3` 12%, `bruum_glow` 6%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.5 x 0.52 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.18.
```
....3003....
............
.3.30..03.3.
....3003....
30.070070.03
.3.709907.3.
.343.99.343.
3...7007...3
....3443....
.343....343.
............
....3443....
```
Paint map of what is seen from above:
```
......b.....
....ba.b....
..b.bc.b.b..
b...b.bb...b
b.a.b.bb.a.b
..b.ba.b.b..
..b.b..b.b..
b.a.b.bb.a.b
b.b.b.bb.b.b
..b.bbbb.b..
....ba.b....
......b.....
```
Key: `a` = `bruum_2`, `b` = `bruum_3`, `c` = `bruum_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.20, 0.10)
- `laser_0` at (0.00, 2.10, 0.60)

### Lit faces (the only glow)
- `bruum_glow`: 32 faces, e.g. (0.0,2.6) (-0.5,2.3) (0.5,2.3) (-0.0,2.1) (0.0,2.1) (-0.5,1.8) (0.5,1.8) (-1.8,1.6) (1.8,1.6) (0.0,1.5) ...
<!-- measured:end -->
