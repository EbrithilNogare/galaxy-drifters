# §ui — UI & controls

Controls, the HUD, the menu, the screens, phones and starting the game. Numbers: `data/hud.json`, `graphics.json`, `camera.json`, `flight.json`, `mining.json`, `beam.json`. GUI look and reasons: `docs/design-system.md`. Code: `Features/Hud`, `Features/Settings`, `Core/View`.

![HUD on a phone](../../design/renders/gdd/hud-phone.webp)
![Settings](../../design/renders/gdd/settings.webp)
![Account](../../design/renders/gdd/account.webp)

## Built
Landscape only (phone and desktop); the Android and iOS builds turn between landscape left and right and never to portrait (`ProjectSetup.Landscape`), and the GUI keeps in the safe area (`Screen.safeArea`: no key, bar or text under a rounded corner, a notch or the gesture bar; `UiRoot` insets `Art`, marks that follow ships and rocks and the dimmed backdrop use `Full`, the world stays full screen; web and desktop have no inset).

### Movement: point to move
- The ship flies to a **place**, never "in a direction". **Hold** a finger or the left mouse: the destination follows the pointer (steering). **Tap or click**: fly to that spot and stop. A tap on or under your own ship flies there.
- Nothing is drawn for the flight: no marker, no course line. Only the Map's System level shows the course.
- **WASD** on a desktop (`Features/Flight` `KeySteer`): W up the screen, A left, S down, D right, two keys a diagonal (no faster). It sends the same move command as a tap (a point `keysReach` ahead), replaces a tap's target and stops a walk to a rock; with no key held the ship coasts to a stop. Ignored while a text field has the keys.
- No virtual stick, no action buttons.

### Fighting
- Click or tap another ship: four corner brackets say who it is: green your own and friendly pilots, grey neutral, orange hostile (angry), red under attack or attacking you. Every ship in view has one label over it, drawn by the same code (`Core/View/ShipLabels`): its name always (a friendly pilot's in green, smaller, after its rank as the player's star badge or its level), the tag (Passive, Hostile, In combat) under an enemy's name, and an Alert enemy (it has seen you in a hostile zone and is about to attack) a blinking "!" pill beside the name. Shield over HP, two thin bars, join the label only of the focused ship (any ship you click, or the one you fire at). Labels and brackets are small world-space canvases in the 3D scene, turned to the camera and scaled to one size on the screen, standing clear of the hull, so they move with the ship and do not shimmer. Click in empty space drops the marker and moves.
- Double-click or double-tap: lasers burn beams at it; again: stop. Focusing another ship also stops them. Turrets turn toward the target on their own; the ship keeps heading where it flies. In a station's safe zone (or a zone that locks weapons) a double-click only focuses the ship, and "Weapons locked: station safe zone" shows at the top for `beam.lockedSeconds`; guns that were firing stop when you cross into it.
- Combat rules: `04-combat-death.md`.
- Click an ore or a wreck to pick it up (`02-resources.md`). A tapped rock gets four orange L-shaped corners.

### HUD
Flat dark glass with thin cyan light.
- **GUI unit:** a Full HD screen is 960 × 540 units (1 unit = 2 real pixels); other screens a whole number of real pixels from CSS size × devicePixelRatio, times the GUI factor (`graphics.json`). No zoom of the GUI.
- **Top left:** one glass panel: the level hexagon (rank star class, steps on an orbit, level number, XP as light along the edge), rows HP, shield, energy, cargo (icon, slanted bar, value/max). A hit flashes the edge and leaves a pale lag; a repair runs chevrons; a full hold turns amber with stripes. Under it Lode (purple crystal) and Antimatter (cyan ring). The tracked order shows as a line under it ("Night shift 50/115 Iron"); when its open step is in another system it ends with the way, " - 4 jumps, 4 cells" (", have 1" when the store holds fewer cells).
- **Top right:** the hexagon map: only ships (green friendly, grey neutral, orange aggressive) and the station as a grey disc. The place name below in the zone colour, the rim too; "Docked" over a station. A click opens the Map screen on your system.
- **Rim warning (top middle):** from 88 % of the system's radius a small amber glass pill, "Edge of the system: asteroids beyond"; beyond the rim a red one that pulses, "Asteroid storm: head back", and two red chevrons on a ring round the ship (in the 3D scene) pointing to the star (`rim.json`, `03-universe-zones.md` → The rim).
- **Bottom right:** an achievement popup for a few seconds, above the web build's fullscreen button and the panels at the bottom, so it never covers a fight.
- **Menu:** a row of hexagon keys left of the map, icon over name: Fit, Lab, Missions, Settings (gear); over a station also Trade and Garage in amber at the left end. New keys are added on the left. A dot on a key means news (Lab: something finished; Missions: an order can be handed in here).
- **Settings** has tabs: Graphics (preset Low/Medium/High/Ultra/Custom, anti-aliasing, quality, glow, GUI scale; kept on the device), Achievements, Account, Debug (every build until the store release: model viewer, FPS overlay, test buttons, Load test, Antimatter +).
- **Screens** (Fit, Lab, Missions, Trade, Garage, Map) are full-frame glass over the world. Fit, Garage and Lab show 3D pictures of the ship, drawn as a picture on the GUI; they cover the beam. The Garage also opens by itself after a ship is lost (`04-combat-death.md`).
- **Trade** shows the Pedestal hall (`place_trade`) as a 3D picture behind its GUI, Lode and Antimatter top right. Buy: the station's list of the chosen mark (a key per mark when it sells several) stands on the eight pedestals as the modules' models; each plate shows name, mark and price (red when the Lode is short); a press on a module, pedestal or plate opens a pop-up (what it does, size, price, owned or missing, Buy, Close). Sell and Cells are panels over the hall.
- **Missions** (Active tab): the chosen order is a briefing of five blocks in a fixed order, each with its heading and "None" when empty: Situation (sender, relay delay, Earth's words), Mission (steps, progress), Conditions (time limit, zone, level), Support (best ship, where to hand in, then one line for each need of the ship: what it asks, what you have, OK / MISSING / CANNOT, and the way out), Payment (Lode, XP, technology, "???" while secret). Buttons Hand in, Set course (always opens the Map on the order's flag; it also points the ship only when the step is in the ship's own system), Track, Drop sit under Payment. Every order row (Active list, Contracts table) carries one chip in words: READY, 1 FIX (n FIX) or SHIP CANNOT; it only warns. A Deliver contract's row says "Deliver 300 Cobalt", its route "Earth Station > The Shallows" (a phone, with no route column, shows "> The Shallows" after the chip), "-" against the market; its first key reads Load, then Hand over.
- **Missions on a phone** (the thumb deck): the tabs are a rail of keys on the left. Active shows one order as a card (title and READY / FIX chip fixed on top, then one line with the first thing to fix and one with the payment, cut with ".." when long, the payment line dropped first when the scroll would get under four lines; the five blocks at size 2 scrolling under them, a thin bar shows the place) with the next card peeking in at the right edge (on the last card, the one before at the left) and small dots under it. A sideways swipe or a tap on the peek moves to another order (the dots show the place; a tap on one works too, but they are no key).  Hand in, Set course, Track and Drop are one row of keys across the bottom, always in sight; a refusal is written over them. Contracts keeps its table (the chip under the job; a row opens under itself with its keys under the words, and scrolls into view), Done wraps its words and scrolls. No text under size 2, every key (the dots apart) at least `phoneTapMin` high.
- **Map** (Galaxy level): flags for orders, chips All / Collect / Deliver / Hunt / Find on top, the plate of a system (a solid hex plate beside the star, small plates for its facts, Jump and orders on it; at size 2 on a phone, keys at least `phoneTapMin` high; `03-universe-zones.md` → Map screen). A flag's press area is at least `phoneTapMin` high.
- **Zoom** the flight view with wheel or pinch (`camera.json`): it starts fully zoomed out and stops, closest, where the flown ship's length fills `fill` of the screen's height. Over a screen frame or a button nothing zooms; two fingers on the world steer nothing.
- **Phones:** same unit, larger parts and text. Anything tapped is at least `phoneTapMin` (56) units high. Taps on the GUI never fly the ship.
- **Debug → Load test:** doubles or halves ores, pilots and traffic until the frame rate holds `loadtest.json`'s target; a card reads fps, triangles, draws, ships, ore, ×N. Not saved.

### Starting the game
- No title screen: the game opens into flight at once (an HTML loader covers it while pictures load). It saves on the device.
- The game never asks for an account. **Settings → Account:** signed out says "Saved on this device" with Sign in and New account; signed in shows the nickname, last cloud copy, Sign out, Sign out everywhere, Change password, Delete account (asks the password), Restore older copy. An account is a nickname and a password; no email, so a forgotten password cannot be recovered (`docs/security.md`).
- Signing in copies the save to the server for other devices; the newest copy wins, silently (`12-save.md`).

## Planned
- **Skills, jumps and other keys** join the menu row on the left as their features arrive: Skills (M7), jump key on the Map card (M6).
- **Intro film** (30–60 s, skippable) before the first flight (`09-world.md`).
- **Google sign-in** (board card `google-signin`).
- Paints chosen in the Garage (`01-ship.md`).
