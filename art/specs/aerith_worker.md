---
id: aerith_worker
name: Aerith Worker
family: races
code: art/race_aerith.py
---
## Job
The floating freighter: three envelopes bundled side by side, a cargo deck hung between them.

## Look in one line
Three long balloons side by side joined by net straps, a cargo deck hanging below and showing between the rear ends.

## Size
About 7 cells long, 4.6 wide, 1.8 high. About 700 triangles.

## Layout
1. **Envelopes:** three ellipsoids, 6 long and 1.6 wide, at x -1.5, 0, 1.5, the middle one 0.2 higher.
2. **Straps:** three bands round all three at y 2, 0 and -2, `aerith_1`.
3. **Deck:** a flat box 2.2 x 4 under them, visible beyond the rear, with a pink lamp at each corner.

## Colour and light
Envelopes `aerith_3`/`aerith_2`, straps and deck `aerith_1`; `aerith_glow` lamps.

## Anchors
`laser` at the front (0, 3.2, 0.4); `engine` at the rear deck (0, -3.6, -0.3).

## Never
Boxes for balloons.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.6 x 7 x 2.4 cells (across x along x height); lowest z -0.4, highest z 2.
- Triangles: 452.
- Materials by surface area: `aerith_2` 44%, `aerith_3` 35%, `aerith_1` 20%, `aerith_glow` 1%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.57 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.27.
```
.5.66.5.
67677676
........
78778787
........
78789787
..1..1..
78778787
5......5
67677676
.5.66.5.
..1..1..
```
Paint map of what is seen from above:
```
.b.bb.b.
....c...
.a.aa.a.
........
bb.bb.bb
....c...
aadaadaa
........
.b.ba.b.
.a.aa.a.
........
..d..d..
```
Key: `a` = `aerith_2`, `b` = `aerith_3`, `c` = `aerith_1`, `d` = `aerith_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.80, -0.30)
- `laser_0` at (0.00, 3.20, 1.00)

### Lit faces (the only glow)
- `aerith_glow`: 80 faces, e.g. (-1.1,-0.6) (-1.0,-0.6) (-1.0,-0.6) (-1.0,-0.6) (-1.0,-0.6) (-0.9,-0.6) (0.9,-0.6) (1.0,-0.6) (1.0,-0.6) (1.0,-0.6) ...
<!-- measured:end -->
