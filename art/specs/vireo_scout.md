---
id: vireo_scout
name: Vireo Scout
family: races
code: art/race_vireo.py
---
## Job
The smallest Vireo ship: one leaf on a stalk with a seed pod.

## Look in one line
A single lens-shaped leaf with a midrib and veins, a short stalk behind it and a glowing pink seed pod at the base.

## Size
About 4 cells long, 2.2 wide, 0.4 high. About 150 triangles.

## Layout
1. **Leaf:** a pointed lens 3.2 long and 2.2 wide at 40 % from the base, 0.06 thick, `vireo_2` with a `vireo_3` upper face.
2. **Midrib:** a ridge down the middle, 0.1 wide, 0.1 high; four veins each side at 40 degrees.
3. **Stalk:** a lathe 1.0 long behind the leaf; a pod (ovoid, 0.35 radius) at its end with a pink glow.

## Colour and light
Leaf `vireo_2`/`vireo_3`, stalk `vireo_1`; the only light is `vireo_glow` in the pod.

## Anchors
`laser` at the leaf tip (0, 1.8, 0.1); `engine` at the pod (0, -1.9, 0).

## Never
Hard edges.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.2 x 4.76 x 0.57 cells (across x along x height); lowest z -0.17, highest z 0.41.
- Triangles: 212.
- Materials by surface area: `vireo_2` 51%, `vireo_3` 33%, `vireo_1` 12%, `vireo_glow` 4%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.37 x 0.4 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.17 up in steps of 0.06.
```
..44..
.4..4.
4..4.4
4..4.4
3....3
.4.44.
3..4.3
.3543.
...3..
......
..97..
..98..
```
Paint map of what is seen from above:
```
......
..bb..
......
.b..b.
.babb.
..bb..
......
......
......
..cc..
..cc..
..cc..
```
Key: `a` = `vireo_3`, `b` = `vireo_2`, `c` = `vireo_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.90, 0.10)
- `laser_0` at (0.00, 2.70, 0.10)

### Lit faces (the only glow)
- `vireo_glow`: 8 faces, e.g. (0.0,-1.6) (-0.2,-1.7) (-0.2,-1.7) (-0.1,-1.7) (0.1,-1.7) (0.2,-1.7) (0.2,-1.7) (0.0,-1.8)
<!-- measured:end -->
