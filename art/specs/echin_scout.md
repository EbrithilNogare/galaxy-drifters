---
id: echin_scout
name: Echin Scout
family: races
code: art/race_echin.py
---
## Job
The smallest Echin ship: a spiked ball that rolls through the fight.

## Look in one line
A faceted armoured ball with eighteen spikes pointing every way, the longest ones at the front, tips lit cyan.

## Size
About 4 cells across, 4 high. About 600 triangles.

## Layout
1. **Core:** a faceted sphere of radius 1.0, plates alternating `echin_1` and `echin_2`.
2. **Spikes:** eighteen slim cones (base radius 0.1) spread evenly over the sphere, 1.0 long (front six 1.2), `echin_3`.
3. **Tips:** the front spike tips (those pointing within 53 degrees of forward) carry a small glowing bead.

## Colour and light
Core `echin_1`/`echin_2`, spikes `echin_3`; the only light is `echin_glow` on the front tips.

## Anchors
`laser` at the front spike (0, 2.2, 0); `engine` behind (0, -1.2, 0).

## Never
Flat plates, windows.
