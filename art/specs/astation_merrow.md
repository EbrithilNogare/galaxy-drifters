---
id: astation_merrow
name: Merrow Station
family: races
code: art/race_merrow.py
---
## Job
A reef harbour: land here, trade, repair, sleep; its dock is a flat bay in the middle of a layered reef of wing plates. Parking for a fleet, cargo yard, a sieve refinery, bulbs for living, harpoon batteries on the rim.

## Look in one line
A flat reef of overlapping manta-wing plates 150 cells across, a wide oval dock in the middle, eight wing-shaped berths round it, rows of cargo sacs, four sieve towers, a ring of habitat bulbs.

## Size
150 cells across (drawn at 75, shown at twice the size), 6 cells high. About 9,000 triangles.

## Layout
1. **Reef:** a diamond wing outline (span 70, length 56): a flat floor (z -1.6 to -1.0, `merrow_2`) under the play plane and a raised rim 5 wide of reef plates (z -1.6 to 1.4, `merrow_3` top) with a glowing leading edge on the front two sides.
2. **Dock:** an oval flat deck 24 x 14 in the middle, dark, with a glowing runway line down the middle and four glowing edge dashes; the `dock` anchor at its centre. At least 20 cells of landing space.
3. **Berths:** eight bays (four each side, at x +-20 / +-22 / +-20 / +-11): each a dark pad 7 x 4 between two raised fins, a glowing outline; the Max Transporter fits. `berth` anchors.
4. **Cargo yard:** two rows of five pouch sacs (2.4 x 2.0) in front of the dock, y 13.5 and 17.5.
5. **Industry:** four sieve towers (cones 5.5 high, radius 2 at the base, glowing rings) in a row at the rear, joined by an intake pipe: the ore refinery.
6. **Habitat:** eight faceted bulbs (radius 2) on stalks along the front edges, soft glow rings: where Merrow live, with passengers.
7. **Defence:** harpoon batteries (5 tubes each); two whip antennae at the rear; five batteries in all (nose, both wing tips, both rear corners).
8. **Left out on purpose:** interior, traffic lanes, small decoration, anything that competes with the dock.

## Colour and light
Reef plates `merrow_1`/`merrow_2`, fins and towers `merrow_3`; `merrow_glow` on the runway, berth outlines, tower rings and bulb rings, never more than a few percent of the station.

## Anchors
`dock` at (0, 0, -1.2); `berth` x8; `laser` x25 at the harpoon mouths.

## Never
A human station: concrete, hazard stripes, hexagon sockets.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 140 x 108 x 15.9 cells (across x along x height); lowest z -2.4, highest z 13.5.
- Triangles: 3130.
- Materials by surface area: `merrow_2` 50%, `merrow_1` 30%, `merrow_3` 15%, `merrow_glow` 5%.
- Anchors: berth x8, dock x1, laser x25.
### Top view (front = top row, one character = 11.67 x 12 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -2.40 up in steps of 1.77.
```
....3553....
...555555...
..55411455..
.5540000455.
24410..01442
22110..01122
.1011021101.
...255552...
...219912...
```
Paint map of what is seen from above:
```
.....bb.....
....bbbb....
..bbbaabbb..
.bcb....bcb.
bba.d.cd.abb
c.c.d..d.c.c
..b.a.aa.b..
....bdab....
...c.ba.c...
```
Key: `a` = `merrow_2`, `b` = `merrow_3`, `c` = `merrow_1`, `d` = `merrow_glow`.

### Anchors (x, y, z in cells)
- `berth_0` at (-40.00, 12.00, -1.35)
- `berth_1` at (40.00, 12.00, -1.35)
- `berth_2` at (-44.00, -2.00, -1.35)
- `berth_3` at (44.00, -2.00, -1.35)
- `berth_4` at (-40.00, -16.00, -1.35)
- `berth_5` at (40.00, -16.00, -1.35)
- `berth_6` at (-22.00, -26.00, -1.35)
- `berth_7` at (22.00, -26.00, -1.35)
- `dock_0` at (0.00, 0.00, -1.20)
- `laser_0` at (-1.04, 57.90, 2.25)
- `laser_10` at (60.96, 1.90, 2.25)
- `laser_11` at (61.48, 1.90, 2.25)
- `laser_12` at (62.00, 1.90, 2.25)
- `laser_13` at (62.52, 1.90, 2.25)
- `laser_14` at (63.04, 1.90, 2.25)
- `laser_15` at (-26.04, -38.10, 2.25)
- `laser_16` at (-25.52, -38.10, 2.25)
- `laser_17` at (-25.00, -38.10, 2.25)
- `laser_18` at (-24.48, -38.10, 2.25)
- `laser_19` at (-23.96, -38.10, 2.25)
- `laser_1` at (-0.52, 57.90, 2.25)
- `laser_20` at (23.96, -38.10, 2.25)
- `laser_21` at (24.48, -38.10, 2.25)
- `laser_22` at (25.00, -38.10, 2.25)
- `laser_23` at (25.52, -38.10, 2.25)
- `laser_24` at (26.04, -38.10, 2.25)
- `laser_2` at (0.00, 57.90, 2.25)
- `laser_3` at (0.52, 57.90, 2.25)
- `laser_4` at (1.04, 57.90, 2.25)
- `laser_5` at (-63.04, 1.90, 2.25)
- `laser_6` at (-62.52, 1.90, 2.25)
- `laser_7` at (-62.00, 1.90, 2.25)
- `laser_8` at (-61.48, 1.90, 2.25)
- `laser_9` at (-60.96, 1.90, 2.25)

### Lit faces (the only glow)
- `merrow_glow`: 334 faces, e.g. (0.0,57.8) (-1.0,57.0) (-0.5,57.0) (0.0,57.0) (0.5,57.0) (1.0,57.0) (-1.1,55.0) (-1.0,55.0) (-1.0,55.0) (-0.5,55.0) ...
<!-- measured:end -->
