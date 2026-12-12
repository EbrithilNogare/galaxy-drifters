---
id: merrow_boss
name: Merrow Boss
family: races
code: art/race_merrow.py
---
## Job
The Leviathan Ray: the great manta that leads the Merrow, a moving fortress with a hold, a hall for passengers and a battery of harpoons. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A huge double-ridged manta with armour plates down its back, three bulbs, two cargo sacs, six harpoon batteries across its shoulders and two barbed tails.

## Size
About 22 cells long (wingspan 22, body 15, tail 7), 3.0 high. About 3,800 triangles.

## Layout
1. **Wing:** diamond, nose (0, 8.4), tips (+-11, -1.0), rear corners (+-5.0, -7.5), notch (0, -6.0), two steps.
2. **Ridges:** two rounded spines at x +-0.8, y 6 to -4, with five armour plates (`merrow_3`) across them.
3. **Hold and hall:** two sacs (5 long, 3 wide) at x +-3.8, y -2.5; three bulbs (radius 0.9) at y 5.0, 2.8, 0.6.
4. **Weapon:** six harpoon batteries of 5 tubes, at (+-3, 4.5), (+-6.5, 3.0) and (+-9.5, 1.0), 1.6 long.
5. **Tails:** two rods at x +-1.2 from y -6 to -13, each with a barb blade.
6. **Edge glow:** along both leading edges.

## Colour and light
As the miner.

## Anchors
`laser` x6 at the batteries; `engine` x2 at the tail roots.

## Never
Lasers; human parts.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 22 x 22.6 x 3.36 cells (across x along x height); lowest z -0.6, highest z 2.76.
- Triangles: 1786.
- Materials by surface area: `merrow_1` 36%, `merrow_2` 31%, `merrow_3` 29%, `merrow_glow` 4%.
- Anchors: engine x2, laser x30.
### Top view (front = top row, one character = 1.83 x 1.88 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.60 up in steps of 0.37.
```
....3.33....
..3.3673.3..
333.3673.333
33...66...33
1..876778..1
3..974479..3
...874478...
...5.23.5...
...2....2...
............
............
.....22.....
```
Paint map of what is seen from above:
```
............
..c.acba.c..
ccac.cb.cacc
aa...cc...aa
...aacbaa...
...bbbabb...
..cbbccbbc..
....c..c....
............
.....aa.....
............
.....cb.....
```
Key: `a` = `merrow_1`, `b` = `merrow_2`, `c` = `merrow_3`.

### Anchors (x, y, z in cells)
- `engine_0` at (-1.20, -6.20, 0.10)
- `engine_1` at (1.20, -6.20, 0.10)
- `laser_0` at (-3.52, 6.55, 0.55)
- `laser_10` at (-7.02, 5.05, 0.55)
- `laser_11` at (-6.76, 5.05, 0.55)
- `laser_12` at (-6.50, 5.05, 0.55)
- `laser_13` at (-6.24, 5.05, 0.55)
- `laser_14` at (-5.98, 5.05, 0.55)
- `laser_15` at (5.98, 5.05, 0.55)
- `laser_16` at (6.24, 5.05, 0.55)
- `laser_17` at (6.50, 5.05, 0.55)
- `laser_18` at (6.76, 5.05, 0.55)
- `laser_19` at (7.02, 5.05, 0.55)
- `laser_1` at (-3.26, 6.55, 0.55)
- `laser_20` at (-10.02, 3.05, 0.55)
- `laser_21` at (-9.76, 3.05, 0.55)
- `laser_22` at (-9.50, 3.05, 0.55)
- `laser_23` at (-9.24, 3.05, 0.55)
- `laser_24` at (-8.98, 3.05, 0.55)
- `laser_25` at (8.98, 3.05, 0.55)
- `laser_26` at (9.24, 3.05, 0.55)
- `laser_27` at (9.50, 3.05, 0.55)
- `laser_28` at (9.76, 3.05, 0.55)
- `laser_29` at (10.02, 3.05, 0.55)
- `laser_2` at (-3.00, 6.55, 0.55)
- `laser_3` at (-2.74, 6.55, 0.55)
- `laser_4` at (-2.48, 6.55, 0.55)
- `laser_5` at (2.48, 6.55, 0.55)
- `laser_6` at (2.74, 6.55, 0.55)
- `laser_7` at (3.00, 6.55, 0.55)
- `laser_8` at (3.26, 6.55, 0.55)
- `laser_9` at (3.52, 6.55, 0.55)

### Lit faces (the only glow)
- `merrow_glow`: 213 faces, e.g. (0.0,8.2) (-3.5,6.1) (-3.3,6.1) (-3.0,6.1) (-2.7,6.1) (-2.5,6.1) (2.5,6.1) (2.7,6.1) (3.0,6.1) (3.3,6.1) ...
<!-- measured:end -->
