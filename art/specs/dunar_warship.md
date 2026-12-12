---
id: dunar_warship
name: Dunar Warship
family: races
code: art/race_dunar.py
---
## Job
The storm dune: a great crescent with two horn spires that carry the guns, two rear crests behind the first.

## Look in one line
A huge crescent dune with its horns drawn out into two tall sand spires, three nested crests, heat-white lines along them.

## Size
About 12 cells long, 11 wide, 1.8 high. About 900 triangles.

## Layout
1. **Main dune:** a crescent 12 long, 11 wide, five terraces up to 1.4.
2. **Rear crests:** two smaller crescents (8 and 5 wide) nested in its lee, 1.0 and 0.8 high.
3. **Spires:** a tall hexagonal spike (radius 0.75 to 0.15, 3.2 high) on each horn tip, glowing at the top.

## Colour and light
Terraces `dunar_1` to `dunar_3`; `dunar_glow` on every crest line and the spire tops.

## Anchors
`laser` x2 at the spire tops; `engine` in the lee (0, -2.0, 0.5).

## Never
Human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11.85 x 12.42 x 3.2 cells (across x along x height); lowest z 0, highest z 3.2.
- Triangles: 864.
- Materials by surface area: `dunar_3` 37%, `dunar_2` 35%, `dunar_1` 27%, `dunar_glow` 1%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.08 x 1.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z 0.00 up in steps of 0.36.
```
.....3.....
..3.....3..
...........
.....4.....
034..5..430
...5.3.5...
..4355534..
..5556555..
4..565654.4
.2563.3652.
3355...5533
902.....209
```
Paint map of what is seen from above:
```
....c.c....
...........
...........
.c.......c.
....c.c....
....c.c....
cdc.cac.cdc
.d.cccccdd.
..ccdcdcc..
c.ccc.ccc.c
.ccc...ccc.
d.........d
```
Key: `a` = `dunar_2`, `c` = `dunar_1`, `d` = `dunar_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.50)
- `laser_0` at (-5.20, -6.10, 3.20)
- `laser_1` at (5.20, -6.10, 3.20)

### Lit faces (the only glow)
- `dunar_glow`: 128 faces, e.g. (0.0,1.8) (0.0,1.8) (-1.6,1.3) (1.6,1.3) (-1.5,1.2) (-1.5,1.2) (-1.5,1.2) (1.5,1.2) (1.5,1.2) (1.5,1.2) ...
<!-- measured:end -->
