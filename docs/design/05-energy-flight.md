# §space — Flight

The flight view, how a ship flies, the camera, the background layers, jumps and saving. Numbers: `data/flight.json`, `camera.json`, `layers.json`, `pilotflight.json`, `jump.json`. Code: `Features/Flight`, `Features/Jump`, Core `GameCamera`, `Dust`, `Starfield`.

![Flying in Sol](../../design/renders/gdd/flight.webp)

## Built
### Flight view
- The game is 2D on one flat **play plane**, drawn as low-poly 3D (`06-art-style.md`). It is a Unity 3D scene; the design document shows pictures of it and has no playable space view.
- On the plane (move 1:1 with the world): ships, rocks, wrecks, the station.
- Ships are small (a Micro about 3 grid cells, ~10% of the screen height) so you see lots of space.
- The background stays dim so rocks and ships stand out (`data/layers.json`):
  - grit (specks) and debris (dark low-poly scrap): real things standing still below the plane, so only the camera moves them. Each piece has its own depth, anywhere in the kind's `from` to `to` range, so there are no sheets; the deeper, the smaller, dimmer and slower (`sizeNear`/`sizeFar`, `lightNear`/`lightFar`); `falloff` says how fast they thin out with depth, `perScreen` how many are on a Full HD screen fully zoomed out;
  - a faint painted nebula at the very back, standing still (`06-art-style.md`);
  - planets and Sun (the sky, `03-universe-zones.md`), parallax ×0.01 as they look: 200 cells of flight or the whole zoom shift them about 10 pixels or less on a Full HD screen; the stars never move (one art pixel each, a few plus-shaped glints).

### Camera
- Perspective camera above and a little behind the ship, about 24° from straight down, fixed height, **north up** (the ship model turns freely).
- Zoom by mouse wheel, trackpad or two-finger pinch: `notches` wheel steps lead from fully out to fully in, each gliding there in `settle` seconds (a stream of trackpad steps is held to `wheelRate` a second); the pinch follows the fingers one to one. The game starts fully zoomed out (`zoomMax`, `data/camera.json`); the closest zoom follows the flown ship: its `length` (`data/ships.json`) fills `fill` of the screen's height, recomputed when another ship is boarded (the zoom is clamped into the new range). The camera keeps the ship (drawn `heights.player` up) on the middle of the screen at every zoom. Over a screen frame or a button nothing zooms.

### Flight
- Top-down, arcade-Newtonian: velocity eases toward the wanted velocity, light drag, so the ship drifts and settles.
- Wanted speed = top speed, or distance × `approach` near the point, so it slows without overshoot. Closer than `arrive` px it has arrived. The nose follows the velocity.
- Top speed = fitted engines' thrust ÷ the class's mass (`01-ship.md` → Engines): no engine, no flight. A move order to a ship with no engine is refused with a line ("No engine fitted: this ship cannot fly.", `flight.json` `noticeSeconds`) and a course in progress ends when the speed becomes 0. Without the Fit feature a ship flies at its class's speed with a standard M1 engine in every slot (`ShipSpeeds`).
- Distances and speeds are Full HD pixels; 20 px = one grid cell, the Sim's unit.
- No heat to manage on the ship. A thruster burns an engine flame that grows with thrust.
- Controls (point to move, WASD): `07-ui-controls.md`.

### Jumps between systems
- **The jump drive** is the pilot's, not a module: owned once, it works in every ship (saved as `pilot.jump`). Past Mars gives it: Missions says the event its data builds, `data/jump.json` `giveEvents` names the events that give it, and Jump's gift system runs after Missions (events live one tick; a loaded save with the mission done gets it again). The Debug menu's "Jump drive" still does too.
- Inside a neighbour's arc of the jump ring (`03-universe-zones.md` → Jumps) a panel shows at the bottom centre (over the daily reward's panel when both show: `HudSlots.Bottom`): the HUD's hexagon key (an arrow in its middle, toward the neighbour), "Jump to" and the neighbour's name, and what it costs (one cell, how many the store holds). Press Jump (no pick: the arc says where); the key shows a stop mark, ten lights fill over the charge-up (`chargeSeconds`, 10 s), and the card opens to the right for the seconds left, one big number that swells with every second and harder in the last three. A hit on the ship (a laser or a rim rock), leaving the arc or a second press cancels it.
- **The launch rail** (`JumpCharge.cs`): while it charges, the drive lays a rail of light in the world under the ship, toward the neighbour. Ten pairs of clamps close one after the other, stern first, together with the panel's ten lights; lines of light run past the ship ever faster and the stern glows brighter. In the last three seconds a pulse runs down the rail with every beat. A cancelled charge snaps every clamp in two: the pieces turn red, tumble away and go out in about a second. When the jump is done the rail stays where it is, whole, and the ship races down it into the flight.
- On a keyboard **J** presses that key. The Map's System level shows the ring and its arcs, each with the name of the system it leads to.
- A press that does nothing says why in an amber line at the top for `noticeSeconds` (3 s), as the other refusals do: no drive (the Map's words, "No jump drive yet. Earth sends none."), not in an arc, no fuel cell; a cancelled charge says why too.
- At the end one fuel cell leaves the lab's store (Core `Cells`), the clock stops and **the ship flies there** (`flySeconds`, 10 s: 3 s speeding up, 3 s slowing down; `JumpFlight.cs`). The HUD goes, the camera rises until the ship is a point of light with a long trail, the planets of the old system fall behind, stars stretch into lines and whole suns pass below, then the camera comes down on the new system. The way is numbers (`JumpPath.cs`), so half way the game is saved and built again in the next system and the picture goes on from the same second; when the next system cannot be built the flight ends and the game goes on here. Nothing happens to the ship until it stands there: the clock starts again on arrival, the ship standing in that system's arc that faces back at 0.9 of its radius. Cargo, cells, the ship and everything else stay; the achievements count the jump.
- **Crossing a black hole:** "A pulse in the Fence" gives the crossing (Missions says the event, `data/jump.json` `crossEvents` names it; not saved, a loaded game gets it again like the drive; no drive needed). A system's `hole` (`systems.json`: `to`, `radius` 15 cells, the middle of the circle; `free`: no cell) is read by `Travel.Hole`. **The hole asks first:** with the crossing and a cell, the ship within `warnFactor` (2.5) radii of the hole gets one question per approach, "Hole ahead: Cross to The Swallow?" (Cross / Not now; `jump.confirmcross`, `jump.notnow`; Sim state `Asking`, `Armed`, not saved). **A hole with a way on** (`on`: `to`, `technology`; the Swallow) asks "Which way?" once the pilot owns that technology, with a key for each system (`jump.confirmon`); the way on always costs a cell, and without one its key is dark. The arm ends when the ship leaves that ring; unarmed, the hole says "The hole waits. You have not agreed to cross." once per way in and asks once more there. When the armed player's ship (nobody else) comes into the hole it begins a **10 s crossing** (`crossSeconds`) that nothing stops: no hit, no press, no flying out; only the ship's loss (`lossEvents`) ends it, with no cell spent. At the end one cell is spent (none on a free way), `jump.done` leads to the hole's system and the game is saved and built there at its start point, the way a jump arrives. Without the crossing the hole says once, per way in, "The hole pulls at your ship, but it knows no road through yet."; with no cell it says the jump's words. The 10 s look is `lookCross` in violet and amber (LENS).
- **Earth and back** (a big skill, `08-progress.md` → Skills): the same charge without an arc, from the Map; the ship's loss ends it, and a black hole's question waits until it is over.
- Sol has an arc to the Narrows and one to the Shallows (both built); the picture (`out/unity/jump.png`) and the tests of the panel use a made-up neighbour.

### Saving
- The game saves on the device every 15 s while playing, when the page or app is left, and at quit (`12-save.md`). There is no "home": you get back by flying or by dying.

## Planned
- **Crossing a black hole** is a 10 s tunnel of warping space, never skippable (built: 10 s, its look as above).
- **Fuel cells** are yours, not the ship's: they sit in the lab's cell store (4 at the start, 100 at the top level), bought at stations or crafted from gas (`10-lab.md`). Gas is everywhere, so you can never get stuck.
- **System effects** on flight: Heat lowers top speed 30% (`03-universe-zones.md`).
