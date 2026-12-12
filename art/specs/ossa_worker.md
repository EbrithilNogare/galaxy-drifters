---
id: ossa_worker
name: Ossa Worker
family: races
code: art/race_ossa.py
---
## Job
The hauler: a long spine with a rib cage cradling a bone cargo crate.

## Look in one line
A long spine of vertebrae, three pairs of curved ribs closed round a crate of stacked bone blocks, a small skull in front.

## Size
About 7 cells long, 2.8 wide, 1.2 high. About 900 triangles.

## Layout
1. **Spine:** nine vertebrae from y 3 to -3.2, radius 0.35 in the middle, 0.2 at the ends, each with a spike on top.
2. **Ribs:** three pairs at y 0.9, 0 and -0.9, each a curve of five bone segments from the spine out to x +-1.4 and back under, 1.0 high.
3. **Crate:** a stack of four bone blocks (0.7 x 0.7) inside the cage.
4. **Head:** a small skull 1.0 long at the front, with eye glows.

## Colour and light
Bone `ossa_2` and `ossa_3`, shadows `ossa_1`; `ossa_glow` in the eyes and one seam in the crate.

## Anchors
`laser` at the head (0, 3.6, 0.2); `engine` at the rear (0, -3.3, 0.2).

## Never
Flat plates, boxes made of metal.
