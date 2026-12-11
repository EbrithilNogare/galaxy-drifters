---
id: astation_krett
name: Krett Station
family: aliens
code: art/aliens.py
---
## Job
The station of one species: sell, buy, save, respawn.

## Look
The species' shape rule at station size (150 cells) with a dock in the middle: a spire field, triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 138.86 x 156 x 4.49 cells (across x along x height); lowest z -4.5, highest z -0.01.
- Triangles: 944.
- Materials by surface area: `krett_2` 52%, `krett_1` 32%, `krett_3` 16%.
- Anchors: dock x1.
### Top view (front = top row, one character = 12.62 x 13 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.50 up in steps of 0.50.
```
...49494...
....767....
4944.6.4494
966.888.679
46688.88664
44.8...8.44
4.78...87.4
96688488669
496..8..694
..44.6.44..
...49694...
.....4.....
```
Paint map of what is seen from above:
```
...........
....bbb....
.b..aab..b.
bbaa...babb
.bb.....ab.
.ba..a..bb.
.ba.....ba.
bba.....abb
.bbaa.bbab.
....abb....
....bab....
...........
```
Key: `a` = `krett_2`, `b` = `krett_3`.

### Anchors (x, y, z in cells)
- `dock_0` at (0.00, 0.00, -2.25)

### Lit faces (the only glow)
- `krett_glow`: 36 faces, e.g. (0.0,53.6) (-0.1,49.6) (-0.0,49.6) (-0.0,49.6) (0.1,49.6) (-0.0,45.6) (-46.4,26.8) (46.4,26.8) (-42.9,24.9) (42.9,24.9) ...
<!-- measured:end -->
