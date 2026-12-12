---
id: merrow_fighter
name: Merrow Fighter
family: races
code: art/race_merrow.py
---
## Job
The hunter: narrow and fast, it launches harpoons that stay tied to the target. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A slim delta manta with two harpoon bundles on the shoulders, a small cabin bulb, a low spine ridge that doubles as a hold, and a barbed tail.

## Size
About 8 cells long (wingspan 5.6, body 5, tail 3), 1.0 high. About 1,000 triangles.

## Layout
1. **Wing:** delta, nose (0, 3.2), tips (+-2.8, -0.8), rear corners (+-1.0, -2.3), notch (0, -1.6).
2. **Weapon:** two bundles of 4 harpoon tubes at x +-1.3, y 0.6, 1.5 long, heads and glowing tethers.
3. **Cabin:** a bulb of radius 0.45 at y 1.6 on the ridge, glowing ring: two crew.
4. **Hold:** a thin pouch (2.4 long, 0.9 wide) behind the cabin along the ridge, a glowing seam.
5. **Tail:** a rod to y -4.8 ending in a double barb.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the harpoon mouths; `engine` at the tail root.

## Never
Lasers; wide flat hulls (this one is narrow).

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.6 x 8.5 x 1.06 cells (across x along x height); lowest z -0.22, highest z 0.84.
- Triangles: 568.
- Materials by surface area: `merrow_1` 51%, `merrow_2` 31%, `merrow_glow` 9%, `merrow_3` 8%.
- Anchors: engine x1, laser x8.
### Top view (front = top row, one character = 0.7 x 0.71 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.22 up in steps of 0.12.
```
.443344.
.446644.
...79...
.447844.
...78...
3..78..3
..3553..
..1..1..
........
........
...12...
...22...
```
Paint map of what is seen from above:
```
........
.cccccc.
.adccda.
..bccb..
...bb...
...ba...
.b.bb.b.
........
........
...aa...
........
....c...
```
Key: `a` = `merrow_1`, `b` = `merrow_2`, `c` = `merrow_3`, `d` = `merrow_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.60, 0.00)
- `laser_0` at (-1.69, 2.55, 0.25)
- `laser_1` at (-1.43, 2.55, 0.25)
- `laser_2` at (-1.17, 2.55, 0.25)
- `laser_3` at (-0.91, 2.55, 0.25)
- `laser_4` at (0.91, 2.55, 0.25)
- `laser_5` at (1.17, 2.55, 0.25)
- `laser_6` at (1.43, 2.55, 0.25)
- `laser_7` at (1.69, 2.55, 0.25)

### Lit faces (the only glow)
- `merrow_glow`: 72 faces, e.g. (0.0,2.9) (-1.7,2.1) (-1.4,2.1) (-1.2,2.1) (-0.9,2.1) (0.9,2.1) (1.2,2.1) (1.4,2.1) (1.7,2.1) (-0.4,1.6) ...
<!-- measured:end -->
