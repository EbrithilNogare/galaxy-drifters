# §space — Flight

The flight view, how a ship flies, the camera, the background layers, jumps and saving. Numbers: `data/flight.json`, `camera.json`, `layers.json`, `pilotflight.json`. Code: `Features/Flight`, Core `GameCamera`, `Dust`, `Starfield`.

![Flying in Sol](../../design/renders/gdd/flight.webp)

## Built
### Flight view
- The game is 2D on one flat **play plane**, drawn as low-poly 3D (`06-art-style.md`). It is a Unity 3D scene; the design document shows pictures of it and has no playable space view.
- On the plane (move 1:1 with the world): ships, rocks, wrecks, the station.
- Ships are small (a Micro about 3 grid cells, ~10% of the screen height) so you see lots of space.
- The background stays dim so rocks and ships stand out. Behind the plane, deeper layers drift slower (`data/layers.json`, parallax):
  - grit ×0.8 and ×0.5 and dark scrap (debris) ×0.75 and ×0.45: real low-poly things standing still at the depth their parallax gives, so only the camera moves them;
  - planets and Sun ×0.06 (the sky, `03-universe-zones.md`), stars ×0.01 (one art pixel each, a few plus-shaped glints).
- The `nebula` layer is in the data but nothing draws it.

### Camera
- Perspective camera above and a little behind the ship, about 24° from straight down, fixed height, **north up** (the ship model turns freely).
- Zoom by mouse wheel or two-finger pinch. The game starts fully zoomed out (`zoomMax`, `data/camera.json`); the closest zoom follows the flown ship: its `length` (`data/ships.json`) fills `fill` of the screen's height, recomputed when another ship is boarded (the zoom is clamped into the new range). The camera keeps the ship (drawn `heights.player` up) on the middle of the screen at every zoom. Over a screen frame or a button nothing zooms.

### Flight
- Top-down, arcade-Newtonian: velocity eases toward the wanted velocity, light drag, so the ship drifts and settles.
- Wanted speed = top speed, or distance × `approach` near the point, so it slows without overshoot. Closer than `arrive` px it has arrived. The nose follows the velocity.
- Top speed = fitted engines' thrust ÷ the class's mass (`01-ship.md` → Engines): no engine, no flight. A move order to a ship with no engine is refused with a line ("No engine fitted: this ship cannot fly.", `flight.json` `noticeSeconds`) and a course in progress ends when the speed becomes 0. Without the Fit feature a ship flies at its class's speed with a standard M1 engine in every slot (`ShipSpeeds`).
- Distances and speeds are Full HD pixels; 20 px = one grid cell, the Sim's unit.
- No heat to manage on the ship. A thruster burns an engine flame that grows with thrust.
- Controls (point to move, WASD): `07-ui-controls.md`.

### Saving
- The game saves on the device every 15 s while playing, when the page or app is left, and at quit (`12-save.md`). There is no "home": you get back by flying or by dying.

## Planned
- **Jumps between systems.** Inside a neighbour's 60° arc of the outer ring (`03-universe-zones.md`) press Jump (the arc's neighbour, no pick needed), wait for the charge-up (about 10 s; a hit or leaving the arc cancels it) and arrive in the neighbour's arc that faces back. One cell takes you one system; cargo stays. The jump itself is a 10 s hyperspeed effect; crossing a black hole is a 10 s tunnel of warping space, never skippable.
- **Fuel cells** are yours, not the ship's: they sit in the lab's cell store (4 at the start, 100 at the top level), bought at stations or crafted from gas (`10-lab.md`). Gas is everywhere, so you can never get stuck.
- **Black-hole crossing** to the next galaxy after the Sunlighter base (`09-world.md`).
- **System effects** on flight: Heat lowers top speed 30% (`03-universe-zones.md`).
