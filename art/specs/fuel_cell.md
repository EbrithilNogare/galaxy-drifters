---
id: fuel_cell
name: Fuel Cell
family: loot
code: art/loot.py
---
## Job
The fuel cell a jump uses up: one is a step on the table of Missions, and its picture stands on the shelf of the Lab. It must read at the size of a coin as "a strong thing in a strong cage" (the user's pick of 2027-01-01, the caged star).

## Look
A ball of light, as a small star, held by six flat bent steel ribs on a heavy hexagonal foot, a worn orange clamp on each rib. The lid is an open hexagonal ring, so that the star also shows from above. The ball is the brightest thing of the model. In the game it is not plain blue: a shader draws hot plasma that slowly moves over it (material `core_glow`, only on this model).

## Never
A battery with a level, a bottle, a clean glass bulb.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 1.01 x 1.08 x 1.16 cells (across x along x height); lowest z 0, highest z 1.16.
- Triangles: 664.
- Materials by surface area: `metal_light` 29%, `core_glow` 18%, `metal_dark` 17%, `mod_power` 15%, `metal_mid` 14%, `metal_black` 5%, `light_blue` 2%.
- Anchors: none.
### Top view (front = top row, one character = 0.09 x 0.09 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.13.
```
....555....
....585....
5...59.4..5
58756965785
.799.66997.
...6676.64.
.46.6766...
.79966.997.
58756965785
5..4.95...5
....585....
....555....
```
Paint map of what is seen from above:
```
.....d.....
.....e.....
...a.e.a...
de.cfbfc.ed
..ebbbb.e..
.acbbbbbca.
..bbbabbb..
..e.bbbbe..
de.cfbfc.ed
...a.e.a...
.....e.....
.....d.....
```
Key: `a` = `metal_dark`, `b` = `core_glow`, `c` = `metal_mid`, `d` = `mod_power`, `e` = `metal_light`, `f` = `light_blue`.

### Lit faces (the only glow)
- `core_glow`: 114 faces, e.g. (-0.2,0.3) (-0.2,0.3) (-0.0,0.3) (-0.0,0.3) (-0.0,0.3) (-0.0,0.3) (0.1,0.3) (0.1,0.3) (-0.3,0.2) (-0.3,0.2) ...
- `light_blue`: 6 faces, e.g. (-0.1,0.2) (0.1,0.2) (-0.3,0.0) (0.3,0.0) (-0.1,-0.2) (0.1,-0.2)
<!-- measured:end -->
