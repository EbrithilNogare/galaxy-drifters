---
id: astation_myriad
name: Myriad Station
family: races
code: art/race_myriad.py
---
## Job
The hive-flock harbour: a great hollow of shards with a clear landing floor, berths in the shard walls, a cargo bank, grinders and a nest for living. Every Myriad ship parks inside.

## Look in one line
A huge shell of shards 150 cells across, round like a dome seen from above, a clear dark landing floor in the middle, eight berth hollows in the wall, a cargo bank of cubes, a grinder mill, a nest ring, volley racks on the rim.

## Size
150 cells across (drawn at 75), 6 cells high. About 6,000 triangles.

## Layout
1. **Shell:** about 1,200 shards (1.6 long, 0.5 radius) on a ring band between radius 22 and 36 (ten rings), pointing outward and forward; none inside radius 20.
2. **Dock:** a flat dark disc (radius 12, z -1.0) in the middle; a ring of glowing dashes round it; `dock` anchor at its centre.
3. **Berths:** eight dark pads (6 x 3.6) at radius 18 round the dock, each outlined with four glowing dashes; `berth` anchors.
4. **Cargo bank:** a block of 48 cubes (1.4) in a 6 x 8 grid at the rear (y -22 to -28), `myriad_1`.
5. **Industry:** three grinder mills: a ring of six big shards (4 long) round a hub (radius 1.5) at (-12, 24), (0, 27), (12, 24).
6. **Habitat:** four nests (a pod of radius 2 ringed by eight tall shards) at radius 28 on the sides.
7. **Defence:** eight volley racks (five shards, 2.5 long) on the shell rim.
8. **Left out on purpose:** an inside, anything inside radius 20.

## Colour and light
Shards `myriad_1` to `myriad_3`, cubes `myriad_1`; `myriad_glow` on the dock dashes, berth dashes and rack tips only.

## Anchors
`dock` at (0, 0, -0.8); `berth` x8; `laser` x40.

## Never
A human station.
