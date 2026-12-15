# §ui — UI & controls

Landscape only (phone + desktop). Lists: `design/gdd-data.js` → `ui.movement`, `ui.hud`, `ui.controls`, `ui.screens`.

## Movement: point to move (decided)
- The ship flies to a **place**, never "in a direction" (like Diablo).
- **Hold** finger / left mouse: the destination keeps following the pointer, so it feels like steering. Camera keeps the ship centred.
- **Tap / click**: fly to that spot and stop. Releasing a hold = last point becomes the destination.
- The flight is never drawn: no destination marker, no course line, no circle under the pointer or around a clicked ore.
- **WASD** on a desktop, next to point-to-move (decisions 2026-12-15): W flies up the screen, A left, S down, D right, two keys a diagonal (no faster). It is the same move command a tap sends (a point `data/flight.json` `keysReach` cells ahead that way), so any key replaces a tap's target and stops a walk to a rock; let go of every key and the ship coasts to a stop like it does arriving at a tapped spot. Ignored while a text field has the keys. Code: `Features/Flight` (`KeySteer`, `FlightKeys`).

## Fighting
- **Click / tap any other ship** (a tap on or under your own ship flies there): four corner brackets round it on the screen say who it is (decisions 2026-12-13; the ally green is the GUI's `Palette.Ally`, the others in `data/beam.json`; round 3 pick "Corner brackets"): green your own (company) and friendly pilots (their rank and call sign are on their own tag), grey neutral (a calm crew), orange hostile (angry), red under attack or attacking you. A ship you may fight is also focused: its name and two thin bars, shield over HP, above the brackets. A click in empty space drops the marker and is a move.
- **Double-click / double-tap:** the lasers start burning beams at it (1 s on, 0.2 s off, `04-combat-death.md`). Again: they stop. Focusing another ship also stops them.
- **Turrets turn toward the target** on their own, on every ship. The ship itself keeps heading where it flies.
- A ship you hit gets angry and follows you until you have been `shipRules.enemyForgets` away for `forgetSeconds`. It does not flee or give up earlier. Only that ship: its neighbours stay calm (Krett packs are the one exception, `09-world.md`).
- Click an ore or a wreck to pick it up; the ship flies to it when needed. With a full hold the cargo row turns amber with hazard stripes running through it, "HOLD FULL" shows under the ship, and a rock reached anyway is refused: its corners blink red (`data/mining.json` full, fullSeconds). A tapped rock gets **four orange L-shaped corners** round it on the screen, nothing else (they snap in, stay while it is the target and vanish when it is picked up); a rock waiting in the queue gets dimmer corners (`data/mining.json`).

## GUI
Flat dark glass with thin cyan light (decisions 2026-12-12 "GUI style"). Colours, letters, parts and the reasons: `docs/design-system.md`.
- **GUI unit (GUI only; the world is 3D):** a Full HD screen is 960 × 540 units, so 1 unit = 2 real pixels; other screens a whole number of real pixels a unit from the **real** pixels of the device (CSS size × devicePixelRatio), times the GUI factor (`data/graphics.json`: smaller on a desktop). No zoom.
- Phones keep the unit and get larger parts and text (`big`).
- Top left: one glass panel with the level's hexagon (its rank: the star class and its steps on an orbit, data/ranks.json; the level's number; XP as light along its edge) and the stat rows HP, shield, energy, cargo (icon, slanted bar, value/max inside; a hit flashes the edge and leaves a pale lag that drains, a repair runs chevrons and a soft light, a full hold turns amber with stripes: no jumping numbers); under it Lode (a purple crystal) and Antimatter (a cyan ring).
- Bottom right: an achievement slides in, waits and leaves. On web the corner itself belongs to the HTML fullscreen button (40 px, 12 px from the edges): the achievement sits above it.
- Top right: the hexagon map. It shows only ships (green = friendly, grey = neutral, orange = aggressive) and the station as a large grey disc, no resources.
  The place name is below it in the zone colour, the map's rim too (green = peaceful); "Docked" under it over a station. Clicking the map opens the galaxy map (a placeholder screen until it is built).
- The side of the map's rim that faces the station is light blue (not while you are over the station).
- **Menu:** one row of hexagon keys left of the map, each an icon over its name. Always Fit (the hull plan), Lab, Missions and Settings (the gear: its sections Graphics, Achievements, Account, Debug are tabs along the top, each one scrolling list); over a station also Trade (sell cargo, buy modules) and Garage (board or buy a ship), in amber, on the left of the others: the row ends at the map, so keys that come and go are added on its left and the others never move (decisions 2026-12-14). Pointing at one says what it does. Every new menu goes there.
- **Screens** (Fit, Lab, Missions, Achievements, Trade, Garage, galaxy map): what each one shows and how it works is in `design/gdd-data.js` → `ui.screens`, shown in the design doc under §ui → Screens. Fit shows the 3D interior of one deck (seen nearly from above, `data/fit.json` `viewAngle`, 80 degrees above the horizon) with the modules on its grid cells (Deck and Hull keys at the left, the numbers across the top, the modules owned as pictures at the right); the Lab is a picture of the ship too: it opens zoomed from the whole ship onto its lab (about 0.6 s, the camera tilting to 40 degrees), with a plate on every machine.
- **Debug → Load test** (decisions 2026-12-15; a debug tool, in every build until the store release): makes the Sol world 2, 4, 8 ... times as full (more ore, pilots and traffic, made by the real spawners, never saved, inert and never fought) while the frame rate holds the target (`data/loadtest.json`: 60 fps within a tolerance of 95%, judged every 3 s, the step narrowing each time the direction turns), settles and keeps that load; Stop puts the normal world back. A card bottom left reads fps, triangles, draws, ships, ore and ×N. Where the build has no profiler counters (release web) triangles and draws are estimated from the visible renderers and shown with a "~"; where nothing can be told they read N/A, never 0.
- **Camera zoom (decided 2026-12-11):** the player zooms the flight view with the mouse wheel and a two-finger pinch, between limits in `data/camera.json` (1 = how the game starts; the angle stays). Over a screen frame or a button nothing zooms; two fingers on the world steer nothing.
- **Phones:** a button that is tapped is at least `data/hud.json` `phoneTapMin` (56) units high: the menu keys (64), the map, the Close key of a screen. Screens open from the menu; Achievements is a section of Settings (so do the Lab and Missions when the game has not their features). A dot on a menu button means news: the Lab's shows while something finished that its screen has not shown, the Missions' while the ship is at a station where an order it has cargo for can be handed in. The order tracked by Missions shows as a line under the status block ("Night shift  120/300 Iron"). Taps on the GUI never fly the ship.
- No virtual stick, no action buttons.

## Starting the game
Play first: the game starts at once and saves on the device. Signing in only copies the save to the server for other devices (the `CloudSave` feature); between devices the newest copy wins, silently.
The game never asks you to make an account; you find it in Settings → Account.
No title screen: the game opens straight into flight. Only an HTML loader covers it until the core pictures are loaded (it may be see-through).
**Account** (Settings → Account, over the running game): signed out it says "Saved on this device" (and when the last cloud copy was made) with Sign in and New account; signed in the nickname is the largest thing, with the last cloud copy, Sign out, Sign out everywhere, Change password and Delete account (asks for the password; cannot be undone).
Forms are a label beside each field, one action, Back, and the server's message under the fields. An account is a nickname and a password (Google later, board card `google-signin`); no email, so a forgotten password cannot be recovered (`docs/security.md`).

## Other modes
- Map: full-screen star map (Universe, Galaxy, System levels; `03-universe-zones.md` → Map). Opens only from a press on the small map.
- Station: Trade · Garage. Contracts are in Missions → Contracts. Repair is automatic and free (`04-combat-death.md`).
