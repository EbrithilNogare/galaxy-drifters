# §ship / §build / §modules / §power — Ships & fitting

The 11 ship classes, the modules, fitting, power and the garage. Numbers: `data/ships.json`, `modules.json`, `marks.json`, `categories.json`, `fit.json`, `start.json`, `garage.json`. Code: `Features/Fit`, `Features/Garage`, `Features/Paints`.

![Fit screen](../../design/renders/gdd/fit.webp)
![Garage](../../design/renders/gdd/garage.webp)
![Max Fighter](../../design/renders/spec/maxf_q.webp)

## Built
### Ship classes
- 11 classes: Nano, Micro, Mili, Mid Speed, Mid Transporter, Big Speed, Big Transporter, Max, Max Speed, Max Fighter, Max Transporter.
- A class fixes: floors, inner grid (w × h), engine slots, laser slots, hull HP, mass, length, price and the player level needed. No class has speed or cargo of its own: both come only from modules.
- Every class is a Blender 3D model built by the recipe (`06-art-style.md`). Seen from above, the model is the plan of the grid.
- You fly one ship, own at most one of each class. A new game owns the Nano.
- **Paint:** each owned ship wears a paint (`ships[].paint` in the save, Silver Green (`steel`) at first): see Paints below.

### Three places for modules
- **Inner grid:** Shield, Generator, Cargo, Repair Bot, Pickup Booster. Modules may be turned. An alien module may be no rectangle (`cells` in `modules.json`): the Krett **Prism Plate** is an L of three cells with two ways round, and another module may stand in its corner; the Wenna **Web Spinner** is a bar of three, their **Silk Cargo** a T of four that holds twice as much as Cargo of its size (its technology comes from the mission Slowly, in Wehla); the Oolm **Lightless Drive** a Z of four (its technology comes from Lights off) and their **Budding Bot** an L of four; the Tesk **Vault Cargo** is a plus of five, with room for small modules in its corners, and their **Ledger** a U of five. A module is put by the first cell of its `cells`, the plus by its middle.
- **Engine slots:** below the bottom row of each floor, not part of the grid. Only Thrusters. A thruster flame shows only on a slot with a module.
- **Laser slots:** on the outside, only lasers (Pulse, Heavy, and the Krett Shard Laser). Each slot is a hexagonal mount on the model (anchor `laser_<n>`) and shows the gun model of its module, nothing when empty.

### Fit screen
- The real 3D model seen nearly from above (`data/fit.json` `viewAngle`, 80°). The ship lies with its nose to the left and fills the width of the view, unless its height runs out first. Keys at the left, top down: Hull, then the highest floor down to 1 (a one-floor ship: Hull, 1); never lower than a finger's tap on a phone.
- **What is yours is lit.** Everything on the ship that you cannot change is dark, with a little of its colour left (`data/fit.json` `restLight`, `restColour`). The grid of the deck in view has a bright cyan frame, every engine place a green-blue one and, on the Hull page, every laser place a red one; an empty place has a plus. Fitted modules and thrusters keep their full light.
- A deck is the hull cut open above that floor, with the modules on its grid cells. The Hull view is the outside, with the laser slots. Engine slots are fitted from the deck view.
- The list at the right is grouped under Inner, Engines, Lasers, each module its real 3D model with its mark and copies free; in hand off the ship it is that same picture at the same size. The pictures are drawn once when the screen opens, at the screen's resolution, and released when it closes. One pointer state machine (`Features/Fit/View/FitInput`: idle, pressed, dragging) serves list and ship, mouse and touch: drag a module onto a cell and it snaps, red or green shows if it fits. A click on a fitted module picks that exact module (the ray meets its real model, whatever cells it covers) and takes it out; a click on a list module takes it in hand, a click on a place puts it there. Dropping on a fitted module swaps them.
- A dragged fitted module is hidden where it stood, so it is never in two places; dropped off the grid (empty space or the list) it is taken out, dropped on a place the rules refuse or on its own it goes back, and a second finger or the pointer leaving the window cancels. A module from the list dropped off the grid does nothing. In the list a mostly vertical move scrolls, a horizontal one drags. Where the pointer is comes from one pick function, so a later true 3D drag swaps only that.
- Fitting works anywhere except in combat. It never refills shield or HP. A change that would leave no room for the carried cargo or a contract's goods is refused; a hold that is already too full refuses only what makes it smaller.
- Rules in C#: `Features/Fit/Sim/FitRules`.

### Modules
- 8 kinds (`data/modules.json`): Shield, Generator, Cargo, Repair Bot, Pickup Booster (inner); Pulse Laser, Heavy Laser (outer); Thruster (engine).
- Marks M1–M4 (`data/marks.json`): each needs a player level. Shield, Generator and Cargo grow with the mark: 1×1, 1×2, 2×2, 2×2 (the 1-wide Nano takes them only up to M2). The rest stay 1×1.
- Every mark gives more per cell. Models: `11-models.md` → Gear.
- Effects: Shield (points, recharge), Generator (power and battery, below), Cargo (hold), Vault Cargo (hold, as much for each cell as Cargo of its level, and kept when the ship is lost: `04-combat-death.md` → Ship loss), Ledger (sells cargo away from a station: `02-resources.md` → Selling and money), Repair Bot (hull repair faster), Pickup Booster (`out.pickup` × the mark's multiplier = percent faster: the ship takes a rock or wreck from (1 + percent) times as far away, so it stops earlier, and the break-up takes 1 ÷ (1 + percent) of `data/pickup.json` `breakSeconds`), lasers (damage, reach grows with mark), Thruster (the only source of speed: thrust ÷ the class's mass; see Engines below).
- **Buying** (`Trade`): price = module price × mark price. A mark needs its player level, and M3/M4 need 2/5 module parts from the lab. M3 and M4 also cost the ore from the cargo and the salvage listed in `modules[].needs` (`data/modules.json`): the Buy list dims an offer that lacks any and says what is missing ("Missing 50 Titanium, 6 Scrap"), a press is refused until it is there, buying takes it. Selling back pays half the price, only for copies not fitted.
- **Models:** an M4 Shield, Generator and Cargo show their own `module_<kind>_2x2_m4` model on Fit and in the module list (`ModuleKind.ModelOf`).
- Every station's shop (`data/shops.json`) sells eight different modules, one of each type (the Cloak and the Mining Robot come with their skills), each at one mark. Earth sells all eight at M1 and never more; each far station of the Milky Way adds one or two M2; the Kilns add M3 and more M2; M4 is sold nowhere yet.

### Engines
- **No engine, no flight.** A class has no speed of its own: top speed = the sum of the fitted Thrusters' thrust ÷ the class's `mass` (`data/ships.json`), in Full HD px/s; an empty ship has speed 0. Masses are set so that no ship is slower than the free Nano except the Transporters, and each role gets faster with its size. Cells a second with an M1 Thruster in every slot: Nano 8, Micro 8.5, Mili 9, Max 9.5, Max Fighter 11; Mid Speed 10.7, Big Speed 12, Max Speed 14.1; Mid Transporter 6.5, Big Transporter 5.7, Max Transporter 5.
- Thrust grows by its own `factors` per mark (`data/modules.json`: 1 / 1.2 / 1.4 / 1.7, one number per mark, first 1, never falling), not by the marks' general multiplier: thrust is the whole speed, so M4 is x1.7 (Nano 272 px/s), not x3.2. No other module has `factors`.
- Code that needs the speed of a class with no fitting (pilots, enemies, the system's size, flight without the Fit feature) asks `ShipSpeeds`: the class with a standard M1 Thruster in every engine slot and its `npcMass` (else `mass`), so the player's speeds can change without anybody else's.
- **Never stuck:** the last Thruster you own cannot be sold; a save that owns none gets one M1 Thruster; fitting works anywhere outside a fight, so an empty ship is fitted where it stands (a bought Mili waits docked); Fit warns "No engine fitted: this ship cannot fly." and a move order to a ship with no engine answers with the same line.

### Power
- Fit shows power made vs needed and the ship's battery. Built-in power = 2 + 1 per engine and laser slot, plus a built-in battery; a Generator adds more (`data/fit.json`).
- Modules draw power only in a fight (hit in the last 10 s, or own guns firing). The battery covers what the generators cannot make (needed − made, per second); outside a fight it charges with everything the generators make. With an empty battery in a fight modules run at power made ÷ needed, never below `fit.json` `minPower` (25%): laser damage, the whole speed (it is all thrust) and shield recharge slow, nothing else (never shield points, HP or cargo); a Nano with its modules does not drop below about 71 px/s at M1 (`minPower` alone would be 40). The HUD energy row shows the battery. Not saved: a session starts with a full battery.

### New game
`data/start.json`: the Nano with Shield, Generator and Cargo in its three inner cells, a Thruster and a Pulse laser, and 500 Lode.

### Garage and shared modules
- The Garage (needs a station) boards a ship you own or buys a class for its price once your level reaches the class's (`data/ships.json`). The ship you leave waits there, repaired. Boarding is refused when the cargo aboard (a contract's goods too) is more than the other ship holds as it is fitted; a ship boarded for the first time takes your own ore along, though it has no Cargo module yet: nothing more fits in until it has.
- The screen is the Dry dock (`place_garage`, `11-models.md`): the class shown stands on four cradles at its real size (a Max Transporter fills the dock, a Nano sits small), turned front-left 3/4. Three monitors on the back wall: the class against the ship you fly, a row each for HP, grid (how many cells), engines and laser slots (your ship's number, an arrow, the new number large, green where it is better and red where worse, and the change at the end), what it is (name, size, role, state, length, level), your hangar. The strip along the bottom picks a class; the deal card holds name, state, price and the key (Flying, Board, Sign and pay, Repair). On a screen too small to read the monitors the deal card also compares HP, grid and engines.
- A ship lost in a fight stays yours to repair for 10% of its price (`data/garage.json` `lostShare`), no level needed: the key reads Repair and the Garage opens on the lost ship by itself (`04-combat-death.md` → Ship loss); a lost ship stands dark in the dock. The Sim repairs at once; the dock's robots then work `repairSeconds` (5): two arms sway behind the ship, two drones leave their places to weld over the hull (sparks), and the ship turns whole from its nose to its tail; no number, no countdown. It never holds anything up: boarding, other classes, closing the screen and flying away all work meanwhile, and a rebuild of the screen goes on from where it was. The free Nano is always yours.
- Each class keeps its own setup, even when not owned.
- One owned module copy may sit in the setups of many ships, but one ship cannot use the same copy twice. A module is bought for good: nobody takes it back.
- Nothing is mandatory: an empty ship flies. No bridge, no walking inside.

### Paints
- `data/paints.json` (names, colours, prices): eighteen pairs of a colour and an accent. Silver Green is free; seven are bought for Lode (Work Yellow, Royal Blue, Black Ice, Pearl Violet and Black Gold at every station, Fern at the stations of Ember Reach and Cocoa Cream only at Folio Station in Setik, `only`); two belong to side stories (Raspberry, won by finishing the Wakeful one, `08-progress.md`; Ultraviolet, the Hush's); two an achievement gives (`from`: Tangerine for Prospector, Snow Orange for Too many to count); six a whole kind of achievements gives (Ember Rust for Mining, War Red for Fight, Admiral for Fleet, Lagoon for Travel, Mint Letter for Missions, Old Ivory for History). A paint is owned for all your ships (saved, `12-save.md`) and worn by one ship at a time.
- A paint recolours the outside channels `paint_1` (colour) and `paint_2` (accent), and the roof takes a dark shade of the colour; frame, pipes and vents stay dark. The shades are worked out in the game (`06-art-style.md`). NPC ships, crews and aliens keep their own colours.
- **The paint wall** stands at the right of the Garage's dock: every paint is sprayed on a dark board, a ragged splash in its colour with drips, and a wide stroke of its accent across. A green lamp means it is yours, a yellow tag that it is for sale, a bar with a lock that it is not earned yet. There is room for 18: three rows of four, and two more columns beside them. A press on a splash only shows that paint on the ship in the dock, owned or not (a frame of light goes round it); picking another ship or leaving forgets it. The monitor on the wall over it says its name, its state, both colours and its price or how to earn it (on a phone too small to read it, the deal card says it while a paint is tried on); its key does the deed: Paint (the ship you fly, at a station, never in a fight) or Buy paint (at a station). Commands `paint.buy:<id>`, `paint.set:<id>`.
- Paint prices are a gap filler (`08-progress.md`): the year plan counts the steps that buy them, not their price.

## Planned
- **The Hush's paint:** Ultraviolet is in the data and shown locked; the fourth mission of the Hush thread (`09-world.md`) will give it, in the Halo.
- **More alien modules** (`09-world.md`): a third each for the Oolm, Tesk and Umbra, bought at their home systems for Lode plus their drop.
- Shops for M4, only at far stations.
- The ship sizes of Nano to Mid Transporter and Max came from the user; the others and all prices from Mid up are first AI values, to be tuned with `node tools/balance.js`.
