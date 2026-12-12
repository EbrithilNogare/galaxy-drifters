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
