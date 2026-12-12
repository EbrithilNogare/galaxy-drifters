---
id: vireo_scout
name: Vireo Scout
family: races
code: art/race_vireo.py
---
## Job
The smallest Vireo ship: one leaf on a stalk with a seed pod.

## Look in one line
A single lens-shaped leaf with a midrib and veins, a short stalk behind it and a glowing pink seed pod at the base.

## Size
About 4 cells long, 2.2 wide, 0.4 high. About 150 triangles.

## Layout
1. **Leaf:** a pointed lens 3.2 long and 2.2 wide at 40 % from the base, 0.06 thick, `vireo_2` with a `vireo_3` upper face.
2. **Midrib:** a ridge down the middle, 0.1 wide, 0.1 high; four veins each side at 40 degrees.
3. **Stalk:** a lathe 1.0 long behind the leaf; a pod (ovoid, 0.35 radius) at its end with a pink glow.

## Colour and light
Leaf `vireo_2`/`vireo_3`, stalk `vireo_1`; the only light is `vireo_glow` in the pod.

## Anchors
`laser` at the leaf tip (0, 1.8, 0.1); `engine` at the pod (0, -1.9, 0).

## Never
Hard edges.
