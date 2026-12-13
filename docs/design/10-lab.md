# §lab — The lab

Numbers: `data/labgases.json`, `labmachines.json`, `labrecipes.json`, `labresearch.json`, `labtuning.json` (the design pages read them through `GDD.lab`). Screen: `design/gdd-data.js` → `ui.screens` → lab: the Lab button zooms from the Fit view onto the lab on your own ship (floor 1, the camera tilting to 45°, never past 60°) and the room fills the screen, with a plate hanging over each machine on a pin. Code: `game/Assets/_Game/Features/Lab/`. Model: `art/specs/lab.md`.

Every ship has the same lab. It is not a module: you cannot move or remove it, and it follows you to whatever ship you fly. Its progress is yours, not the ship's.

## The screen (the user's picks, decisions 2026-12-13: "Plates on the machines", "The glass is the gauge", "Machine close-up", "Tube bench", the flow as a highlight)
- **The room:** nothing but the 3D lab, its plates and, at the bottom, the three lanes (upgrade, craft, research: what runs, time left) with the last thing that finished. Every tank shows how full it is through its own glass (a dark cover on the empty part, a line at the level, marks at a quarter, a half and three quarters). The specimen tube's plate is the research progress. **Flow** lights the gas lines to the crafter and from it to the store and the rack; they also light by themselves for the gas of the job that crafts and for the tank you chose.
- **A machine:** a press on it (or on its plate) moves the camera to it and opens its panel on the right (Room goes back): the four tanks together with the tube bench (four tall glass tubes with the amount, the level, the rate with the place and the research counted, the time until full) and the chosen collector's upgrade; the crafter with recipes, queue and the crafter's, the rack's and the store's upgrades; the desk and the specimen tube with the research topics and the desk's upgrade; the store and the rack with their upgrades.
- Phone: the same, every key a finger high.

## The parts
- **Collect.** Four collectors, one per gas: hydrogen, helium, neon, xenon. Each has its own level (1 to 5), which sets how much it gathers an hour and how much its tank holds. Neon opens at player level 8, xenon at 15 (the collector then exists at level 1, free). A full tank stops collecting. **The lab works anywhere except in a fight** (decisions 2026-12-13): while the ship is in combat (hit in the last 10 s, or its own guns firing) the orders (upgrade, craft, take out, study) are refused, "Not during a fight."; what already runs goes on. **The place changes the rate:** the rate is multiplied by the zone you are in (`labtuning.places`: Haven ×1, Frontier ×1.2, Badlands ×1.5, Deep Void ×2: the dangerous places are richer).
- **Craft.** From gas it makes fuel cells and module parts (M3 modules need 2 parts, M4 need 5). One job crafts at a time; the others wait. The **queue** counts every job, the one crafting included: 3 slots at the start. A job costs its gas **when it is queued** (taking it out gives the gas back), so a queued job never stalls for gas. Recipes unlock by player level (`labrecipes.level`: cells at once, parts at 8 when neon opens) and later by missions.
- **Cell store.** Holds your fuel cells, bought or crafted: 4 at the start, up to 100 at its highest level. A cell job is refused when the cells in the store plus the cell jobs in the queue would pass what the store holds; stations sell no more cells when it is full. Parts wait on the racks, at most 99.
- **Research.** One topic at a time: alien languages (a book bought at an alien station starts it), alien drops (one drop starts it; it tells what the drop is for and where it sells best), faster collecting (three steps, each needs the one before; +15 %, +15 %, +20 % to every collector's rate, together ×1.5). A topic with a missing book or drop shows what it needs and cannot start. Nothing in the game hands out books yet (they come with the alien stations, M8); a finished language or drop topic is only remembered until its feature reads it.
- **Upgrades** cost gas and Lode, need a player level, and take time. A collector pays in its own gas, a machine in helium. **Only one upgrade runs at a time** in the whole lab: a collector, the crafter (each level crafts ×0.85 the time), the research desk (each level researches ×0.8 the time), the queue rack (+1 queue slot per level) or the cell store (more cells). Every machine and collector goes to level 5; the cost of the step to level n is entry n−1 of `labtuning.upgrade`.
- **Three things at once, each one at a time.** The lab runs one upgrade, one craft and one research together; they never block each other. Upgrading the crafter or the desk does not stop it working (the new level counts from the next job). The collectors always gather.

## Time
- The lab lives in real time: the Sim ticks 30 times a second, and every hour of the numbers is 108 000 ticks of play. It is exact: gas is counted in whole ticks, never as a floating-point sum, so an hour is the same on every machine.
- **While the game is closed** it keeps working up to 8 hours (`labtuning.offlineHours`): the game saves when and where it closed, and on the next start the lab runs the time between (at most 8 hours, from the server's clock when there is one) in one step, in the place you were. Running 8 hours at once gives exactly what 8 hours of ticks give (a test holds this).
- A craft, an upgrade or a research that finishes tells the player once: a small note on the screen while it is open, a dot on the Lab button when something finished since you last opened the screen.

## What the player gets for it (the slice)
- **Fuel cells** for jumps between systems (later, M6), bought at any station for Lode when the store has room (`data/trade.json` `cellPrice`) or crafted for gas.
- **Module parts**: Earth Station sells M3 modules for Lode **and parts** (data: `shops.json`).
- Gas has no other use and is never sold: you cannot get stuck (decision 2026-12-05).
- Cloak's 20 xenon (decision 2026-12-07) comes with the Cloak module (M4+).

## Rules the code keeps
- A feature plugin (`Features/Lab`): delete the folder and its list lines and the game plays without a lab; Trade then sells no cells and no M3 (it asks Core's `Cells` and `Parts`, which only the lab fills).
- Everything is data in the five files above; a number never sits in the code.
- The lab's state is saved (`docs/design/12-save.md`, version 3): levels, gas, cells, parts, queue, what runs and its time left, books, finished research, and when it was saved.
