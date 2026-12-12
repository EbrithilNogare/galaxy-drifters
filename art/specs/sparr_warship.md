---
id: sparr_warship
name: Sparr Warship
family: races
code: art/race_sparr.py
---
## Job
The lattice fortress: a main truss, two forward arms with gun pods, a glowing reactor pod.

## Look in one line
A long main truss with two swept-forward arm trusses, a big reactor pod in the middle and a gun pod at each arm tip.

## Size
About 12 cells long, 10 wide, 2.4 high. About 1,800 triangles.

## Layout
1. **Main truss:** seven triangular frames of radius 1.1, y 5.4 to -5.4, 1.8 apart.
2. **Arms:** two trusses of four frames of radius 0.6 leaving the truss at y 0, angled 40 degrees forward and out, 1.6 between frames.
3. **Reactor:** a faceted ellipsoid (radius 1.2) in the middle of the main truss, with a glowing band.
4. **Gun pods:** an ellipsoid (0.6 x 1.0) at each arm tip, glowing front.

## Colour and light
As the scout; `sparr_glow` on the reactor band and the gun pods.

## Anchors
`laser` x2 at the gun pods; `engine` at the main truss end (0, -5.4, 0.3).

## Never
Plates.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 12.77 x 11.89 x 2.41 cells (across x along x height); lowest z 0.2, highest z 2.61.
- Triangles: 2562.
- Materials by surface area: `sparr_2` 67%, `sparr_1` 19%, `sparr_glow` 11%, `sparr_3` 3%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.06 x 1.08 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.20 up in steps of 0.27.
```
65...89...56
67...88...76
.67..89..76.
..67....76..
...768967...
....4896....
....4884....
.....89.....
............
.....89.....
.....89.....
```
Paint map of what is seen from above:
```
b....da....b
baa..aa..aab
.ca..ca..ac.
..aa.aa.aa..
...aacbaa...
....abba....
.....bb.....
.....ca.....
.....aa.....
.....ca.....
.....aa.....
```
Key: `a` = `sparr_2`, `b` = `sparr_1`, `c` = `sparr_3`, `d` = `sparr_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.40, 1.40)
- `laser_0` at (-5.81, 6.30, 1.40)
- `laser_1` at (5.81, 6.30, 1.40)

### Lit faces (the only glow)
- `sparr_glow`: 340 faces, e.g. (-6.0,6.3) (-6.0,6.3) (-5.8,6.3) (-5.8,6.3) (-5.6,6.3) (-5.6,6.3) (5.6,6.3) (5.6,6.3) (5.8,6.3) (5.8,6.3) ...
<!-- measured:end -->
