---
id: astation_torin
name: Torin Station
family: races
code: art/race_torin.py
---
## Job
The Gate Ring: nested hoops round a flat landing disc on a spindle; berths in magnet cradles, cargo spheres in hoops, a collider ring, field-bottle homes and coil towers.

## Look in one line
Three huge concentric hoops 150 cells across round a flat dock disc, eight magnet-cradle berths, six cargo spheres held in hoops, an accelerator ring with glowing segments, six habitat spheres and six coil guns on the outer hoop.

## Size
150 cells across (drawn at 75), 8 cells high. About 9,000 triangles.

## Layout
1. **Hoops:** three, radius 36, 28 and 20 (tube 0.5, 48, 40 and 32 segments), the outer tilted 0, the middle 8 and the inner -8 degrees about the long axis.
2. **Dock:** a flat dark disc (radius 13) at z -1.0, glowing dashes round it, `dock` anchor in the centre; four spokes (struts) from the disc to the inner hoop.
3. **Berths:** eight cradles at radius 20: each a flat pad (6 x 3.5) with two arcs of coil (half hoops of radius 2.4) over it, glowing; `berth` anchors.
4. **Cargo:** six spheres (radius 2.2) each in a hoop (radius 3.4), at radius 28.
5. **Industry:** a collider: sixteen glowing segment boxes (3 x 1.2) on a ring of radius 24 between the inner and middle hoop.
6. **Habitat:** six spheres (radius 2.4, glowing band) at radius 32.
7. **Defence:** six coil guns on the outer hoop.
8. **Left out on purpose:** walls, an inside.

## Colour and light
Hoops `torin_2`, spheres `torin_1`/`torin_3`; `torin_glow` on dock dashes, berth coils, collider segments and sphere bands.

## Anchors
`dock` at (0, 0, -0.8); `berth` x8; `laser` x6.

## Never
A human station.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 165 x 145.97 x 13.03 cells (across x along x height); lowest z -4.26, highest z 8.76.
- Triangles: 9332.
- Materials by surface area: `torin_2` 43%, `torin_1` 43%, `torin_3` 7%, `torin_glow` 7%.
- Anchors: berth x8, dock x1, laser x6.
### Top view (front = top row, one character = 13.75 x 13.27 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.26 up in steps of 1.45.
```
..45567554..
..58655665..
.6676555786.
.7676114587.
54572..25884
56671..12894
54572..25884
.7676114587.
.6676555786.
..48655664..
..44467444..
```
Paint map of what is seen from above:
```
...bbbbbb...
..bbbbbbbb..
.bbbabbabbb.
.bbbbddbbbb.
bbbad..dabbb
bbbbd.adbbbb
bbbad..dabbb
.bbbbddbbbb.
.bbbabbabbb.
..bbbbbbbb..
...bbbbbb...
```
Key: `a` = `torin_1`, `b` = `torin_2`, `d` = `torin_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-15.31, 36.96, -1.35)
- `berth_1` at (15.31, 36.96, -1.35)
- `berth_2` at (-36.96, 15.31, -1.35)
- `berth_3` at (36.96, 15.31, -1.35)
- `berth_4` at (-36.96, -15.31, -1.35)
- `berth_5` at (36.96, -15.31, -1.35)
- `berth_6` at (-15.31, -36.96, -1.35)
- `berth_7` at (15.31, -36.96, -1.35)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (-41.25, 71.45, 2.25)
- `laser_1` at (41.25, 71.45, 2.25)
- `laser_2` at (-82.50, 0.00, 2.25)
- `laser_3` at (82.50, -0.00, 2.25)
- `laser_4` at (-41.25, -71.45, 2.25)
- `laser_5` at (41.25, -71.45, 2.25)

### Lit faces (the only glow)
- `torin_glow`: 306 faces, e.g. (-41.3,71.4) (41.3,71.4) (0.0,64.1) (-4.2,64.0) (-4.2,64.0) (-1.7,64.0) (-1.7,64.0) (1.7,64.0) (1.7,64.0) (4.2,64.0) ...
<!-- measured:end -->
