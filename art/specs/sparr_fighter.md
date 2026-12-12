---
id: sparr_fighter
name: Sparr Fighter
family: races
code: art/race_sparr.py
---
## Job
The netter: a light delta frame that throws webs from two casters. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A light delta-shaped truss, two web casters at its front corners, a one-cage hold, a tiny crew pod.

## Size
About 8 cells long, 4.4 wide, 1.4 high. About 1,300 triangles.

## Layout
1. **Frame:** a beam of four frames of radius 0.5 (y 3, 1, -1, -3) plus two outrigger struts to nodes at (+-2.0, -1.5).
2. **Cage:** one open cube frame 1.2 x 1.4 x 0.9 behind the middle with a crate in it.
3. **Pod:** an ellipsoid (0.4 x 0.7) under the second frame.
4. **Weapon:** two casters at x +-1.7, y 2.6 with net cones.

## Colour and light
As the miner.

## Anchors
`laser` x2 at the nozzles; `engine` at the rear (0, -3.4, 1.0).

## Never
Lasers.
