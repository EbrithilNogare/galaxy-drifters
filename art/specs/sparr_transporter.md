---
id: sparr_transporter
name: Sparr Transporter
family: races
code: art/race_sparr.py
---
## Job
The lattice freighter: a long truss with open cargo cages along both sides and passenger pods hung beneath. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A very long truss beam, six open cargo cages along its flanks full of crates, three passenger pods hanging below, two web casters at the front.

## Size
About 15 cells long, 6.4 wide, 2.4 high. About 3,000 triangles.

## Layout
1. **Beam:** nine frames of radius 0.9, 1.8 apart from y 7.2 to -7.2 (z 1.2).
2. **Cages:** six open cube frames (1.8 x 2.6 x 1.4) at x +-2.5, y 3.2, 0, -3.2, each with two crates: about 65 % of the volume.
3. **Passengers:** three ellipsoid pods (0.7 x 1.2) under the beam at y 4, 0, -4 with glowing windows (a band).
4. **Weapon:** two casters at x +-1.5, y 6.5.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the nozzles; `engine` at the rear (0, -7.6, 1.2).

## Never
Lasers.
