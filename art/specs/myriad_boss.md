---
id: myriad_boss
name: Myriad Boss
family: races
code: art/race_myriad.py
---
## Job
The Mind: a vast flock that is one ship, with a bay, a hall and rank on rank of volley shards. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A huge chevron flock of two hundred shards, a deep hold of cubes down its spine, a hall of tall shards at the front and twelve volley racks along both arms.

## Size
About 22 cells long, 16 wide, 2.4 high. About 1,500 triangles.

## Layout
1. **Chevron:** two hundred shards (0.9 long, 0.26 radius) in two arms from the tip (0, 11) back to (+-8, -10), each 3 wide, plus a spine band 2 wide.
2. **Hold:** the spine band carries forty cubes (0.8) in 4 x 10 behind y 4, `myriad_1`, with glowing seams.
3. **Hall:** a ring of twelve tall shards (1.6 long) round a pod (radius 1.0) at y 6.
4. **Weapon:** twelve racks of four volley shards (1.2 long) spaced along the arms, glowing tips.

## Colour and light
As the miner.

## Anchors
`laser` x48 (twelve racks of four); `engine` at the rear (0, -10.0, 0).

## Never
Lasers; any solid hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 17 x 21.93 x 2.04 cells (across x along x height); lowest z -0.74, highest z 1.3.
- Triangles: 3100.
- Materials by surface area: `myriad_1` 51%, `myriad_3` 23%, `myriad_2` 22%, `myriad_glow` 4%.
- Anchors: engine x1, laser x48.
### Top view (front = top row, one character = 1.89 x 1.83 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.74 up in steps of 0.23.
```
...445...
..5566...
..66955..
.5666665.
.5567565.
555665555
565665565
565665465
655665555
74.565.46
62.565.47
6..53...6
```
Paint map of what is seen from above:
```
...aaa...
..bbab...
..bbbbb..
.daabbbd.
.bcaaabb.
bbbaaaab.
dbbaaaaad
baaaaaccb
bc.aaabbb
bb.aaa.bb
ab.aaa.aa
a..bb...a
```
Key: `a` = `myriad_2`, `b` = `myriad_3`, `c` = `myriad_1`, `d` = `myriad_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -10.00, 0.00)
- `laser_0` at (-2.80, 9.20, 0.50)
- `laser_10` at (-3.30, 6.70, 0.50)
- `laser_11` at (-2.90, 6.70, 0.50)
- `laser_12` at (2.90, 6.70, 0.50)
- `laser_13` at (3.30, 6.70, 0.50)
- `laser_14` at (3.70, 6.70, 0.50)
- `laser_15` at (4.10, 6.70, 0.50)
- `laser_16` at (-5.40, 4.20, 0.50)
- `laser_17` at (-5.00, 4.20, 0.50)
- `laser_18` at (-4.60, 4.20, 0.50)
- `laser_19` at (-4.20, 4.20, 0.50)
- `laser_1` at (-2.40, 9.20, 0.50)
- `laser_20` at (4.20, 4.20, 0.50)
- `laser_21` at (4.60, 4.20, 0.50)
- `laser_22` at (5.00, 4.20, 0.50)
- `laser_23` at (5.40, 4.20, 0.50)
- `laser_24` at (-6.70, 1.70, 0.50)
- `laser_25` at (-6.30, 1.70, 0.50)
- `laser_26` at (-5.90, 1.70, 0.50)
- `laser_27` at (-5.50, 1.70, 0.50)
- `laser_28` at (5.50, 1.70, 0.50)
- `laser_29` at (5.90, 1.70, 0.50)
- `laser_2` at (-2.00, 9.20, 0.50)
- `laser_30` at (6.30, 1.70, 0.50)
- `laser_31` at (6.70, 1.70, 0.50)
- `laser_32` at (-7.60, -0.80, 0.50)
- `laser_33` at (-7.20, -0.80, 0.50)
- `laser_34` at (-6.80, -0.80, 0.50)
- `laser_35` at (-6.40, -0.80, 0.50)
- `laser_36` at (6.40, -0.80, 0.50)
- `laser_37` at (6.80, -0.80, 0.50)
- `laser_38` at (7.20, -0.80, 0.50)
- `laser_39` at (7.60, -0.80, 0.50)
- `laser_3` at (-1.60, 9.20, 0.50)
- `laser_40` at (-8.00, -3.30, 0.50)
- `laser_41` at (-7.60, -3.30, 0.50)
- `laser_42` at (-7.20, -3.30, 0.50)
- `laser_43` at (-6.80, -3.30, 0.50)
- `laser_44` at (6.80, -3.30, 0.50)
- ... and 9 more

### Lit faces (the only glow)
- `myriad_glow`: 974 faces, e.g. (-2.8,9.3) (-2.8,9.3) (-2.4,9.3) (-2.4,9.3) (-2.0,9.3) (-2.0,9.3) (-1.6,9.3) (-1.6,9.3) (1.6,9.3) (1.6,9.3) ...
<!-- measured:end -->
