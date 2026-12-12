---
id: myriad_transporter
name: Myriad Transporter
family: races
code: art/race_myriad.py
---
## Job
The freight cloud: shards in two long arms enclosing a packed cargo bay, a passenger nest, volley racks. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
Two long arms of shards (a U shape open at the back) around a bay of stacked cubes, a nest of tall shards for passengers at the front, racks on the shoulders.

## Size
About 15 cells long, 7 wide, 1.6 high. About 1,000 triangles.

## Layout
1. **Arms:** shards (0.8 long) in two bands 1.6 wide at x +-3.0, y 7 to -7, joined by a front band across y 6.5.
2. **Bay:** between the arms a block of thirty cubes (0.8) in 3 x 10, `myriad_1`, with two glowing seams.
3. **Passengers:** a nest of ten tall shards (1.3 long) in a ring round a pod (radius 0.7) at y 5.
4. **Weapon:** two racks of five volley shards at x +-3.0, y 6.5, glowing tips.

## Colour and light
As the miner.

## Anchors
`laser` x10 at the volley shards; `engine` at the rear (0, -7.2, 0).

## Never
Lasers.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 7.99 x 15.85 x 1.6 cells (across x along x height); lowest z -0.69, highest z 0.91.
- Triangles: 1452.
- Materials by surface area: `myriad_1` 60%, `myriad_2` 22%, `myriad_3` 15%, `myriad_glow` 4%.
- Anchors: engine x1, laser x10.
### Top view (front = top row, one character = 1.33 x 1.32 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.69 up in steps of 0.18.
```
764.66
875677
535677
5387.6
675557
6.5527
835557
365577
315588
495534
356556
77..58
```
Paint map of what is seen from above:
```
bb..bb
abbb.a
aaaacc
caba.b
bbaabb
b.aabb
abaaaa
aaaa.a
aaaaba
caaa.b
bbaabb
bb..bb
```
Key: `a` = `myriad_2`, `b` = `myriad_3`, `c` = `myriad_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -7.20, 0.00)
- `laser_0` at (-3.80, 8.40, 0.40)
- `laser_1` at (-3.40, 8.40, 0.40)
- `laser_2` at (-3.00, 8.40, 0.40)
- `laser_3` at (-2.60, 8.40, 0.40)
- `laser_4` at (-2.20, 8.40, 0.40)
- `laser_5` at (2.20, 8.40, 0.40)
- `laser_6` at (2.60, 8.40, 0.40)
- `laser_7` at (3.00, 8.40, 0.40)
- `laser_8` at (3.40, 8.40, 0.40)
- `laser_9` at (3.80, 8.40, 0.40)

### Lit faces (the only glow)
- `myriad_glow`: 214 faces, e.g. (-3.8,8.5) (-3.8,8.5) (-3.4,8.5) (-3.4,8.5) (-3.0,8.5) (-3.0,8.5) (-2.6,8.5) (-2.6,8.5) (-2.2,8.5) (-2.2,8.5) ...
<!-- measured:end -->
