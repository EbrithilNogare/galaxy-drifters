---
id: krett_carrier
name: Krett Carrier
family: aliens
code: art/aliens.py
---
## Job
A Krett carrier, hostile.

## Look
Krett carrier, 16 cells long: a long keel with racks of little arrowheads. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades.

## Never
Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9.24 x 16.5 x 1.5 cells (across x along x height); lowest z -0.5, highest z 1.
- Triangles: 892.
- Materials by surface area: `krett_1` 53%, `krett_2` 33%, `krett_3` 9%, `krett_glow` 5%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 1.32 x 1.37 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.50 up in steps of 0.17.
```
...6...
...6...
666.666
664.466
6.....6
663.366
6.4.4.6
663.366
544.445
664.466
5696965
44.6.44
```
Paint map of what is seen from above:
```
.......
.......
ab...ba
aa...ab
a.....a
ca.c.ac
b..a..b
aa...aa
bb...bb
ab...ba
aa...ab
b.....b
```
Key: `a` = `krett_2`, `b` = `krett_3`, `c` = `krett_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -7.50, 0.00)
- `laser_0` at (0.00, 7.00, 0.50)

### Lit faces (the only glow)
- `krett_glow`: 54 faces, e.g. (0.0,6.0) (-3.5,4.8) (3.5,4.8) (-3.4,4.3) (-3.3,4.3) (-3.3,4.3) (-3.3,4.3) (3.3,4.3) (3.3,4.3) (3.3,4.3) ...
<!-- measured:end -->
