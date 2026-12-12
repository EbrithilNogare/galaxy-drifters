---
id: merrow_warship
name: Merrow Warship
family: races
code: art/race_merrow.py
---
## Job
The fighting manta: a wide wing with barbs along the back edge that fire.

## Look in one line
A big manta ray with a double ridge, four swept barbs on the rear wing edge that carry the guns, and a long barbed whip tail.

## Size
About 12 cells long counting the tail (wingspan 11, body 8, tail 4), 1.4 high. About 1,600 triangles.

## Layout
1. **Wing:** diamond, plan nose (0, 4.0), tips (+-5.5, -0.5), rear corners (+-2.2, -3.2), notch (0, -2.4); the barbs start exactly on that rear edge. Underside z -0.4 to 0, top z 0 to 0.35 in two steps (a second, smaller plate on top, pulled in 0.5).
2. **Ridge:** two rounded spines side by side at x +-0.45, y 3.2 to -2.2, 0.45 radius (0.9 high), joined by a lower saddle.
3. **Horns:** two short head horns at x +-0.8 from the nose, 1.1 long.
4. **Barbs:** four thin swept blades on the rear edge at x +-1.4 and +-3.2, 2.0 long, pointing back, `merrow_3` with a glowing line along each; the gun of each sits at its root.
5. **Gill slits:** five dark slits on each side of the ridge, 0.5 long, 0.05 wide.
6. **Tail:** a rod from y -2.5 to -6.2, radius 0.28 to 0.04, ending in a long barb blade.
7. **Edge glow:** a strip along each leading edge and a ring at the tail root.

## Colour and light
Underside `merrow_1`, top steps `merrow_2` then `merrow_3`, barbs `merrow_3`; `merrow_glow` on the leading edges, the barb lines and the tail root.

## Anchors
`laser` x4 at the barb roots (x +-1.4 and +-3.2, on the rear wing edge); `engine` at the tail root (0, -2.7, 0).

## Never
Armour plates, turrets or any human part: the guns grow out of the barbs.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 11 x 12.21 x 1.28 cells (across x along x height); lowest z -0.4, highest z 0.88.
- Triangles: 424.
- Materials by surface area: `merrow_1` 36%, `merrow_2` 32%, `merrow_3` 28%, `merrow_glow` 5%.
- Anchors: engine x1, laser x4.
### Top view (front = top row, one character = 1 x 1.02 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.40 up in steps of 0.14.
```
....333....
....464....
....998....
....6.6....
....6.6....
56..998..65
..56.6.652.
...55555...
..5.5.5.5..
.3.3...3.3.
.....4.....
.....3.....
```
Paint map of what is seen from above:
```
....a.c....
....ccc....
....b.b....
..dab.bad..
....cac....
..c.bbb.c..
.a..aca..a.
..d..d..d..
.caadbdaac.
...........
...........
.....c.....
```
Key: `a` = `merrow_2`, `b` = `merrow_1`, `c` = `merrow_3`, `d` = `merrow_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -2.70, 0.00)
- `laser_0` at (-3.20, -2.08, 0.40)
- `laser_1` at (3.20, -2.08, 0.40)
- `laser_2` at (-1.40, -2.61, 0.40)
- `laser_3` at (1.40, -2.61, 0.40)

### Lit faces (the only glow)
- `merrow_glow`: 42 faces, e.g. (0.0,3.8) (-2.7,1.7) (-2.6,1.7) (-2.6,1.7) (2.6,1.7) (2.6,1.7) (2.7,1.7) (-2.5,1.6) (2.5,1.6) (-5.3,-0.5) ...
<!-- measured:end -->
