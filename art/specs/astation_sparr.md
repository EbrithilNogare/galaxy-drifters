---
id: astation_sparr
name: Sparr Station
family: races
code: art/race_sparr.py
---
## Job
The Lattice Anchorage: an open space frame with a round landing deck on a truss ring, six radial arms ending in berth cradles, hanging cargo cages, spinneries, pod homes and web casters.

## Look in one line
A huge open lattice 150 cells across: a round landing deck in the middle on a truss ring, six truss arms with parking cradles at the ends, cargo cages hanging from the arms, two big filament spinneries, pods on the nodes.

## Size
150 cells across (drawn at 75), 8 cells high. About 14,000 triangles.

## Layout
1. **Deck:** a flat dark disc (radius 12) at z -1.0 on a truss ring of 24 sections (radius 12.5); a ring of glowing dashes; `dock` anchor at the centre.
2. **Arms:** six trusses of nine frames of radius 1.2 from radius 14 to 34 at 0, 60, ... degrees.
3. **Berths:** each arm tip carries a cradle: a flat pad (6 x 4) in a frame, glowing outline; also six pads in the gaps at radius 24 between arms: twelve berths in all. `berth` anchors.
4. **Cargo:** six cube-frame cages (3 x 3 x 2) with crates hung on the arms at radius 22.
5. **Industry:** two spinneries: a big drum (radius 3, 5 long) in a frame with a glowing band, at (0, 26) and (0, -26) between arms.
6. **Habitat:** eight pods (1.5 x 2.4) hung on arm nodes with glowing bands.
7. **Defence:** six web casters at the arm tips.
8. **Left out on purpose:** walls, an inside.

## Colour and light
Struts `sparr_2`, nodes `sparr_3`, pods and crates `sparr_1`; `sparr_glow` on deck dashes, berth outlines, drum bands and nozzles.

## Anchors
`dock` at (0, 0, -0.8); `berth` x12; `laser` x6.

## Never
A human station.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 139.83 x 154.34 x 10.63 cells (across x along x height); lowest z -4.93, highest z 5.7.
- Triangles: 8570.
- Materials by surface area: `sparr_1` 60%, `sparr_2` 31%, `sparr_glow` 6%, `sparr_3` 4%.
- Anchors: berth x12, dock x1, laser x6.
### Top view (front = top row, one character = 12.71 x 12.86 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -4.93 up in steps of 1.18.
```
.....6.....
.....98....
33.33833.33
69835983386
.365525899.
.335...783.
.335...533.
.965525563.
68335653896
33.33833.33
....89.....
.....6.....
```
Paint map of what is seen from above:
```
.....a.....
.....ba....
bd.acb.a.db
aaa.cba.bba
.bbbbdbbba.
.a.b.a.baa.
...b...b...
.abbbdbbbb.
abb.cbc.aaa
bd.a.bca.db
....ab.....
.....a.....
```
Key: `a` = `sparr_1`, `b` = `sparr_2`, `c` = `sparr_3`, `d` = `sparr_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (0.00, 73.00, -1.35)
- `berth_10` at (24.00, -41.57, -1.35)
- `berth_11` at (0.00, -73.00, -1.35)
- `berth_1` at (-24.00, 41.57, -1.35)
- `berth_2` at (24.00, 41.57, -1.35)
- `berth_3` at (-63.22, 36.50, -1.35)
- `berth_4` at (63.22, 36.50, -1.35)
- `berth_5` at (-48.00, -0.00, -1.35)
- `berth_6` at (48.00, 0.00, -1.35)
- `berth_7` at (-63.22, -36.50, -1.35)
- `berth_8` at (63.22, -36.50, -1.35)
- `berth_9` at (-24.00, -41.57, -1.35)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (0.00, 70.20, 1.80)
- `laser_1` at (-60.79, 35.10, 1.80)
- `laser_2` at (60.79, 35.10, 1.80)
- `laser_3` at (-60.79, -35.10, 1.80)
- `laser_4` at (60.79, -35.10, 1.80)
- `laser_5` at (-0.00, -70.20, 1.80)

### Lit faces (the only glow)
- `sparr_glow`: 708 faces, e.g. (-6.0,77.1) (-6.0,77.1) (6.0,77.1) (6.0,77.1) (-5.9,77.0) (-5.9,77.0) (6.1,77.0) (6.1,77.0) (-6.1,76.9) (-6.1,76.9) ...
<!-- measured:end -->
