---
id: myriad_worker
name: Myriad Worker
family: races
code: art/race_myriad.py
---
## Job
The carrier swarm: forty shards that hold the cargo inside their loose bag.

## Look in one line
About forty shards flying in a loose egg-shaped cloud, a dense ring of them round a dark core of cargo.

## Size
About 7 cells long, 4.2 wide, 1.2 high. About 200 triangles.

## Layout
1. **Shards:** forty pyramids, 0.85 long, 0.24 radius, pointing forward with random tilt up to 15 degrees.
2. **Bag:** positions on the surface and inside an ellipse 7 long and 4.2 wide (heights -0.5 to 0.7), at least 0.55 apart.
3. **Core:** a small faceted block (1 x 1.4 x 0.6, `myriad_1`) in the middle, the cargo; four shards glow.

## Colour and light
Shards `myriad_1` to `myriad_3`; core `myriad_1`; `myriad_glow` on four shards.

## Anchors
`laser` at the front shard; `engine` at the rear.

## Never
A hull: there is none.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.22 x 7.16 x 1.56 cells (across x along x height); lowest z -0.73, highest z 0.83.
- Triangles: 212.
- Materials by surface area: `myriad_2` 36%, `myriad_3` 33%, `myriad_1` 29%, `myriad_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.6 x 0.6 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.73 up in steps of 0.17.
```
.323.7.
1.3387.
.46228.
337.675
8458782
333.872
885.767
39755.8
333.873
.636364
.33363.
.8.473.
```
Paint map of what is seen from above:
```
..a....
.c.a.b.
.ba.ab.
..c..a.
bbb.aab
bb.aa.a
.....a.
ab..baa
.abb..a
.a...c.
.ab.bb.
.d.bb..
```
Key: `a` = `myriad_2`, `b` = `myriad_3`, `c` = `myriad_1`, `d` = `myriad_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.40, 0.00)
- `laser_0` at (0.00, 3.40, 0.10)

### Lit faces (the only glow)
- `myriad_glow`: 20 faces, e.g. (-1.2,2.3) (-1.1,2.3) (-1.1,2.3) (-1.1,2.3) (-1.0,2.3) (-1.9,0.5) (-1.9,0.5) (-1.9,0.5) (-1.8,0.5) (-1.9,0.4) ...
<!-- measured:end -->
