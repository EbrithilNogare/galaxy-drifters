---
id: quill_worker
name: Quill Worker
family: races
code: art/race_quill.py
---
## Job
The hauler: a pair of folded wings holding a bundle of cargo between them.

## Look in one line
Two arched feather wings, seven feathers each, closed round a round cargo bundle.

## Size
About 7 cells long, 7 wide, 1.2 high. About 900 triangles.

## Layout
1. **Wings:** one each side, seven feathers (2.5 to 3.2 long, 0.7 wide, 3 barbs a side) fanned from a shoulder at x +-0.9, spread from 10 to 70 degrees outward and rising 0.5 along their length, so they cup the cargo.
2. **Bundle:** a rounded ellipsoid 2.6 long and 1.8 wide in the middle, `quill_1` with two `quill_2` bands, a glowing seam.
3. **Tail:** two long streamer feathers (2.6 long) back from the root.
4. **Spine:** a short thick rod through the bundle, nose to root.

## Colour and light
Feathers `quill_2` with `quill_3` tips, bundle `quill_1` bands `quill_2`; `quill_glow` on the bundle seam and the streamer tips.

## Anchors
`laser` at the nose (0, 3.0, 0.2); `engine` at the root (0, -1.6, 0).

## Never
Boxes for cargo, symmetrical hard struts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.87 x 7.1 x 1.9 cells (across x along x height); lowest z -0.45, highest z 1.45.
- Triangles: 1196.
- Materials by surface area: `quill_3` 47%, `quill_2` 39%, `quill_glow` 8%, `quill_1` 6%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.66 x 0.65 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.45 up in steps of 0.21.
```
.....44.....
.555.44.555.
653444444356
635548745536
353379773353
...348743...
.....44.....
.....22.....
.....33.....
.....22.....
.....22.....
```
Paint map of what is seen from above:
```
.....a......
............
.aaaaccaaaa.
aa.aabbaa.aa
..aaaadaaa..
.....bb.....
.....cc.....
.....aa.....
.....aa.....
.....aa.....
.....dd.....
```
Key: `a` = `quill_3`, `b` = `quill_2`, `c` = `quill_1`, `d` = `quill_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.60, 0.30)
- `laser_0` at (0.00, 3.00, 0.30)

### Lit faces (the only glow)
- `quill_glow`: 20 faces, e.g. (0.0,0.1) (-0.8,0.0) (-0.8,0.0) (-0.3,0.0) (-0.3,0.0) (0.3,0.0) (0.3,0.0) (0.8,0.0) (0.8,0.0) (-0.0,-0.1) ...
<!-- measured:end -->
