---
id: echin_worker
name: Echin Worker
family: races
code: art/race_echin.py
---
## Job
The hauler: a spiked ball with a ring of cargo pods round its belt.

## Look in one line
A bigger spiked ball with a belt of eight round cargo pods round the middle.

## Size
About 7 cells across, 5 high. About 1,000 triangles.

## Layout
1. **Core:** a faceted sphere of radius 1.8.
2. **Spikes:** twenty-four cones 1.2 long (front four 1.6).
3. **Belt:** eight faceted pods of radius 0.65 at radius 2.8 round the equator, joined to the core by short arms, each with a glowing band.

## Colour and light
Core `echin_1`/`echin_2`, spikes `echin_3`, pods `echin_2` with `echin_glow` bands.

## Anchors
`laser` at the front spike; `engine` behind.

## Never
Boxes.
