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
