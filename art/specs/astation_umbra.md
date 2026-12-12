---
id: astation_umbra
name: Umbra Station
family: races
code: art/race_umbra.py
---
## Job
The Listening Hall: a ring of giant ear dishes round a flat dock, berths between them, echo sac fields, a horn foundry, chamber homes and sonic towers.

## Look in one line
A ring of twelve giant ear fans 150 cells across round a flat dock disc, eight berth pads, four fields of echo sacs, six inward-facing horns (the foundry), six chambers and six sonic horns on the rim.

## Size
150 cells across (drawn at 75), 6 cells high. About 6,000 triangles.

## Layout
1. **Ears:** twelve fans (radius 16, 70 degrees wide, eight ribs) at radius 22, each pointing outward, apex at the inner end, 0.2 thick at z -0.8.
2. **Dock:** a flat dark disc (radius 14) at z -1.0; glowing dashes; `dock` anchor in the centre.
3. **Berths:** eight pads (6 x 3.4) at radius 19 between the ear apexes, outlined with glowing dashes; `berth` anchors.
4. **Cargo:** four fields of 12 echo sacs (2.2 x 1.4) at radius 30 at 45, 135, 225, 315 degrees.
5. **Industry:** a foundry of six horns (3.5 long, radius 1.2) at radius 17.5, pointing inward at the dock, glowing rings.
6. **Habitat:** six chambers (faceted spheres radius 2.4, glowing bands) at radius 32.
7. **Defence:** six sonic horns (4 long, radius 1.1) on the rim.
8. **Left out on purpose:** an inside, walls.

## Colour and light
Fans `umbra_2`, ribs `umbra_3`, body parts `umbra_1`; `umbra_glow` on dock dashes, berth dashes, horn rings and chamber bands.

## Anchors
`dock` at (0, 0, -0.8); `berth` x8; `laser` x6.

## Never
A human station.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 160 x 151.9 x 8.1 cells (across x along x height); lowest z -2.25, highest z 5.85.
- Triangles: 8684.
- Materials by surface area: `umbra_2` 66%, `umbra_1` 20%, `umbra_3` 11%, `umbra_glow` 3%.
- Anchors: berth x8, dock x1, laser x6.
### Top view (front = top row, one character = 13.33 x 13.81 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.25 up in steps of 0.90.
```
..33189133..
..22.66.22..
163211112661
197133331691
1.010..010.1
3.13....31.3
1.010..010.1
197133331691
163211112661
..22.66.22..
..33189133..
```
Paint map of what is seen from above:
```
..caccacac..
.caaccccaac.
.aaaaddaaaa.
ccc.adda.ccc
cc.ad..da.cc
ac.a.b..a.ca
cc.ad..da.cc
ccc.adda.ccc
.aaaaddaaaa.
.caaccccaac.
..cacaccac..
```
Key: `a` = `umbra_2`, `b` = `umbra_1`, `c` = `umbra_3`, `d` = `umbra_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-14.54, 35.11, -1.35)
- `berth_1` at (14.54, 35.11, -1.35)
- `berth_2` at (-35.11, 14.54, -1.35)
- `berth_3` at (35.11, 14.54, -1.35)
- `berth_4` at (-35.11, -14.54, -1.35)
- `berth_5` at (35.11, -14.54, -1.35)
- `berth_6` at (-14.54, -35.11, -1.35)
- `berth_7` at (14.54, -35.11, -1.35)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (-40.00, 69.28, -0.30)
- `laser_1` at (40.00, 69.28, -0.30)
- `laser_2` at (-80.00, 0.00, -0.30)
- `laser_3` at (80.00, -0.00, -0.30)
- `laser_4` at (-40.00, -69.28, -0.30)
- `laser_5` at (40.00, -69.28, -0.30)

### Lit faces (the only glow)
- `umbra_glow`: 528 faces, e.g. (-38.0,68.1) (-38.0,68.1) (38.0,68.1) (38.0,68.1) (-38.6,67.8) (-38.6,67.8) (38.6,67.8) (38.6,67.8) (-39.1,67.6) (39.0,67.6) ...
<!-- measured:end -->
