---
id: spirel_scout
name: Spirel Scout
family: races
code: art/race_spirel.py
---
## Job
The smallest Spirel ship: a young shell with seven chambers and one open mouth.

## Look in one line
A small coiled shell (a nautilus in plan) of seven chambers growing outward, its glowing mouth facing forward.

## Size
About 4 cells across, 0.9 high. About 600 triangles.

## Layout
1. **Chambers:** seven rounded cells on a logarithmic spiral, each 1.35 times the one before, from radius 0.17 to 0.75, turned 51 degrees from each other, each 2.2 times its own radius long and lying along the spiral.
2. **Bands:** a dark ring (`spirel_1`) between every two chambers; the chambers alternate `spirel_2` and `spirel_3`.
3. **Mouth:** the last chamber ends in a flat glowing disc facing forward.

## Colour and light
Chambers `spirel_2` and `spirel_3`, bands `spirel_1`; the only light is `spirel_glow` in the mouth.

## Anchors
`laser` at the mouth (0, 1.9, 0.3); `engine` at the shell's heart (0, -1.2, 0.2).

## Never
Corners: a shell has none.
