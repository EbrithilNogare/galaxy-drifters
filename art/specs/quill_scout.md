---
id: quill_scout
name: Quill Scout
family: races
code: art/race_quill.py
---
## Job
The smallest Quill ship: one feather that flies itself.

## Look in one line
A single feather: a thin spine with a barbed vane swept back on both sides, the tip lit gold.

## Size
About 4 cells long, 1.7 wide, 0.2 high. About 200 triangles.

## Layout
1. **Vane:** one flat leaf-shaped plate, 4 long and 1.7 wide at the widest, its edge notched into 9 barbs a side, every barb swept back about 55 degrees. 0.06 thick.
2. **Spine (rachis):** a thin rod down the middle, radius 0.07 at the root growing to 0.1 and ending in a point at the nose, slightly above the vane.
3. **Tip:** a small glowing bead at the nose.

## Colour and light
Vane `quill_2` with `quill_3` barb tips, spine `quill_3`, root block `quill_1`. The only light is `quill_glow` at the nose bead and the engine root.

## Anchors
`laser` at the nose (0, 2.0, 0.1); `engine` at the root (0, -2.0, 0).

## Never
Straight edges, windows, any human part: a feather has no corners.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.51 x 4.3 x 0.3 cells (across x along x height); lowest z 0, highest z 0.3.
- Triangles: 184.
- Materials by surface area: `quill_3` 51%, `quill_2` 38%, `quill_1` 9%, `quill_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.38 x 0.36 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.03.
```
.55.
.11.
.11.
.11.
.55.
....
1..1
....
1..1
1..1
1991
1991
```
Paint map of what is seen from above:
```
..b.
....
..a.
....
....
....
....
.a..
..a.
....
....
..a.
```
Key: `a` = `quill_3`, `b` = `quill_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.00)
- `laser_0` at (0.00, 2.00, 0.10)

### Lit faces (the only glow)
- `quill_glow`: 6 faces, e.g. (-0.1,2.0) (0.1,2.0) (0.0,1.9) (0.0,1.9) (-0.1,1.8) (0.1,1.8)
<!-- measured:end -->
