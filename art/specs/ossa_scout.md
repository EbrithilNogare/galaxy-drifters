---
id: ossa_scout
name: Ossa Scout
family: races
code: art/race_ossa.py
---
## Job
The smallest Ossa ship: a skull with a short spine, a hunter that bites.

## Look in one line
A bone skull with a hooked snout, two glowing eye sockets and a toothed jaw, trailing four vertebrae.

## Size
About 4 cells long, 1.8 wide, 0.9 high. About 350 triangles.

## Layout
1. **Skull:** a wedge 1.7 long, 1.5 wide at the back, narrowing to a hooked snout, 0.55 high, with a ridge crest on top.
2. **Eye sockets:** two small hexagonal glowing pits (radius 0.18) at x +-0.4, 0.5 from the skull back.
3. **Jaw:** a lower plate under the skull with five small tooth blades along each side, pointing forward.
4. **Spine:** four vertebrae behind the skull, discs of radius 0.4, 0.35, 0.3 and 0.22, 0.15 apart, each with a small spike on top.

## Colour and light
Skull `ossa_3`, jaw and teeth `ossa_3`, vertebrae `ossa_2` with `ossa_3` spikes, shadows `ossa_1`; the only light is `ossa_glow` in the eyes and the last vertebra.

## Anchors
`laser` at the snout (0, 2.0, 0.2); `engine` at the last vertebra (0, -2.0, 0.2).

## Never
Windows, metal plates, any smooth round hull: it is bone.
