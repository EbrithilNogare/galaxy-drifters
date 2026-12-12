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

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 6.94 x 14.93 x 2.89 cells (across x along x height); lowest z -0.66, highest z 2.23.
- Triangles: 2657.
- Materials by surface area: `sparr_2` 50%, `sparr_1` 35%, `sparr_glow` 8%, `sparr_3` 7%.
- Anchors: engine x1, laser x2.
### Top view (front = top row, one character = 1.16 x 1.24 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -0.66 up in steps of 0.32.
```
.6896.
.6896.
884488
668966
888988
884488
668966
888988
668866
888988
..89..
..89..
```
Paint map of what is seen from above:
```
.dcad.
.baab.
aabaaa
ccbacc
aa.aaa
acbaac
cabaca
aa.aaa
ccaacc
aabaaa
...a..
..aa..
```
Key: `a` = `sparr_2`, `b` = `sparr_1`, `c` = `sparr_3`, `d` = `sparr_glow`.

### Anchors (x, y, z in cells)
- `engine_0` at (0.00, -7.60, 1.20)
- `laser_0` at (-1.50, 7.60, 1.20)
- `laser_1` at (1.50, 7.60, 1.20)

### Lit faces (the only glow)
- `sparr_glow`: 146 faces, e.g. (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (-1.5,7.6) (1.5,7.6) (1.5,7.6) ...
<!-- measured:end -->
