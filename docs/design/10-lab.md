# §lab — The lab

The room on every ship that collects gas, crafts fuel cells and module parts, and researches. Numbers: `data/labgases.json`, `labmachines.json`, `labrecipes.json`, `labresearch.json`, `labtuning.json`, `labview.json` (the design pages read them through `GDD.lab`). Code: `game/Assets/_Game/Features/Lab/`. Model: `art/specs/lab.md`.

![Lab screen](../../design/renders/gdd/lab.webp)
![Lab room, from above](../../design/renders/spec/lab_top.webp)

## Built
Every ship has the same lab. It is not a module: you cannot move or remove it, and it follows you to whatever ship you fly. Its progress is yours, not the ship's.

### The screen
- The Lab key opens the **Cellar** room alone over the whole screen (its own model, not the ship's small lab): a camera from the open south side, 45° from straight down, 40° field (`labview.json`), the top band kept dark for the plates.
- **Plates on pins:** a plate hangs over every machine: the four collectors, the store and the desk in a row above the walls, each with a line and pin down to its machine; the crafter's on the floor in front of it, the queue's over the queue, the specimen tube's beside it. A collector's plate: symbol, level, its tank as a bar, its rate (or the upgrade's time left).
- **Everything shows its level:** collectors and lying tanks 1 to 10 (bigger, more fans, more fittings), the crafter, the queue (a slot per job), the store (as many cells as it holds) and the research department 1 to 5; lines on the floor mark where the tanks, the queue and the research places grow. A shut collector shows level 1, dark. The **liquid is the gauge**: it runs along the glass as the tank fills, glowing in the gas's colour.
- A press on a plate or a machine **selects** it (never zooms): its plate is lit and grows a **card** (at the bottom left, over the empty floor of the gas bay) with what that machine does: a collector's amount, rate, time to full and upgrade; the crafter's recipes with Craft keys and the queue with take-out keys; the rack's and store's upgrade; the desk's and specimen's research topics with Study keys. A refusal says why at the card's foot.
- The chosen gas's floor pipe lights up, and so do the pipes of the gases the crafting job uses.
- One line at the bottom: what came in while away and what was made (until your first order), else the last refusal or the last thing finished. A dot on the Lab key tells something finished since you last looked. Phones: every plate and key a finger high.

### The parts
- **Collect:** four collectors, one per gas: hydrogen, helium, neon, xenon. Level 1 to 10 sets gas per hour and tank size (from level 5 on: about ×1.35 the rate and ×1.4 the tank a level). Neon opens at player level 8, xenon at 15. A full tank stops collecting. A new game starts with gas for one fuel cell in the tanks (`labgases.json` `start`), so the first lab job comes at about minute 10. The **place** multiplies the rate (`labtuning.places`: Haven ×1, Frontier ×1.2, Badlands ×1.5, Deep Void ×2); Sol is Frontier.
- **Craft:** from gas it makes fuel cells (level 1) and module parts (level 8; M3 modules need 2, M4 need 5). One job crafts at a time; the **queue** (3 slots at the start) counts the crafting job too. A job costs its gas when queued; taking it out gives it back.
- **Cell store:** holds fuel cells, bought or crafted: 4 at the start, up to 100 at the top. A cell job is refused when it would pass what the store holds; stations sell no cell when it is full. Parts wait on the racks, at most 99.
- **Research:** one topic at a time. Alien languages (a book starts it), alien drops (one drop starts it), faster collecting (3 steps: +15%, +15%, +20% to every collector, together ×1.5). A topic with a missing book or drop shows what it needs.
- **Upgrades** cost gas and Lode, need a player level and take time. A collector pays in its own gas, a machine in helium. Collectors (with their tanks) go to level 10; levels 9 and 10 also cost Antimatter (50, then 150) and level 10 needs player level 34. Machines go to level 5: crafter (×0.85 time per level), research desk (×0.8), queue rack (+1 slot), cell store (more cells).
- **Three things at once, each one at a time:** one upgrade, one craft and one research run together and never block each other; upgrading the crafter or desk does not stop it. Collectors always gather.
- **Not during a fight:** while the ship was hit in the last 10 s or its guns fire, orders (upgrade, craft, take out, study) are refused ("Not during a fight."); what runs goes on.

### Time
- The lab runs in real time: the Sim ticks 30 times a second; an hour is 108 000 ticks. Gas is counted in whole ticks, so an hour is the same on every machine.
- **While the game is closed** it works for up to 8 hours (`offlineHours`): the save keeps when it closed, and the next start runs the time between in one step (from the server's clock when there is one). A test holds that 8 hours at once equal 8 hours of ticks.

### What the player gets
- **Fuel cells** bought at a station (`data/trade.json` `cellPrice`) or crafted. Nothing spends them yet; jumps are M6.
- **Module parts:** The Kilns' stations sell M3 modules for Lode and parts (`data/shops.json`).
- Gas has no other use and is never sold.

### Rules the code keeps
- A feature plugin: delete `Features/Lab` and its list lines and the game plays without a lab; Trade then sells no cells and no M3 (it asks Core's `Cells` and `Parts`, which only the lab fills).
- Every number is data in the files above. The lab's state is saved (`12-save.md`, version 3).

## Planned
- **Cells pay for jumps** between systems (M6, `05-energy-flight.md`); gas is everywhere, so you can never get stuck.
- **Languages:** 100 pieces of a race's books start its topic (today one book); it takes 10 minutes (today 4 to 8 hours). It opens that race's stations and makes its chat plain English (`09-world.md` → Languages). The desk shows the count, `37/100`.
- **Alien drops** reach the lab when alien ships exist (M8): `lab.drop` has no sender yet, `lab.book` neither. A drop topic tells what the drop is for and where it sells best.
- **Recipes unlocked later by missions** (today by level only).
- **Cloak's 20 xenon** comes with the Cloak module (M4+, `08-progress.md` → Skills).
- **The lab's keystone** on the skill board (Build branch): offline time 8 h → 16 h.
- **Lab level 9 and level 10** each open one new research.
- **Upgrades fill the gaps:** the lab fills while you are away and an upgrade takes time; there is no upgrade queue, so the daily return is "collect, start the next upgrade" (`08-progress.md` → Daily reward).
- **Sunlighter research** in the Halo: one topic per Halo system (`03-universe-zones.md`).
