---
id: cogit_scout
name: Cogit Scout
family: races
code: art/race_cogit.py
---
## Job
The smallest Cogit ship: two gears that drive each other.

## Look in one line
One big toothed wheel and a small one meshed with it at its side, hubs lit blue-cyan.

## Size
About 4 cells long, 3.4 wide, 0.4 high. About 450 triangles.

## Layout
1. **Big gear:** radius 1.3 (teeth to 1.45), 12 teeth, 0.25 thick, four spokes, a hub of radius 0.3.
2. **Small gear:** radius 0.7 (teeth to 0.82), 7 teeth, meshed at the big gear's front-right (centre 1.95 from the big one, at 45 degrees), two spokes.
3. **Hubs:** a glowing disc on each hub.

## Colour and light
Rims `cogit_2`, teeth `cogit_3`, spokes `cogit_1`; the only light is `cogit_glow` on the two hubs.

## Anchors
`laser` at the small gear's hub; `engine` at the big gear's rear (0, -1.5, 0.2).

## Never
Smooth curves and round hulls: everything has teeth.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 3.5 x 3.53 x 0.35 cells (across x along x height); lowest z 0, highest z 0.35.
- Triangles: 792.
- Materials by surface area: `cogit_2` 60%, `cogit_1` 23%, `cogit_3` 16%, `cogit_glow` 2%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.29 x 0.29 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.04.
```
.......6666.
.......66866
..6.66668986
..66666659.6
6666..666666
66......666.
66.599..66..
66.899..66..
66..85..6...
666....666..
..666666....
..666666....
```
Paint map of what is seen from above:
```
........aaa.
.......a...a
....a..a.bba
..aaaaaab..a
.aa.b..aaaaa
aa......a...
a.......aa..
a.b.b..baa..
.a......a...
.a..b..aa...
..aa..aa....
...aaa......
```
Key: `a` = `cogit_3`, `b` = `cogit_2`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.50, 0.20)
- `laser_0` at (1.40, 1.20, 0.30)

### Lit faces (the only glow)
- `cogit_glow`: 20 faces, e.g. (1.2,1.2) (1.3,1.2) (1.4,1.2) (1.4,1.2) (1.2,1.1) (1.3,1.1) (1.3,1.1) (1.4,1.1) (1.3,1.0) (1.4,1.0) ...
<!-- measured:end -->
