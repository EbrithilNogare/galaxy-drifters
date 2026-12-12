---
id: fold_warship
name: Fold Warship
family: races
code: art/race_fold.py
---
## Job
The paper crane: a folded body with two pleated wings and a neck.

## Look in one line
A dart body with a folded neck and head in front, two big accordion wings of eight pleats swept back, creases lit white.

## Size
About 12 cells long, 12 wide, 1.4 high. About 450 triangles.

## Layout
1. **Body:** a dart 8 long and 1.6 wide, keel below.
2. **Neck and head:** two folded triangles rising from the nose to a pointed head at (0, 6.0, 0.8).
3. **Wings:** each an accordion of eight pleats from the root (x 0.8, y 1 to -3) out to the tip (x 6, y -2 to -5), the outer edge zigzagging 0.6 up and down.
4. **Guns:** a glowing prism on every second pleat tip.

## Colour and light
Planes `fold_1` to `fold_3` by orientation; `fold_glow` on the body crease, wing creases and gun prisms.

## Anchors
`laser` x4 at the gun prisms; `engine` at the tail (0, -4.2, 0.2).

## Never
Curves.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.08 x 11.11 x 1.6 cells (across x along x height); lowest z -0.4, highest z 1.2.
- Triangles: 254.
- Materials by surface area: `fold_2` 49%, `fold_3` 34%, `fold_glow` 14%, `fold_1` 2%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1.01 x 1.01 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.18.
```
.....66.....
.....22.....
.....77.....
.....37.....
.....44.....
.....44.....
.....44.....
0....44....0
9....44....9
9....55....9
9..........9
```
Paint map of what is seen from above:
```
............
.....c......
............
.....ab.....
............
......c.....
..ca....ac..
..ca.ab.ac..
c.ca....ac.c
c.ca....ac.c
c..........c
```
Key: `a` = `fold_2`, `b` = `fold_3`, `c` = `fold_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.20, 0.20)
- `laser_0` at (-5.90, -2.13, 1.05)
- `laser_1` at (-5.70, -2.99, 1.05)
- `laser_2` at (-5.50, -3.85, 1.05)
- `laser_3` at (-5.30, -4.71, 1.05)

### Lit faces (the only glow)
- `fold_glow`: 108 faces, e.g. (0.0,6.0) (-0.0,4.5) (-0.0,4.5) (0.0,4.5) (0.0,4.5) (0.0,4.0) (0.0,3.0) (-0.8,1.0) (0.8,1.0) (-0.0,0.0) ...
<!-- measured:end -->
