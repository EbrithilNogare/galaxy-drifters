---
id: torin_scout
name: Torin Scout
family: races
code: art/race_torin.py
---
## Job
The smallest Torin ship: one magnetic hoop with a bright core.

## Look in one line
A single hoop round a short rod, a glowing bead at the middle and at both ends of the rod.

## Size
About 4 cells across, 0.6 high. About 350 triangles.

## Layout
1. **Hoop:** a flat ring of radius 1.7, tube radius 0.12, built of 18 straight segments.
2. **Rod:** along the ship, from y -1.9 to 1.9, radius 0.1, ending in small cones.
3. **Core:** a faceted sphere of radius 0.4 in the middle on the rod, `torin_3`, with a glowing equator.

## Colour and light
Hoop and rod `torin_2`, core `torin_3`, brackets `torin_1`; the only light is `torin_glow` at the core and the rod ends.

## Anchors
`laser` at the front rod end (0, 1.9, 0.1); `engine` at the rear rod end (0, -1.9, 0.1).

## Never
Plates, windows: it is a field held in metal.
