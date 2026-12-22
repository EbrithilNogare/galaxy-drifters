---
id: ore_burst_3
name: Held Together by Light 3
family: ores
code: art/ores.py
---
## Job
Nexium (tier 5): a rock that should have flown apart long ago.

## Look
A ball of green light (`ore_core`) and round it the shells of a broken stone (`basalt`), evenly spread, none touching, their inner faces lit (`vein`); the light shows through every gap. The middle size.

## Never
Shells that touch, a core seen whole, shells below that nobody sees.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3 x 2.78 x 2.06 cells (across x along x height); lowest z -0.69, highest z 1.37.
- Triangles: 300.
- Materials by surface area: `basalt` 44%, `ore_core` 38%, `vein` 18%.
- Anchors: pickup x1.
### Top view (front = top row, one character = 0.25 x 0.25 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.69 up in steps of 0.23.
```
..55465655..
..626675723.
.55735.76543
2386777857..
4.5.8.9686.6
37.87.7.6765
466560687664
.66635.77345
..56.46.764.
....5.6560..
....46.5.3..
```
Paint map of what is seen from above:
```
...a..a.....
...a..aaaaa.
..a...bb..a.
...abbaba...
.aabab.bba..
aa..bbaab.aa
..ab.b.b..aa
.aaab.bbaaca
......aaaca.
....aaa.aa..
......a.....
```
Key: `a` = `basalt`, `b` = `ore_core`, `c` = `vein`.

### Anchors (x, y, z in cells)
- `pickup_0` at (0.00, 0.00, 1.37)

### Lit faces (the only glow)
- `ore_core`: 80 faces, e.g. (-0.2,0.9) (-0.2,0.9) (0.1,0.9) (0.1,0.9) (0.3,0.9) (0.3,0.9) (-0.4,0.7) (-0.4,0.7) (-0.3,0.7) (0.0,0.7) ...
- `vein`: 55 faces, e.g. (-0.5,1.1) (0.3,1.1) (-0.4,1.0) (0.1,1.0) (0.5,1.0) (0.8,1.0) (-0.7,0.9) (0.2,0.9) (0.9,0.9) (0.9,0.9) ...
<!-- measured:end -->
