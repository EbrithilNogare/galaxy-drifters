---
id: quill_warship
name: Quill Warship
family: races
code: art/race_quill.py
---
## Job
The fighting wing: five great feathers fanned forward like a raptor spreading its claws, a gun in every tip.

## Look in one line
A short body with five large feathers fanned forward and two long streamers behind, the guns glowing at the feather tips.

## Size
About 12 cells long, 12 wide, 0.8 high. About 2,000 triangles.

## Layout
1. **Body:** a narrow arrowhead core 4 long, 1.6 wide (`quill_1`, a `quill_3` top ridge) with a hooked beak nose.
2. **Fan:** five feathers 6.5 to 8 long, 1.7 wide, rooted at the body's shoulders and spread forward at -70, -35, 0, 35 and 70 degrees from the nose axis, the outer ones swept back, each slightly higher than the one before it so the vanes overlap (z steps 0.05).
3. **Streamers:** two long thin feathers (6 long) back from the tail at +-12 degrees.
4. **Guns:** a `quill_glow` bead at every fan tip.

## Colour and light
Vanes `quill_2` with `quill_3` barb tips, body `quill_1` and `quill_3`; `quill_glow` on the tips and the engine root.

## Anchors
`laser` x5 at the fan tips; `engine` at the tail root (0, -2.2, 0).

## Never
Human turrets: the guns grow out of the feather tips.
