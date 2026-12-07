# §lab — The lab

Numbers: `design/gdd-data.js` → `lab`. Screen: `gdd-data.js` → `ui.screens`.

Every ship has the same lab. It is not a module: you cannot move or remove it, and it follows you to whatever ship you fly. Its progress is yours, not the ship's.

- **Collect.** Four collectors, one per gas: hydrogen, helium, neon, xenon. Each has its own level, which sets how much it gathers an hour and how much its tank holds. Neon and xenon open at higher levels. The place changes the rate. A full tank stops collecting.
- **Craft.** From gas it makes fuel cells and module parts (M3 modules need 2, M4 need 5). One job crafts at a time; the next ones wait in a queue (3 at the start). Recipes come from levels and missions.
- **Cell store.** Holds your fuel cells, bought or crafted: 4 at the start, up to 100 at its highest level. When it is full, the crafter skips cells and stations sell you no more.
- **Research.** One topic at a time: alien languages (from books bought at alien stations), alien drops (what they are for), faster collecting.
- **Upgrades** cost gas and coins, need a level, and take time. **Only one upgrade runs at a time** in the whole lab: a collector, the crafter (faster crafting), the research desk (faster research), the queue rack (more queue slots) or the cell store (more cells).
- **Three things at once, each one at a time.** The lab runs one upgrade, one craft and one research together; they never block each other. Upgrading the crafter or the desk does not stop it working. The collectors always gather.
- It keeps working up to 8 hours while the game is closed.
