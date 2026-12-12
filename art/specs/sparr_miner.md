---
id: sparr_miner
name: Sparr Miner
family: races
code: art/race_sparr.py
---
## Job
The reeler: a truss that grabs rock with a three-pronged claw, drops it into open cages and spins ore filament on a drum; a pod holds the crew. Sparr weapon: the web caster, a nozzle that throws a sticky net of glowing filament over a target and reels it in.

## Look in one line
A long truss beam with a three-pronged claw in front, two open cargo cages on its flanks with rocks in them, a big filament drum at the rear, a crew pod hung under the middle and two web casters at the shoulders.

## Size
About 9 cells long, 5 wide, 2.0 high. About 2,500 triangles.

## Layout
1. **Beam:** five triangular frames of radius 0.7 at y 3.2, 1.6, 0, -1.6, -3.2 (z 1.0), struts and diagonals.
2. **Claw:** three prongs of struts from the front frame curving forward to tips at y 5.0 (spread 1.2).
3. **Cages:** two open cube frames (1.6 x 2.2 x 1.2) at x +-1.9, y -0.3, each with two faceted rocks in it: the hold, about 40 % of the volume.
4. **Drum:** a cylinder (radius 0.8, 1.6 long) across the rear at y -4, `sparr_2` with a glowing filament band.
5. **Crew pod:** an ellipsoid (0.6 x 1.0) hung under the beam at y 1.0.
6. **Weapon:** two casters at x +-1.2, y 2.6: a ring nozzle (radius 0.35), a spool, and a net cone of eight glowing filaments loaded.

## Colour and light
Struts `sparr_2`, nodes `sparr_3`, cages `sparr_2`, pods and rocks `sparr_1`; the only light is `sparr_glow` on end nodes, the filament band and the net filaments.

## Anchors
`laser` x2 at the nozzles; `engine` at the rear (0, -4.6, 1.0).

## Never
Lasers; walls.
