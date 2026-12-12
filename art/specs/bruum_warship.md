---
id: bruum_warship
name: Bruum Warship
family: races
code: art/race_bruum.py
---
## Job
The war comb: nineteen cells, a queen cell raised in the middle, guns grown up from the front cells.

## Look in one line
A big honeycomb of 19 hexagonal cells in a hexagon, a tall queen cell in the middle, three barrel stacks rising from the front cells.

## Size
About 12 cells long, 11.5 wide, 2.4 high. About 2,200 triangles.

## Layout
1. **Comb:** one centre cell, six in the first ring, twelve in the second, all radius 1.25 flat-topped hexagons with centres 2.17 apart.
2. **Heights:** centre (queen) 1.6; first ring 0.9; second ring 0.5 for the rear half and 0.7 for the front.
3. **Guns:** the three front cells of the second ring each carry a barrel: a slim cone 1.4 high from the cell floor to above the rim, with a glowing tip.
4. **Honey:** every cell without a barrel has glowing honey; the queen cell is capped with a `bruum_3` dome (hexagonal lid) with a glow ring.

## Colour and light
Floors `bruum_1`, walls `bruum_2`, rims `bruum_3`; `bruum_glow` for honey, barrel tips and the dome ring.

## Anchors
`laser` x3 at the barrel tips; `engine` at the rear cell (0, -5.2, 0.2).

## Never
Windows, plates, any human part.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 10 x 10.83 x 1.8 cells (across x along x height); lowest z 0, highest z 1.8.
- Triangles: 1652.
- Materials by surface area: `bruum_2` 61%, `bruum_1` 21%, `bruum_glow` 10%, `bruum_3` 8%.
- Anchors: engine x1, laser x3.
### Top view (front = top row, one character = 0.91 x 0.9 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.20.
```
....363....
..3.383.3..
33384048333
3.4.4.4.4.3
33408080433
20409990402
.040494040.
22408080422
2.404.404.2
222.404.222
..2020202..
....202....
```
Paint map of what is seen from above:
```
....bbb....
..bbbabbb..
.bbabbbabb.
babbbabbbab
bbbabbbabbb
babbbabbbab
b.bbbcbbb.b
bbbabbbabbb
babbbabbbab
.bbabbbabb.
..bbbabbb..
....bbb....
```
Key: `a` = `bruum_2`, `b` = `bruum_3`, `c` = `bruum_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -5.20, 0.20)
- `laser_0` at (0.00, 4.33, 1.60)
- `laser_1` at (-1.88, 3.25, 1.60)
- `laser_2` at (1.88, 3.25, 1.60)

### Lit faces (the only glow)
- `bruum_glow`: 147 faces, e.g. (0.0,4.3) (-1.9,3.2) (1.9,3.2) (-3.8,2.7) (0.0,2.7) (3.8,2.7) (-4.3,2.5) (-3.2,2.5) (-0.5,2.5) (0.5,2.5) ...
<!-- measured:end -->
