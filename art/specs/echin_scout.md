---
id: echin_scout
name: Echin Scout
family: races
code: art/race_echin.py
---
## Job
The smallest Echin ship: a spiked ball that rolls through the fight.

## Look in one line
A faceted armoured ball with eighteen spikes pointing every way, the longest ones at the front, tips lit cyan.

## Size
About 4 cells across, 4 high. About 600 triangles.

## Layout
1. **Core:** a faceted sphere of radius 1.0, plates alternating `echin_1` and `echin_2`.
2. **Spikes:** eighteen slim cones (base radius 0.1) spread evenly over the sphere, 1.0 long (front six 1.2), `echin_3`.
3. **Tips:** the front spike tips (those pointing within 53 degrees of forward) carry a small glowing bead.

## Colour and light
Core `echin_1`/`echin_2`, spikes `echin_3`; the only light is `echin_glow` on the front tips.

## Anchors
`laser` at the front spike (0, 2.2, 0); `engine` behind (0, -1.2, 0).

## Never
Flat plates, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.74 x 3.94 x 3.79 cells (across x along x height); lowest z 0.1, highest z 3.9.
- Triangles: 376.
- Materials by surface area: `echin_3` 46%, `echin_1` 26%, `echin_2` 25%, `echin_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.34 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.10 up in steps of 0.42.
```
...66..3...
..1........
..1.....7..
....4554...
4.8853650.4
..4466554..
..5526695..
6.456.254.2
...55645...
2..4545..66
....17.....
..5....3...
```
Paint map of what is seen from above:
```
...d...d...
...........
..d.a.a.d..
...a...a...
.a.abcb....
...c.cc..a.
...bc.bb...
.a.c.cbb.a.
.a..bbb.a..
.....a.....
...a.a.a...
...........
```
Key: `a` = `echin_3`, `b` = `echin_1`, `c` = `echin_2`, `d` = `echin_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.20, 2.00)
- `laser_0` at (0.00, 2.20, 2.00)

### Lit faces (the only glow)
- `echin_glow`: 80 faces, e.g. (-0.6,2.1) (-0.6,2.1) (-0.6,2.1) (-0.6,2.1) (-0.5,2.1) (-0.5,2.1) (-0.5,2.1) (-0.5,2.1) (0.6,2.1) (0.6,2.1) ...
<!-- measured:end -->
