---
id: aerith_warship
name: Aerith Warship
family: races
code: art/race_aerith.py
---
## Job
The sky fortress: a wide flat envelope ringed by smaller lobes, a belt of gun gondolas hanging past its rim.

## Look in one line
A wide oblate balloon with six smaller balloons round it and a ring deck with eight gun pods reaching past the rim.

## Size
About 12 cells across, 3 high. About 1,700 triangles.

## Layout
1. **Main envelope:** a flattened ellipsoid, radius 4.0, 1.8 high.
2. **Lobes:** six smaller envelopes (radius 1.4) at radius 4.6, joined by straps.
3. **Ring deck:** a flat ring from radius 3.4 to 5.6 under everything, `aerith_1`, with eight pods (0.7 box) at radius 5.8 each with a pink lamp; the front three are the guns.

## Colour and light
Envelopes `aerith_3`/`aerith_2`, deck and pods `aerith_1`; `aerith_glow` lamps.

## Anchors
`laser` x3 at the front pods; `engine` at the rear pod (0, -6.0, -0.3).

## Never
Human parts.
