---
id: merrow_scout
name: Merrow Scout
family: races
code: art/race_merrow.py
---
## Job
The smallest Merrow ship: a pilot-sized manta that skims between rocks and calls the others by the glow on its wing edges.

## Look in one line
A small flat manta ray: a diamond wing with a low ridge down its back, two horn lobes at the nose and a thin whip tail.

## Size
About 4 cells long counting the tail (wingspan 4.4 cells, body 2.8, tail 1.4), 0.5 cell high. About 300 triangles.

## Layout
1. **Wing:** one flat diamond plate. Plan points (x, y): nose (0, 1.4), tips (+-2.2, -0.1), rear corners (+-0.9, -1.0), rear notch (0, -0.7). Two layers: an underside (z -0.16 to 0) and a top that is the same outline pulled in 0.25 (z 0 to 0.14).
2. **Ridge:** a rounded spine along the middle, from y 1.1 to -0.9, 0.2 cell radius at the middle, 0.32 high; the lightest hull colour.
3. **Horn lobes:** two small flat triangles that curl forward from the nose at x +-0.4, 0.7 long.
4. **Tail:** a thin tapering rod from the wing notch (y -0.8) back to y -2.2, radius 0.1 down to 0.02.
5. **Edge glow:** a thin glowing strip along each leading wing edge (the accent), 0.05 cell wide.

## Colour and light
Wing underside `merrow_1`, top `merrow_2`, ridge and horns `merrow_3`, the tail `merrow_1`. The only light is `merrow_glow` on the two leading edges and a spot at the tail root.

## Anchors
`laser` at the nose (0, 1.4, 0.1); `engine` at the tail root (0, -0.9, 0).

## Never
Round edges, a cockpit, windows, anything straight and boxy: a Merrow is soft in plan and flat in section.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.4 x 4.11 x 0.45 cells (across x along x height); lowest z -0.16, highest z 0.29.
- Triangles: 138.
- Materials by surface area: `merrow_1` 53%, `merrow_2` 27%, `merrow_3` 10%, `merrow_glow` 10%.
- Anchors: engine x1, laser x1.
### Top view (front = top row, one character = 0.37 x 0.37 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.16 up in steps of 0.05.
```
....4..4....
.....55.....
....3973....
............
............
335...5..533
...5.97.5...
...3.55.3...
............
............
.....34.....
```
Paint map of what is seen from above:
```
....b..d....
............
.....dd.....
...c....c...
.....dd.....
......a.....
..b.b..b.b..
.....dd.....
............
.....aa.....
............
```
Key: `a` = `merrow_1`, `b` = `merrow_2`, `c` = `merrow_glow`, `d` = `merrow_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -0.90, 0.00)
- `laser_0` at (0.00, 1.40, 0.10)

### Lit faces (the only glow)
- `merrow_glow`: 12 faces, e.g. (0.0,1.2) (-1.1,0.6) (-1.0,0.6) (-1.0,0.6) (1.0,0.6) (1.0,0.6) (1.1,0.6) (-0.9,0.5) (0.9,0.5) (-1.9,-0.1) ...
<!-- measured:end -->
