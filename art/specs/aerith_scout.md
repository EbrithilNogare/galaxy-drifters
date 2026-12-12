---
id: aerith_scout
name: Aerith Scout
family: races
code: art/race_aerith.py
---
## Job
The smallest Aerith ship: a little blimp with a lamp.

## Look in one line
A smooth pale airship envelope with crossed rear fins and a small gondola hanging out in front, one pink lamp.

## Size
About 4 cells long, 2.2 wide, 1.4 high. About 250 triangles.

## Layout
1. **Envelope:** an eight-sided ellipsoid 3.4 long, 1.8 wide, 1.4 high, banded `aerith_3` and `aerith_2`.
2. **Fins:** two thin triangular fins at the rear, one up-and-down and one side to side, 1.0 high, `aerith_1`.
3. **Gondola:** a small box 0.5 x 0.7 slung under the nose and forward of it, with a pink lamp.

## Colour and light
Envelope `aerith_3`/`aerith_2` bands, fins and gondola `aerith_1`; the only light is `aerith_glow` at the gondola lamp.

## Anchors
`laser` at the gondola (0, 2.0, -0.4); `engine` at the rear (0, -1.7, 0.2).

## Never
Hard edges on the envelope.
