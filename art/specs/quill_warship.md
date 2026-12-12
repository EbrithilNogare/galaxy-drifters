---
id: quill_warship
name: Quill Warship
family: races
code: art/race_quill.py
---
## Job
The fighting wing: five great feathers fanned forward like a raptor spreading its claws, a gun in every tip.

## Look in one line
A short body with five large feathers fanned forward and two long streamers behind, the guns glowing at the feather tips.

## Size
About 12 cells long, 12 wide, 0.8 high. About 2,000 triangles.

## Layout
1. **Body:** a narrow arrowhead core 4 long, 1.6 wide (`quill_1`, a `quill_3` top ridge) with a hooked beak nose.
2. **Fan:** five feathers 6.5 to 8 long, 1.7 wide, rooted at the body's shoulders and spread forward at -70, -35, 0, 35 and 70 degrees from the nose axis, the outer ones swept back, each slightly higher than the one before it so the vanes overlap (z steps 0.05).
3. **Streamers:** two long thin feathers (6 long) back from the tail at +-12 degrees.
4. **Guns:** a `quill_glow` bead at every fan tip.

## Colour and light
Vanes `quill_2` with `quill_3` barb tips, body `quill_1` and `quill_3`; `quill_glow` on the tips and the engine root.

## Anchors
`laser` x5 at the fan tips; `engine` at the tail root (0, -2.2, 0).

## Never
Human turrets: the guns grow out of the feather tips.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 13.28 x 15.42 x 0.62 cells (across x along x height); lowest z 0, highest z 0.62.
- Triangles: 1008.
- Materials by surface area: `quill_3` 55%, `quill_2` 38%, `quill_1` 6%, `quill_glow` 1%.
- Anchors: engine x1, laser x5.
### Top view (front = top row, one character = 1.33 x 1.29 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.07.
```
....55....
.41.22.36.
.11.55.33.
..442255..
4011253336
.30199336.
..003533..
....99....
....11....
....11....
...1221...
...2..2...
```
Paint map of what is seen from above:
```
.....b....
.b..a...b.
..a....a..
....a.....
ba.aa.a.ab
..aa.aaa..
.....a....
..........
....aa....
....aa....
..........
....aa....
```
Key: `a` = `quill_3`, `b` = `quill_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.20, 0.00)
- `laser_0` at (0.00, 8.60, 0.20)
- `laser_1` at (-4.29, 6.70, 0.20)
- `laser_2` at (4.29, 6.70, 0.20)
- `laser_3` at (-6.52, 3.23, 0.20)
- `laser_4` at (6.52, 3.23, 0.20)

### Lit faces (the only glow)
- `quill_glow`: 30 faces, e.g. (-0.1,8.7) (0.1,8.7) (0.0,8.6) (0.0,8.6) (-0.1,8.5) (0.1,8.5) (-4.3,6.8) (-4.2,6.8) (4.2,6.8) (4.3,6.8) ...
<!-- measured:end -->
