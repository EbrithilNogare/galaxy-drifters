---
id: merrow_miner
name: Merrow Miner
family: races
code: art/race_merrow.py
---
## Job
The dredger: it sweeps rocks into its mouth with a toothed comb and keeps them in a belly pouch; a small bulb cabin carries the crew. Merrow weapon: the harpoon, a barbed spike on a glowing tether, fired from a bundle of launch tubes.

## Look in one line
A broad manta with a toothed comb along its leading edges, a big pouch bulging on its back, a glass-like cabin bulb at the head and a pair of small harpoon tubes at the shoulders for self-defence.

## Size
About 9 cells long (wingspan 9, body 6, tail 3), 1.4 high. About 1,300 triangles.

## Layout
1. **Wing:** diamond, nose (0, 3.0), tips (+-4.5, -0.2), rear corners (+-1.8, -2.3), notch (0, -1.8); under z -0.3 to 0, top 0 to 0.28.
2. **Comb:** on each leading edge five flat teeth (0.6 long, 0.25 wide) pointing forward and down, `merrow_3`, and a glowing grind line along the nose edge.
3. **Hold:** a pouch ellipsoid (3.2 long, 2.2 wide, 1.2 high) on the back behind the ridge, `merrow_2` with a glowing seam: about 40 % of the body.
4. **Cabin:** a faceted bulb of radius 0.6 on the ridge at y 1.6 with a glowing ring: room for a crew of four.
5. **Weapon:** two tube bundles of 3 harpoons at x +-1.0, y 0.4, each tube 1.2 long, harpoon heads (`merrow_3`) at the mouths with a glowing tether line.
6. **Tail:** a rod from the notch to y -4.8.

## Colour and light
Wing `merrow_1`/`merrow_2`, comb and harpoon heads `merrow_3`; `merrow_glow` on the grind line, the pouch seam, the cabin ring and the tethers.

## Anchors
`laser` x2 at the harpoon mouths; `engine` at the tail root (0, -1.9, 0).

## Never
Lasers or any beam; hard boxes for the hold.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 9 x 8.13 x 2.29 cells (across x along x height); lowest z -0.59, highest z 1.69.
- Triangles: 562.
- Materials by surface area: `merrow_1` 46%, `merrow_2` 35%, `merrow_glow` 10%, `merrow_3` 8%.
- Anchors: engine x1, laser x6.
### Top view (front = top row, one character = 0.75 x 0.74 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.59 up in steps of 0.25.
```
....1321....
..1.3553.1..
.1123663121.
12..3453..21
23..4784..32
....7497....
...347843...
...2.44.2...
............
............
.....22.....
```
Paint map of what is seen from above:
```
......d.....
.....cc.....
...bccccb...
....acca....
.....bb.....
..b..ca..b..
....bbbb....
.....aa.....
............
.....aa.....
............
```
Key: `a` = `merrow_1`, `b` = `merrow_2`, `c` = `merrow_3`, `d` = `merrow_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -1.90, 0.00)
- `laser_0` at (-1.26, 2.05, 0.30)
- `laser_1` at (-1.00, 2.05, 0.30)
- `laser_2` at (-0.74, 2.05, 0.30)
- `laser_3` at (0.74, 2.05, 0.30)
- `laser_4` at (1.00, 2.05, 0.30)
- `laser_5` at (1.26, 2.05, 0.30)

### Lit faces (the only glow)
- `merrow_glow`: 68 faces, e.g. (-0.5,3.0) (0.0,3.0) (0.0,3.0) (0.0,3.0) (0.0,3.0) (0.5,3.0) (0.0,2.8) (-1.3,1.6) (-1.0,1.6) (-0.7,1.6) ...
<!-- measured:end -->
