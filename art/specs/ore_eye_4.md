---
id: ore_eye_4
name: The Held Eye 4
family: ores
code: art/ores.py
---
## Job
Voidglass (tier 4): somebody or something shaped it.

## Look
A smooth ball of black glass with a sky of its own (`ore_void`), held in a dark stone cup by six bent stone claws whose tips lean in over it; a ring of light where glass and stone meet (`vein`), small flames of it behind every claw, the claw tips hot (`vein_hot`). The rich size: most of everything.

## Never
Facets on the ball, claws that cover its top, light on the stone.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.91 x 4 x 2.27 cells (across x along x height); lowest z -0.51, highest z 1.76.
- Triangles: 728.
- Materials by surface area: `basalt` 59%, `ore_void` 21%, `vein` 20%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.33 x 0.33 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.51 up in steps of 0.25.
```
......434...
.434.3784...
.47835567.4.
..76668657.4
..2687778684
..477887863.
48698887753.
44767879672.
...569765874
...2764334.4
....487.....
.....44.....
```
Paint map of what is seen from above:
```
.......a....
..a...aa....
...ab.aab...
..aaaaccaa.a
..aacaccaaa.
..aaacbaca..
aaaccccaca..
..aacaccaa..
....aaacaa..
....aaaba.a.
.....aaa....
.....a......
```
Key: `a` = `basalt`, `b` = `vein`, `c` = `ore_void`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.76)

### Lit faces (the only glow)
- `ore_void`: 320 faces, e.g. (-0.1,1.1) (-0.1,1.1) (0.1,1.1) (0.1,1.1) (0.2,1.1) (0.2,1.1) (-0.4,1.0) (-0.4,1.0) (-0.3,1.0) (-0.3,1.0) ...
- `vein`: 60 faces, e.g. (0.4,1.3) (-0.3,1.2) (-0.3,1.2) (0.2,1.2) (0.2,1.2) (0.3,1.2) (0.4,1.2) (0.5,1.2) (0.4,1.1) (0.7,1.1) ...
- `vein_hot`: 6 faces, e.g. (0.3,0.7) (-0.4,0.6) (0.7,0.3) (-0.6,-0.1) (0.6,-0.4) (-0.1,-0.7)
<!-- measured:end -->
