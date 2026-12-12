---
id: dunar_scout
name: Dunar Scout
family: races
code: art/race_dunar.py
---
## Job
The smallest Dunar ship: one barchan dune that crawls on the wind.

## Look in one line
A small crescent dune with its horns pointing back, terraced in three steps, a hot line along the crest.

## Size
About 4 cells long, 4 wide, 0.7 high. About 250 triangles.

## Layout
1. **Plan:** a crescent, nose (0, 2.0), flanks widest (+-2.0, -0.8), horn tips (+-1.9, -2.0), the lee notch back to (0, 0).
2. **Terraces:** three layers (z 0 to 0.25, 0.25 to 0.5, 0.5 to 0.7), each pulled in 0.3.
3. **Crest:** a thin glowing line along the lee edge of the top layer.

## Colour and light
Terraces `dunar_1`, `dunar_2`, `dunar_3` from below; the only light is `dunar_glow` on the crest.

## Anchors
`laser` at the nose (0, 2.0, 0.3); `engine` between the horns (0, -0.5, 0.2).

## Never
Edges that look machined; windows.
