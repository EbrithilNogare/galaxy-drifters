---
id: sparr_scout
name: Sparr Scout
family: races
code: art/race_sparr.py
---
## Job
The smallest Sparr ship: a three-ring tube of struts with one pod.

## Look in one line
A short truss tube of three triangle frames joined by struts, a pod at the rear node, yellow node lights.

## Size
About 4 cells long, 1.2 wide, 1.0 high. About 400 triangles.

## Layout
1. **Frames:** three triangles of radius 0.55 at y 1.8, 0 and -1.8, the point up, struts 0.07 radius.
2. **Braces:** each frame joined to the next by three edge struts and three diagonals.
3. **Pod:** a faceted ellipsoid (0.5 x 0.9) slung under the rear frame.
4. **Node lights:** a glowing bead on every node of the front and the rear frames.

## Colour and light
Struts `sparr_2`, nodes `sparr_3`, pod `sparr_1`; the only light is `sparr_glow` on the nodes.

## Anchors
`laser` at the front frame (0, 1.8, 0.4); `engine` at the pod (0, -1.8, 0.1).

## Never
Walls and plates: a Sparr ship is all open frame.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.16 x 4.59 x 1.78 cells (across x along x height); lowest z -0.5, highest z 1.28.
- Triangles: 311.
- Materials by surface area: `sparr_2` 66%, `sparr_1` 29%, `sparr_glow` 4%, `sparr_3` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.39 x 0.38 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.20.
```
494
...
...
...
494
484
...
232
443
494
443
232
```
Paint map of what is seen from above:
```
.a.
...
aaa
...
.a.
...
...
aaa
bbb
bbb
bbb
.bb
```
Key: `a` = `sparr_2`, `b` = `sparr_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.80, 0.10)
- `laser_0` at (0.00, 1.80, 1.00)

### Lit faces (the only glow)
- `sparr_glow`: 36 faces, e.g. (-0.5,1.8) (-0.5,1.8) (-0.5,1.8) (-0.5,1.8) (-0.4,1.8) (-0.4,1.8) (-0.0,1.8) (-0.0,1.8) (-0.0,1.8) (-0.0,1.8) ...
<!-- measured:end -->
