---
id: myriad_fighter
name: Myriad Fighter
family: races
code: art/race_myriad.py
---
## Job
The raider flock: a tight dart of sharp shards with a small hold and a nest for two. Myriad weapon: the shard volley, a cluster of loaded shards that leaves the rack together and flies as a swarm to the target.

## Look in one line
A tight dart of forty shards, a small packed hold under the tip, a two-shard nest at the heart and volley racks along both flanks.

## Size
About 8 cells long, 3.6 wide, 1.0 high. About 400 triangles.

## Layout
1. **Dart:** forty shards (0.8 long, 0.24 radius) inside a narrow dart (tip (0, 4), rear half-width 1.8 at y -4), at least 0.55 apart.
2. **Hold:** four cubes (0.6) in a row behind the nest.
3. **Nest:** a pod of radius 0.4 at y 0.5 ringed by four shards.
4. **Weapon:** two flank racks of four loaded volley shards (1.0 long, glowing tips) at x +-1.5, y 1 to -2.

## Colour and light
As the miner.

## Anchors
`laser` x8 at the volley shards; `engine` at the rear (0, -4.0, 0).

## Never
Lasers; a hull.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 4.06 x 8.66 x 1.58 cells (across x along x height); lowest z -0.72, highest z 0.86.
- Triangles: 520.
- Materials by surface area: `myriad_3` 43%, `myriad_1` 28%, `myriad_2` 24%, `myriad_glow` 5%.
- Anchors: engine x1, laser x8.
### Top view (front = top row, one character = 0.68 x 0.72 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.72 up in steps of 0.18.
```
...8..
.875..
..78..
.8775.
.4566.
.7665.
.8452.
76..76
847986
768676
877787
326638
```
Paint map of what is seen from above:
```
......
..aa..
..aa..
..ab..
..cbb.
.aaab.
.ab.b.
da..cd
abb.aa
abba.a
abbaaa
cbbaaa
```
Key: `a` = `myriad_3`, `b` = `myriad_2`, `c` = `myriad_1`, `d` = `myriad_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -4.00, 0.00)
- `laser_0` at (-1.50, -1.00, 0.30)
- `laser_1` at (1.50, -1.00, 0.30)
- `laser_2` at (-1.50, -1.45, 0.30)
- `laser_3` at (1.50, -1.45, 0.30)
- `laser_4` at (-1.50, -1.90, 0.30)
- `laser_5` at (1.50, -1.90, 0.30)
- `laser_6` at (-1.50, -2.35, 0.30)
- `laser_7` at (1.50, -2.35, 0.30)

### Lit faces (the only glow)
- `myriad_glow`: 168 faces, e.g. (0.0,0.6) (-0.3,0.5) (-0.3,0.5) (-0.1,0.5) (0.1,0.5) (0.3,0.5) (0.3,0.5) (-0.0,0.4) (-1.5,-0.9) (-1.5,-0.9) ...
<!-- measured:end -->
