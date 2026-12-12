---
id: fold_worker
name: Fold Worker
family: races
code: art/race_fold.py
---
## Job
The paper barge: a folded boat with an accordion bellows for cargo.

## Look in one line
A boat-shaped fold with a pleated accordion hold on its deck, creases lit.

## Size
About 7 cells long, 3.2 wide, 1.4 high. About 220 triangles.

## Layout
1. **Hull:** the dart folded wider: two planes from the stem (0, 3.5, 0.3) and the stern (0, -3.5, 0.3) down to a keel line at z -0.2, edges at (+-1.6, -3.5, 0.7).
2. **Bellows:** an accordion of eight pleats along y -2.4 to 2.2, 1.6 wide, alternately 0.9 and 0.5 high, on the deck.
3. **Crease lights:** glowing bars along the keel crease and on every second bellows crease.

## Colour and light
Hull `fold_2`/`fold_3`, bellows `fold_3`, keel `fold_1`; `fold_glow` on creases.

## Anchors
`laser` at the stem; `engine` at the stern.

## Never
Curves.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.2 x 7 x 1.7 cells (across x along x height); lowest z -0.2, highest z 1.5.
- Triangles: 109.
- Materials by surface area: `fold_2` 50%, `fold_3` 33%, `fold_glow` 9%, `fold_1` 8%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.64 x 0.58 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.20 up in steps of 0.19.
```
..2..
.....
.707.
.9.9.
.7.7.
.9.9.
.7.7.
.9.9.
.7.7.
.9.9.
.....
4.2.4
```
Paint map of what is seen from above:
```
.....
.....
..a..
..b..
..b..
..a..
..b..
.aab.
..b..
..a..
.....
.....
```
Key: `a` = `fold_2`, `b` = `fold_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -3.50, 0.30)
- `laser_0` at (0.00, 3.50, 0.35)

### Lit faces (the only glow)
- `fold_glow`: 30 faces, e.g. (0.0,3.5) (-0.8,2.2) (0.0,2.2) (0.0,2.2) (0.0,2.2) (0.0,2.2) (0.8,2.2) (0.0,1.0) (-0.8,0.9) (0.0,0.9) ...
<!-- measured:end -->
