# §ship / §build / §modules / §power — Ships & fitting

The 11 ship classes, the modules, fitting, power and the garage. Numbers: `data/ships.json`, `modules.json`, `marks.json`, `categories.json`, `fit.json`, `start.json`, `garage.json`. Code: `Features/Fit`, `Features/Garage`.

![Fit screen](../../design/renders/gdd/fit.webp)
![Garage](../../design/renders/gdd/garage.webp)
![Max Fighter](../../design/renders/spec/maxf_q.webp)

## Built
### Ship classes
- 11 classes: Nano, Micro, Mili, Mid Speed, Mid Transporter, Big Speed, Big Transporter, Max, Max Speed, Max Fighter, Max Transporter.
- A class fixes: floors, inner grid (w × h), engine slots, laser slots, hull HP, cargo, speed, mass, length, price and the player level needed.
- Every class is a Blender 3D model built by the recipe (`06-art-style.md`). Seen from above, the model is the plan of the grid.
- You fly one ship, own at most one of each class. A new game owns the Nano.
- **Paint:** each owned ship stores a paint id (`steel`); nothing changes it yet.

### Three places for modules
- **Inner grid:** Shield, Generator, Cargo, Repair Bot, Pickup Booster. Modules may be turned.
- **Engine slots:** below the bottom row of each floor, not part of the grid. Only Thrusters. A thruster flame shows only on a slot with a module.
- **Laser slots:** on the outside, only lasers (Pulse, Heavy). Each slot is a hexagonal mount on the model (anchor `laser_<n>`) and shows the gun model of its module, nothing when empty.

### Fit screen
- The real 3D model seen nearly from above (`data/fit.json` `viewAngle`, 80°). Keys at the left: one per floor, and Hull.
- A deck is the hull cut open above that floor, with the modules on its grid cells. The Hull view is the outside, with the laser slots. Engine slots are fitted from the deck view.
- Drag a module from the list at the right onto a cell: it snaps, red or green shows if it fits. A click picks the module under the pointer. Dropping on a fitted module swaps them.
- Fitting works anywhere except in combat. It never refills shield or HP. A change that would leave no room for the carried cargo is refused.
- Rules in C#: `Features/Fit/Sim/FitRules`.

### Modules
- 8 kinds (`data/modules.json`): Shield, Generator, Cargo, Repair Bot, Pickup Booster (inner); Pulse Laser, Heavy Laser (outer); Thruster (engine).
- Marks M1–M4 (`data/marks.json`): each needs a player level. Shield, Generator and Cargo grow with the mark: 1×1, 1×2, 2×2, 2×2 (the 1-wide Nano takes them only up to M2). The rest stay 1×1.
- Every mark gives more per cell. Models: `11-models.md` → Gear.
- Effects that work today: Shield (points, recharge), Cargo (hold), Repair Bot (hull repair faster), lasers (damage, reach grows with mark), Thruster (speed = class speed + thrust ÷ mass).
- **Not wired yet:** the Pickup Booster has no effect. The Generator only adds to the numbers Fit shows.
- **Buying** (`Trade`): price = module price × mark price. A mark needs its player level, and M3/M4 need 2/5 module parts from the lab. Selling back pays half the price, only for copies not fitted.
- Earth Station sells what `data/shops.json` lists (M1 and M3 sets today).

### Power
- Fit shows power made vs needed and the ship's battery. Built-in power = 2 + 1 per engine and laser slot, plus a built-in battery; a Generator adds more (`data/fit.json`).
- Only shown: modules do not slow down yet, and the HUD energy row reads full.

### New game
`data/start.json`: the Nano with Shield, Generator and Cargo in its three inner cells, a Thruster and a Pulse laser, and 500 Lode.

### Garage and shared modules
- The Garage (needs a station) boards a ship you own or buys a class for its price once your level reaches the class's (`data/ships.json`). The ship you leave waits there, repaired.
- A ship lost in a fight stays yours to buy back for 10% of its price (`data/garage.json`), no level needed. The free Nano is never lost.
- Each class keeps its own setup, even when not owned.
- One owned module copy may sit in the setups of many ships, but one ship cannot use the same copy twice. Only selling removes a copy from setups.
- Nothing is mandatory: an empty ship flies. No bridge, no walking inside.

## Planned
- **Power rules:** modules draw power only in combat; the battery covers what generators cannot and refills outside combat. With an empty battery modules run at power made ÷ needed, never below 25% (`fit.json` `minPower`), slowing laser damage, thrust and shield recharge. Never lowers shield points, HP, cargo or base speed.
- **Costs of M3 and M4 in full:** ore from the cargo on board and/or salvage (`modules[].needs` in `data/modules.json`), on top of Lode, level and parts. Salvage is kept but nothing spends it yet.
- **Pickup Booster** speeds up picking up rocks and wrecks.
- **Paints** (`looks` in `design/gdd-data.js`): some bought at stations, two won in side threads (`09-world.md`); each works on every ship and recolours only the outside paint channels.
- **Alien modules** (`09-world.md`): odd shapes on the same grid, bought at alien home systems for Lode plus a drop.
- **Skill modules:** Mining robot, Cloak (`08-progress.md` → Skills).
- Shops for the Generator, Pickup Booster, Heavy Laser, M2 and M4 (`data/shops.json` lists none today).
- The ship sizes of Nano to Mid Transporter and Max came from the user; the others and all prices from Mid up are first AI values, to be tuned with `node tools/balance.js`.
