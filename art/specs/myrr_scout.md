---
id: myrr_scout
name: Myrr Scout
family: races
code: art/race_myrr.py
---
## Job
The smallest Myrr ship: a single mushroom that flies stalk first.

## Look in one line
A mushroom lying on its side: a domed cap in front, a stalk trailing behind, a green glow along the cap's rim.

## Size
About 4 cells long, 2.4 wide, 1.0 high. About 250 triangles.

## Layout
1. **Cap:** a dome of radius 1.2, 0.8 high, a lighter centre patch and three small round bumps on top.
2. **Rim:** a thin glowing ring at the cap's lower edge, so the cap seems to glow from underneath.
3. **Stalk:** a lathe from the cap's back (y -0.6) to y -2.0, radius 0.35 narrowing to 0.2, with two rings.

## Colour and light
Cap `myrr_2`, centre patch and bumps `myrr_3`, stalk `myrr_1` with `myrr_2` rings; `myrr_glow` on the rim only.

## Anchors
`laser` at the cap's front (0, 1.2, 0.4); `engine` at the stalk end (0, -2.0, 0.2).

## Never
Hard edges, windows.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 2.4 x 3.6 x 1.05 cells (across x along x height); lowest z -0.15, highest z 0.9.
- Triangles: 212.
- Materials by surface area: `myrr_2` 44%, `myrr_glow` 36%, `myrr_1` 12%, `myrr_3` 8%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.3 x 0.3 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.15 up in steps of 0.12.
```
....4...
.4..7.4.
..77.7..
4.799774
..59975.
..7777..
.4....4.
..3552..
..3652..
..3652..
...54...
...44...
```
Paint map of what is seen from above:
```
..a..a..
...aa...
a..cc..a
.ac.bca.
.ac..ca.
a..cc..a
...aa...
..a..a..
...aa...
...dd...
...aa...
........
```
Key: `a` = `myrr_2`, `b` = `myrr_glow`, `c` = `myrr_3`, `d` = `myrr_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.00, 0.20)
- `laser_0` at (0.00, 1.60, 0.40)

### Lit faces (the only glow)
- `myrr_glow`: 10 faces, e.g. (-0.4,1.4) (0.4,1.4) (-1.0,0.8) (1.0,0.8) (0.0,0.4) (0.0,0.4) (-1.0,-0.0) (1.0,-0.0) (-0.4,-0.6) (0.4,-0.6) ...
<!-- measured:end -->
