---
id: torin_scout
name: Torin Scout
family: races
code: art/race_torin.py
---
## Job
The smallest Torin ship: one magnetic hoop with a bright core.

## Look in one line
A single hoop round a short rod, a glowing bead at the middle and at both ends of the rod.

## Size
About 4 cells across, 0.6 high. About 350 triangles.

## Layout
1. **Hoop:** a flat ring of radius 1.7, tube radius 0.12, built of 18 straight segments.
2. **Rod:** along the ship, from y -1.9 to 1.9, radius 0.1, ending in small cones.
3. **Core:** a faceted sphere of radius 0.4 in the middle on the rod, `torin_3`, with a glowing equator.

## Colour and light
Hoop and rod `torin_2`, core `torin_3`, brackets `torin_1`; the only light is `torin_glow` at the core and the rod ends.

## Anchors
`laser` at the front rod end (0, 1.9, 0.1); `engine` at the rear rod end (0, -1.9, 0.1).

## Never
Plates, windows: it is a field held in metal.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.61 x 4.5 x 0.82 cells (across x along x height); lowest z -0.31, highest z 0.51.
- Triangles: 468.
- Materials by surface area: `torin_2` 71%, `torin_1` 12%, `torin_3` 9%, `torin_glow` 8%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.36 x 0.38 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.31 up in steps of 0.09.
```
....55....
..4.55.4..
.55....55.
.5......5.
5....4...5
5..4894..5
5..4894..5
5....4...5
.5......5.
.55....55.
..5.55.5..
....56....
```
Paint map of what is seen from above:
```
.....c....
...a.aa...
.aa....aa.
aa......aa
..........
a.b.ba.b.a
a...bb...a
..........
aa......aa
.aa....aa.
...a.aa...
....cc....
```
Key: `a` = `torin_2`, `b` = `torin_1`, `c` = `torin_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.90, 0.10)
- `laser_0` at (0.00, 1.90, 0.10)

### Lit faces (the only glow)
- `torin_glow`: 12 faces, e.g. (-0.0,2.2) (0.0,0.1) (-0.4,0.0) (-0.4,0.0) (-0.1,0.0) (-0.1,0.0) (0.1,0.0) (0.1,0.0) (0.4,0.0) (0.4,0.0) ...
<!-- measured:end -->
