# §lab — The lab

The room on every ship that collects gas, crafts fuel cells and module parts, and researches. Numbers: `data/labgases.json`, `labmachines.json`, `labrecipes.json`, `labresearch.json`, `labtuning.json`, `labview.json` (the design pages read them through `GDD.lab`). Code: `game/Assets/_Game/Features/Lab/`. Model: `art/specs/lab.md`.

![Lab screen](../../design/renders/gdd/lab.webp)
![Lab room, from above](../../design/renders/spec/lab_top.webp)

## Built
Every ship has the same lab. It is not a module: you cannot move or remove it, and it follows you to whatever ship you fly. Its progress is yours, not the ship's.

### The screen
- The Lab key opens the **Cellar** room alone over the whole screen (its own model, not the ship's small lab): a camera from the open south side, 45° from straight down, 40° field (`labview.json`).
- **Displays:** every machine has its own display in the room, leaning toward the camera, and the game writes on it (`FaceCanvas`, as on the Garage's monitors). A collector's stands at its tank's right end: symbol and level on the first line (the time left beside them while it upgrades), under them how much gas there is to spend, orange when the tank is full; a bar in the gas's colour where there is room; the rate is on the card (a shut one: dim, the level it opens at). The store's and the research's hang on the back wall, the crafter's and the queue's stand on the floor in front of them, the specimen tube's at its foot. Words are as large as the HUD's on a phone (size 2, never under 1.8), larger than that on a desktop; a time in orange is an upgrade's.
- **Everything shows its level:** collectors and lying tanks 1 to 10 (bigger, more fans, more fittings), the crafter, the queue (a slot per job), the store (a cradle for each cell it holds; as many cells stand in them as are stored, from the top row down) and the research department 1 to 5; lines on the floor mark where the tanks, the queue and the research places grow. A shut collector shows level 1, dark. The **liquid is the gauge**: it runs along the glass as the tank fills, glowing in the gas's colour.
- A press on a machine or its display **selects** it (never zooms): the display is lit in orange and a big screen comes down from the ceiling (`LabBoard`), always on the other side of the room than the machine, so it never covers it. On it is the machine's **card**: a collector's amount, rate, time to full and upgrade; the crafter's shelf (a picture of each thing it makes, the chosen one large with its time, price and the Craft key, the store as boxes, the queue as pictures, of which a press takes one out; every count is in sight without scrolling, and the pictures are drawn from the models of the game) and its upgrade; the rack's and store's upgrade; the desk's and specimen's research topics with Study keys. A refusal says why at the card's foot, always in view; the line of news waits while a card is open.
- **Light: Night shift.** The room is dark and lit as a Showroom (`06-art-style.md` → Camera and light), with lit seams in the walls in the colour of each third; small lamps hang over the tanks, the crafter, the queue and the research machines, and the gases light their tanks (`data/labview.json`). They shine only in the Lab's picture.
- The chosen gas's floor pipe lights up, and so do the pipes of the gases the crafting job uses.
- One line at the bottom: what came in while away and what was made (until your first order), else the last refusal or the last thing finished. A dot on the Lab key tells that something finished or a tank filled up since you last looked. A full tank's amount is orange. A key the lab would refuse is grey: a price you cannot pay stands in red, any other reason in words. Phones: every key a finger high; a machine and its display are one press area.

### The parts
- **Collect:** four collectors, one per gas: hydrogen, helium, neon, xenon. Level 1 to 10 sets gas per hour and tank size (from level 5 on: about ×1.35 the rate and ×1.4 the tank a level). Neon opens at player level 8, xenon at 15. A full tank stops collecting. A new game starts with gas for one fuel cell in the tanks (`labgases.json` `start`), so the first lab job comes at about minute 10. The **place** multiplies the rate (`labtuning.places`: Haven ×1, Frontier ×1.2, Badlands ×1.5, Deep Void ×2); Sol is Frontier.
- **Craft:** from gas it makes fuel cells (level 1) and module parts (level 8; M3 modules need 2, M4 need 5). One job crafts at a time; the **queue** (3 slots at the start) counts the crafting job too. A job costs its gas when queued; taking it out gives it back.
- **Cell store:** holds fuel cells, bought or crafted: 4 at the start, up to 100 at the top. A cell job is refused when it would pass what the store holds; stations sell no cell when it is full. Parts wait on the racks, at most 99.
- **Research:** one topic at a time. Alien languages (a book starts it), alien drops (one drop starts it), and what a collector's level opens. A topic with a missing book or drop shows what it needs.
- **Languages:** 100 pieces of a race's books start its topic; it takes 10 minutes (`09-world.md` → Languages). The desk shows the count, `37/100`.
- **Alien drops** lie with the salvage; the first one lets its topic start, and the one studied is used up.
- **Dark xenon** opens when the xenon collector reaches level 9 (`data/labresearch.json`): 3 hours at a level 1 desk, then the lab gathers twice the xenon in dark systems, also while the game is closed there. The cloak runs on it.
- **Upgrades** cost gas and Lode, need a player level and take time. A collector pays in its own gas, a machine in helium. Collectors (with their tanks) go to level 10; levels 9 and 10 also cost Antimatter (75, then 200) and level 10 needs player level 34. Machines go to level 5: crafter (×0.85 time per level), research desk (×0.8), queue rack (+1 slot), cell store (more cells).
- **Three things at once, each one at a time:** one upgrade, one craft and one research run together and never block each other; upgrading the crafter or desk does not stop it. Collectors always gather.
- **Not during a fight:** while the ship was hit in the last 10 s or its guns fire, orders (upgrade, craft, take out, study) are refused ("Not during a fight."); what runs goes on.

### Time
- The lab runs in real time: the Sim ticks 30 times a second; an hour is 108 000 ticks. Gas is counted in whole ticks, so an hour is the same on every machine.
- **While the game is closed** it works for up to 8 hours (`offlineHours`; 16 with the skill Long shift, `08-progress.md` → Skills): the save keeps when it closed, and the next start runs the time between in one step (from the server's clock when there is one). A test holds that 8 hours at once equal 8 hours of ticks.
- **A hidden tab or a sleeping phone** gets no frames. When the game is then a minute or more behind the real time, the lab catches up with the same limit and the same line of news as a load, and nothing else in the world moves. A clock that is set back brings nothing, and while the game runs the same time never counts twice.

### What the player gets
- **Fuel cells** bought at a station (`data/trade.json` `cellPrice`) or crafted. A jump spends one.
- **Module parts:** The Kilns' stations sell M3 modules for Lode and parts (`data/shops.json`).
- Gas has no other use and is never sold.

### Rules the code keeps
- A feature plugin: delete `Features/Lab` and its list lines and the game plays without a lab; Trade then sells no cells and no M3 (it asks Core's `Cells` and `Parts`, which only the lab fills).
- Every number is data in the files above. The lab's state is saved (`12-save.md`, version 3).

## Planned
- **A known language** makes that race's chat plain English.
- **A drop's topic** tells what the drop is for and where it sells best.
- **Cells pay for jumps** between systems (M6, `05-energy-flight.md`); gas is everywhere, so you can never get stuck.
- **Recipes unlocked later by missions** (today by level only).
- **Collector level 10** opens one more research (it waits for the Halo).
- **Upgrades fill the gaps:** the lab fills while you are away and an upgrade takes time; there is no upgrade queue, so the daily return is "collect, start the next upgrade" (`08-progress.md` → Daily reward).
- **Sunlighter research** in the Halo: one topic per Halo system (`03-universe-zones.md`).
