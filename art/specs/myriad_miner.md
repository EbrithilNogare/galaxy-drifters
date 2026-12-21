---
id: myriad_miner
name: Myriad Miner
family: races
code: art/race_myriad.py
---
## Job
The grinder swarm: shards that chew rock and hand it to a hold of packed shards; a nest shelters the crew. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A loose cloud of pyramid shards in a boat shape, a dense packed hold of dark cubes in the middle, a nest of shards round the crew pod, a rack of volley shards at the front.

## Size
About 9 cells long, 5 wide, 1.4 high. About 700 triangles.

## Layout
1. **Shards:** sixty pyramids (0.7 long, 0.21 radius), pointing forward, spread over a boat-shaped area 9 long and 5 wide, at least 0.6 apart.
2. **Hold:** a block of twelve small cubes (0.6) in a 3 x 4 grid in the middle, `myriad_1`, with a glowing seam: the packed ore.
3. **Crew nest:** a ring of eight tall shards (1.0 long) round a small faceted pod (radius 0.5) at y 2.5: where the crew sit.
4. **Grinders:** the front twelve shards are bigger (1.1 long) and `myriad_3`: they cut rock.
5. **Weapon:** a rack of two rows of three loaded volley shards (0.9 long, glowing tips) on each side at y 0.5, x +-2.2.

## Colour and light
Shards `myriad_1` to `myriad_3`, hold cubes `myriad_1`; the only light is `myriad_glow` on the volley tips, the hold seam and the crew pod.

## Anchors
`laser` x12 at the volley shards; `engine` at the rear (0, -4.3, 0).

## Never
Lasers; a solid hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 5.48 x 9.49 x 1.63 cells (across x along x height); lowest z -0.71, highest z 0.92.
- Triangles: 916.
- Materials by surface area: `myriad_3` 37%, `myriad_1` 35%, `myriad_2` 23%, `myriad_glow` 5%.
- Anchors: engine x1, laser x12.
### Top view (front = top row, one character = 0.78 x 0.79 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.71 up in steps of 0.18.
```
.73446.
.64587.
1767586
2955553
6655567
6655578
7775586
7885576
3763387
7763484
.56577.
.65778.
```
Paint map of what is seen from above:
```
....a..
.aaa.a.
.ababa.
aababa.
aa.b.aa
cabbbbb
aabbbaa
b.bbbdb
.bbaadb
.bbaaad
.bbbaa.
..bba..
```
Key: `a` = `myriad_3`, `b` = `myriad_2`, `c` = `myriad_glow`, `d` = `myriad_1`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.30, 0.00)
- `laser_0` at (-2.60, 1.50, 0.40)
- `laser_10` at (2.20, 0.40, 0.40)
- `laser_11` at (2.60, 0.40, 0.40)
- `laser_1` at (-2.20, 1.50, 0.40)
- `laser_2` at (-1.80, 1.50, 0.40)
- `laser_3` at (1.80, 1.50, 0.40)
- `laser_4` at (2.20, 1.50, 0.40)
- `laser_5` at (2.60, 1.50, 0.40)
- `laser_6` at (-2.60, 0.40, 0.40)
- `laser_7` at (-2.20, 0.40, 0.40)
- `laser_8` at (-1.80, 0.40, 0.40)
- `laser_9` at (1.80, 0.40, 0.40)

### Lit faces (the only glow)
- `myriad_glow`: 254 faces, e.g. (-0.4,2.5) (-0.3,2.5) (-0.1,2.5) (0.0,2.5) (0.0,2.5) (0.1,2.5) (0.3,2.5) (0.4,2.5) (-2.6,1.6) (-2.6,1.6) ...
<!-- measured:end -->
