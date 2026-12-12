---
id: aerith_worker
name: Aerith Worker
family: races
code: art/race_aerith.py
---
## Job
The floating freighter: three envelopes bundled side by side, a cargo deck hung between them.

## Look in one line
Three long balloons side by side joined by net straps, a cargo deck hanging below and showing between the rear ends.

## Size
About 7 cells long, 4.6 wide, 1.8 high. About 700 triangles.

## Layout
1. **Envelopes:** three ellipsoids, 6 long and 1.6 wide, at x -1.5, 0, 1.5, the middle one 0.2 higher.
2. **Straps:** three bands round all three at y 2, 0 and -2, `aerith_1`.
3. **Deck:** a flat box 2.2 x 4 under them, visible beyond the rear, with a pink lamp at each corner.

## Colour and light
Envelopes `aerith_3`/`aerith_2`, straps and deck `aerith_1`; `aerith_glow` lamps.

## Anchors
`laser` at the front (0, 3.2, 0.4); `engine` at the rear deck (0, -3.6, -0.3).

## Never
Boxes for balloons.
