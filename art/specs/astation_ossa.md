---
id: astation_ossa
name: Ossa Station
family: races
code: art/race_ossa.py
---
## Job
The Ossuary: a harbour in a great ring of vertebrae with rib hooks, a pale landing floor, berths between the ribs, crate stacks, bone mills, skull-dome homes and lance towers.

## Look in one line
A ring of vertebrae 150 cells across with rib hooks leaning inward, a round pale landing floor, eight berth pads, crate stacks, two jaw mills, six skull domes and six lance towers.

## Size
150 cells across (drawn at 75), 5 cells high. About 9,000 triangles.

## Layout
1. **Ring:** forty vertebrae (radius 1.4, spike 1) on a circle of radius 35, each with a rib hook (an arch from the ring inward, 8 long, up to 3 high) leaning toward the middle.
2. **Dock:** a flat pale disc (radius 14) in the middle at z -1.0; a ring of glowing dashes; `dock` anchor in the centre.
3. **Berths:** eight pads (6 x 3.4) at radius 22, outlined with four dashes; `berth` anchors.
4. **Cargo:** four stacks of 3 x 3 crates (1.2) at radius 28 at 45, 135, 225, 315 degrees.
5. **Industry:** two jaw mills at (-8, 30)  and (8, 30): a skull with an open jaw, a glowing core between the jaws (the crusher).
6. **Habitat:** six skull domes (a skull scaled 1.6, hollow eyes glowing) at radius 30 between the stacks.
7. **Defence:** six lance towers (a spear 5 long on a tripod) on the ring.
8. **Left out on purpose:** an inside and anything on the dock.

## Colour and light
Bone `ossa_2`/`ossa_3`, shadows `ossa_1`; `ossa_glow` on dock dashes, berth dashes, eyes, mill cores and lance tips.

## Anchors
`dock` at (0, 0, -0.8); `berth` x8; `laser` x6.

## Never
A human station.
