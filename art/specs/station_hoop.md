---
id: station_hoop
name: Earth Station (the Hoop)
family: stations
code: art/stations.py -> hoop()
source: the user's picks over four rounds of candidates (2026-12-20): hexagon and polygon plans, open truss, "fill it more", no orange, one truss ring and one tunnel ring, rooms and docking stations for people, no ships on it, the Night colours, cheap realism
---
## Job
A harbour needs an edge more than it needs a wall, and people live on that edge. The ring is the tunnel everybody walks, and off it hang the rooms they live and work in. Everything a person needs is reached under pressure, without a suit.

## Look in one line
A dark 18-gon in the dark: a tunnel ring with lit windows, room blocks on its outside, five stretches of truss rim that carry the solar panels, a hexagon landing deck in the middle, and nothing in the harbour between but four docking stations.

## Size
About 128 cells across with the solar wings (the rim's nodes at radius 57, the tunnel ring's corners at 47). Built at real size (1 cell = 7.27 m). Top at z = TOP (-1.5): nothing is higher, ships fly over it.

## Layout (cells from the centre; angles from +x, counter-clockwise)
1. **Deck** (the dock): a hexagon of radius 12.4, top 0.4 below TOP, a corner at 100 deg. Anchor `dock` in its middle. Only its edge is solid: the opening in it (corner radius 11.3, anchor `hatch` at its first corner) is closed in the game by a field of hexagon tiles in the colour of the deck. Under it a shaft nine cells deep with four bars of light on each side, out of which ships rise (the user, 2027-01-01).
2. **Middle**: a hexagon of tunnel, corners at radius 28 (40, 100, ... deg), a round joint at each. Between it and the deck, one thing per side: rooms (70, 130, 10 deg), the control room (190 deg, facing the gate: round, a band of dark glass all the way round, a small dish beside it), the Exchange (250 deg, a hall with a thin skylight and an awning), the tennis hall (310 deg).
3. **Six ways out** from the deck to the ring: tunnels at 100, 220 and 340 deg, light trusses at 40, 160 and 280 deg. A row of three tanks along the tunnel at 100 deg.
4. **Tunnel ring**: 18 sides, a round joint at every corner, a row of windows on top. **Truss rim**: only on the five solar sides (1, 7, 12, 14, 16): a truss along the side, a node at each of its ends, a tie from each node to its joint (user, 2026-12-20: the rim only at the solar panels).
5. **Bays** between the rings, one per side (side k is centred at 20 k deg): rooms on 0, 2, 3, 4, 6, 11, 13, 15, 17; solar on 1, 7, 12, 14, 16; the lit sports hall on 5; tanks on 8; a radiator on 10. A room block's roof shows its plan: a corridor along the middle, a wall between rooms, a window per room on both long sides.
6. **Gate**: side 9 (180 deg) is cut out of the ring; a green lamp on the tunnel's joint at one side, red on the other. The sector in front of it stays empty.
7. **Docking stations**, four, hanging in from the tunnel ring on sides 1, 7, 13 and 16: a stub, a crossbar, a collar with two clamp arms and blue lamps at each end. Anchor `berth` beyond each collar (8 in all).
8. **Solar wings**, five pairs, on booms at the rim's nodes 1, 7, 12, 15 and 17. One yellow work cart on the rim.

9. **Sports halls** (the user's pick, 2026-12-31): two long rounded roofs of white fabric held up by air, each on a dark floor with an air lock to its tunnel. The one by the deck has a clear back over a blue and a green tennis court; the one on the ring is white all over, a little brighter along its back, with six black ribs across (the user, 2027-01-01: no yellow).
10. **Nothing people use floats** (the user, 2027-01-01): a short passage joins the deck to each of the five rooms round it, each of those to the tunnel hexagon, and every room block on the ring to the tunnel (two each). Pipes join the tanks and the radiator. Thin black cables (two triangles, 0.12 cells: about a pixel at the widest zoom) run under the solar panels from the tunnel to the rim and along the wings.

## Colour and light (Night)
Walls and truss iron (`station_dark`), roofs one step lighter (`station_hull`), tunnels one more (`hull_dark`), ties and frames black (`metal_black`). Solar is a near-black mirror (`solar_dark`). The lit windows (`station_window`) and the lamps are the brightest things; about a third of the windows are unlit dark glass (`window_glass`). Truss rails and node tops are glossy metal (`metal_dark`), so they mirror the game's sky. Each roof has a plate or two replaced in darker steel. The two sports halls are the only white (`air_skin`, `air_lit`).

## Who lives there
72 people. 10 in the control room, 12 dock crew, 8 mechanics, 6 at the tanks and the solar bays, 6 traders in the Exchange, 6 cooks, 5 medics, 4 at the sports halls, 3 teachers, 12 children. Everybody reaches every room through the two rings without a suit.

## Anchors
`dock` in the middle of the deck (0, 0, TOP - 0.4). `berth` x8, one beyond each docking collar.

## Never
A pale wall or roof besides the two sports halls, orange or any signal colour on a thing the player does not use, a ship or hull, a parking pad besides the deck, a room that no tunnel reaches, a second gate, anything above TOP.

<!-- measured:start (made by art/specfacts.py, do not edit) -->
## Measured

- Size: 118.38 x 120.45 x 10.8 cells (across x along x height); lowest z -12.3, highest z -1.5.
- Triangles: 21030.
- Materials by surface area: `station_dark` 38%, `hull_dark` 18%, `metal_black` 18%, `station_hull` 10%, `metal_dark` 6%, `solar_dark` 5%, `deck_plate` 2%, `light_blue` 1%.
- Anchors: berth x8, dock x1, hatch x1.
### Top view (front = top row, one character = 9.87 x 10.04 cells, left = -x)
Height map: `.` empty, `0`..`9` = highest point from z -12.30 up in steps of 1.20.
```
.88888888...
8888888888..
888.88..888.
888888888888
88888888.888
8.888.888888
88888888888.
888888988888
888.88888888
88888888888.
8888888888..
..8888888...
```
Paint map of what is seen from above:
```
.ddjabaaa...
ddaccbccab..
ddb.ba..cag.
abbcccabgbdd
bgbcabgc.bdd
..cbbebafvad
c.cccbbcccc.
ccccbgacbcad
aac.fccfbddd
dgdcbbgcbdd.
.dddaddbag..
...g.gddd...
```
Key: `a` = `station_hull`, `b` = `station_dark`, `c` = `hull_dark`, `d` = `solar_dark`, `e` = `deck_plate`, `f` = `metal_black`, `g` = `metal_dark`, `j` = `air_skin`, `v` = `lamp_b`.

### Anchors (x, y, z in cells)
- `berth_0` at (-24.96, 32.17, -2.80)
- `berth_1` at (34.46, 21.69, -2.80)
- `berth_2` at (-36.02, 18.99, -2.80)
- `berth_3` at (40.34, 5.53, -2.80)
- `berth_4` at (36.02, -18.99, -2.80)
- `berth_5` at (24.96, -32.17, -2.80)
- `berth_6` at (-15.38, -37.70, -2.80)
- `berth_7` at (1.56, -40.69, -2.80)
- `dock_0` at (0.00, 0.00, -1.90)
- `hatch_0` at (-1.96, 11.13, -1.90)

### Lit faces (the only glow)
- `station_window`: 249 faces, e.g. (3.1,54.0) (6.2,53.5) (9.3,52.9) (15.5,51.8) (-21.8,49.5) (21.8,49.5) (3.0,49.1) (5.7,48.6) (8.5,48.2) (11.3,47.7) ...
- `air_skin`: 240 faces, e.g. (-5.3,54.0) (-4.7,54.0) (-4.4,54.0) (-4.2,54.0) (-6.4,53.9) (-4.5,53.8) (-4.2,53.8) (-4.0,53.8) (-7.6,53.7) (-5.2,53.7) ...
- `lamp_y`: 234 faces, e.g. (-8.4,47.7) (-8.4,47.6) (-8.4,47.6) (-8.2,47.6) (-8.5,47.5) (-8.4,47.4) (0.0,47.2) (-0.2,47.0) (0.0,47.0) (0.0,47.0) ...
- `light_blue`: 144 faces, e.g. (0.3,10.3) (0.3,10.3) (0.3,10.3) (0.3,10.3) (-3.8,9.5) (-3.8,9.5) (-3.8,9.5) (-3.8,9.5) (3.4,9.2) (3.4,9.2) ...
- `lamp_b`: 120 faces, e.g. (-27.4,32.5) (-27.2,32.5) (-27.3,32.4) (-27.3,32.4) (-27.3,32.3) (-27.1,32.3) (-24.5,30.1) (-24.2,30.1) (-24.3,30.0) (-24.3,30.0) ...
- `lamp_r`: 72 faces, e.g. (-36.6,43.9) (-36.8,43.7) (-36.6,43.7) (-36.6,43.7) (-36.4,43.7) (-36.6,43.5) (-49.4,28.7) (49.4,28.7) (-49.6,28.5) (-49.4,28.5) ...
- `air_lit`: 48 faces, e.g. (-4.9,52.8) (-6.1,52.6) (-7.4,52.3) (-4.8,52.2) (-8.6,52.1) (-6.0,52.0) (-9.8,51.9) (-7.3,51.8) (-11.0,51.7) (-4.7,51.6) ...
- `court_line`: 18 faces, e.g. (15.7,-11.7) (13.3,-11.8) (13.5,-12.1) (15.0,-12.2) (14.2,-12.9) (13.5,-13.5) (14.9,-13.7) (15.1,-14.0) (12.8,-14.1) (11.7,-15.0) ...
- `glass_dark`: 13 faces, e.g. (-17.7,1.7) (-20.2,1.3) (-15.3,0.8) (-22.1,-0.4) (-13.7,-1.1) (-23.0,-2.8) (-18.1,-3.2) (-13.2,-3.6) (-22.6,-5.3) (-14.1,-6.0) ...
- `lamp_g`: 6 faces, e.g. (-46.3,8.4) (-46.5,8.2) (-46.3,8.2) (-46.3,8.2) (-46.1,8.2) (-46.3,8.0)
- `court_blue`: 1 faces, e.g. (10.2,-16.2)
- `court_green`: 1 faces, e.g. (14.2,-12.9)
<!-- measured:end -->
