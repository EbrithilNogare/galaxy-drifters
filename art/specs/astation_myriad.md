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

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 145.2 x 145.19 x 6.45 cells (across x along x height); lowest z -1.95, highest z 4.5.
- Triangles: 8280.
- Materials by surface area: `myriad_1` 48%, `myriad_3` 27%, `myriad_2` 23%, `myriad_glow` 2%.
- Anchors: berth x8, dock x1, laser x40.
### Top view (front = top row, one character = 12.1 x 12.1 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -1.95 up in steps of 0.72.
```
..2544445...
.3444974544.
244455544443
597500044895
455300004554
44400..00444
44400..00444
545300004445
554430044445
24544444444.
.4445974444.
..25455453..
```
Paint map of what is seen from above:
```
...ccbbcc...
.bccbbcccba.
.cbccccbbcb.
ccccaddacccc
abcaddddacbb
bbbdd..ddbbb
bccdda.ddbbc
cccaddddabcc
cbcbaddabccb
.bbccbbbcbb.
.cccbbbccbc.
...bbbcbb...
```
Key: `a` = `myriad_1`, `b` = `myriad_2`, `c` = `myriad_3`, `d` = `myriad_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-13.78, 33.26, -1.35)
- `berth_1` at (13.78, 33.26, -1.35)
- `berth_2` at (-33.26, 13.78, -1.35)
- `berth_3` at (33.26, 13.78, -1.35)
- `berth_4` at (-33.26, -13.78, -1.35)
- `berth_5` at (33.26, -13.78, -1.35)
- `berth_6` at (-13.78, -33.26, -1.35)
- `berth_7` at (13.78, -33.26, -1.35)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (-29.54, 72.44, 1.50)
- `laser_10` at (-69.04, 32.94, 1.50)
- `laser_11` at (-68.24, 32.94, 1.50)
- `laser_12` at (-67.44, 32.94, 1.50)
- `laser_13` at (-66.64, 32.94, 1.50)
- `laser_14` at (-65.84, 32.94, 1.50)
- `laser_15` at (65.84, 32.94, 1.50)
- `laser_16` at (66.64, 32.94, 1.50)
- `laser_17` at (67.44, 32.94, 1.50)
- `laser_18` at (68.24, 32.94, 1.50)
- `laser_19` at (69.04, 32.94, 1.50)
- `laser_1` at (-28.74, 72.44, 1.50)
- `laser_20` at (-69.04, -22.94, 1.50)
- `laser_21` at (-68.24, -22.94, 1.50)
- `laser_22` at (-67.44, -22.94, 1.50)
- `laser_23` at (-66.64, -22.94, 1.50)
- `laser_24` at (-65.84, -22.94, 1.50)
- `laser_25` at (65.84, -22.94, 1.50)
- `laser_26` at (66.64, -22.94, 1.50)
- `laser_27` at (67.44, -22.94, 1.50)
- `laser_28` at (68.24, -22.94, 1.50)
- `laser_29` at (69.04, -22.94, 1.50)
- `laser_2` at (-27.94, 72.44, 1.50)
- `laser_30` at (-29.54, -62.44, 1.50)
- `laser_31` at (-28.74, -62.44, 1.50)
- `laser_32` at (-27.94, -62.44, 1.50)
- `laser_33` at (-27.14, -62.44, 1.50)
- `laser_34` at (-26.34, -62.44, 1.50)
- `laser_35` at (26.34, -62.44, 1.50)
- `laser_36` at (27.14, -62.44, 1.50)
- `laser_37` at (27.94, -62.44, 1.50)
- ... and 9 more

### Lit faces (the only glow)
- `myriad_glow`: 1024 faces, e.g. (-29.6,72.6) (-29.5,72.6) (-28.8,72.6) (-28.7,72.6) (-28.0,72.6) (-27.9,72.6) (-27.2,72.6) (-27.1,72.6) (-26.4,72.6) (-26.3,72.6) ...
<!-- measured:end -->
