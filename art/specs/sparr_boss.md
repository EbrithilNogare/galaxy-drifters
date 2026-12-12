---
id: sparr_boss
name: Sparr Boss
family: races
code: art/race_sparr.py
---
## Job
The Great Web: a vast lattice with cargo cages, a pod hall, a reactor sphere and six web casters. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A huge lattice: a main truss 22 long, two swept arms, eight open cargo cages, a reactor pod in the middle, a hall of three pods, six web casters.

## Size
About 22 cells long, 14 wide, 3.2 high. About 4,800 triangles.

## Layout
1. **Main truss:** eleven frames of radius 1.3 from y 10.5 to -10.5 (z 1.5), 2.1 apart.
2. **Arms:** two arm trusses of five frames of radius 0.7 leaving at y 2, swept forward 40 degrees, 2 between frames.
3. **Cages:** eight cube frames (2.2 x 3 x 1.6) along the main truss flanks at x +-3.0, y 6, 2, -2, -6.
4. **Reactor:** a faceted ellipsoid (radius 1.8) with a glowing band at the middle; three passenger pods (0.9 x 1.4) beneath.
5. **Weapon:** six casters: two at the front, four at the arm tips.

## Colour and light
As the miner; `sparr_glow` on the reactor band.

## Anchors
`laser` x6; `engine` at the rear (0, -11.0, 1.5).

## Never
Lasers.
