# §progress — Progress, contracts, balance

XP and levels, ranks, missions and contracts, and the balance of the year of play. Numbers: `data/xp.json`, `levels.json`, `ranks.json`, `contracts.json`, `missions.json`, `trade.json`, `marks.json`, `ships.json`; goals and guesses: `design/gdd-data.js` → `balance`. Code: `Features/Levels`, `Features/Missions`.

![Missions screen](../../design/renders/gdd/missions.webp)
![Achievements](../../design/renders/gdd/achievements.webp)

## Built
### Levels
- XP counts what you do, not what it is worth, so levels follow time played. What pays XP is data (`data/xp.json`: the event and the amount). Paid today: a rock taken (1), each kind of mineral sold (2), a contract done (40), a main mission done (60).
- Level n needs n × 55 XP for the next level (`data/levels.json`).
- Ships and mark levels of modules need a player level (`ships.json` `level`, `marks.json` `level`). Getting a lost ship back needs none. A level-up shows a popup.
- Lab recipes, collectors and research also unlock by level (`10-lab.md`).

### Ranks
The level badge shows a rank (`data/ranks.json`): seven star classes M K G F A B O, four or five levels each, levels 1–30; past 30 the last class stays full. The class's star grows and whitens; a small star on its orbit for each step. Ranks are only shown, no rule reads them. Friendly pilots show a rank like yours.

### Missions and contracts (Missions screen)
- Tabs: missions, Contracts (the exchange), Done (finished missions with their history lines).
- **Main missions** (`data/missions.json`) come one after another, paid in Lode and the XP of "mission". The slice has the first, **Night shift**: bring 300 Iron to Earth Station.
- **Contracts** (`data/contracts.json`): Earth Station offers 4 collect jobs at a time (Iron only), refreshed every 10 minutes; up to 3 can be taken, from anywhere (orders come by relay). Each pays above the normal price.
- Hand in at the station from the cargo, a part at a time; pay arrives with the last piece; dropping a contract loses only what was handed in. Each finished contract pays the XP of "contract".
- The tracked order shows under the HUD status block; a dot on the Missions key says an order can be handed in here.
- Earth's text is dry corporate humour (`09-world.md` → Voice).

### Achievements
For the player only, like Steam: picture, name, line. They give nothing in the game yet. Each is a counter the game already counts reaching a goal (`data/achievements.json`, `achkinds.json`, `achcounts.json`); a popup when earned; saved. Counters of unbuilt features (jumps, galaxies, paints) stay at 0.
Screen (Settings → Achievements, the round-4 pick "Kind dials"): six hexagon dials across the top, one per kind (`achkinds.json`: Mining, Fight, Fleet, Travel, Missions, History), each with the share earned as a big percentage (done/all × 100) and done/all, the progress toward the next ones (partial counts included) as light along its edge, and the kind's name; a press lights a dial and lists that kind's achievements under the dials as wide rows (medal with the achievement's picture, name, line, and a bar with `count/goal` or "Earned" in gold), in the order of the data. The list scrolls when it is longer than the room (a phone's page shows about three rows). The first open in a run stands on the kind the player counted something for last (else the last one earned, else Mining), then on the last dial pressed. On a phone every dial is at least `phoneTapMin` high. No date is saved with an achievement, so a done row shows no date.

### Balance tool
`node tools/balance.js` plays the whole year in numbers for a normal player, one who does only the best-paid thing, and one with a Lode trick. If it complains, change **prices** first, then XP and levels; change how ships feel (speed, damage) only for a reason. `--suggest` prints ship prices that hit the goals, `--enemies` shows every fight. `balance.guess` holds guesses about how people play: replace them with measured times as the game runs.

## Planned
- **Goal:** the player wants to own everything: all 11 ships and the best modules. At 1 hour a day this takes about a year (365 hours). It starts fast (first new ship after half an hour, three in the first 10 days) and slows towards the end; between two ships there is always a smaller thing to buy. There is no ending.
- **Kill, boss and mission XP** from kills and bosses (`data/xp.json` holds the numbers, no event pays them yet). Shared by damage (`03-universe-zones.md`).
- **Skills** (M7): one point per level plus some from bosses and missions; take points back at a station for Lode, dearer each time. One hexagon board, start in the middle, six branches (Mining, Combat, Flight, Build, Trade, Science), most points a few percent. Each branch ends in a **keystone** (`skills.keystones`):
  - Mining robot: a module that picks up nearby rocks while on;
  - Cloak: 30 s invisible for 20 xenon, firing ends it;
  - Free jumps;
  - a lab keystone (designed with the lab later);
  - Earth and back: jump to Earth Station and from there back to where you were;
  - read alien chat without research.
- **Technology:** a module, recipe or key needs a **level and** the mission that gives it. Example: crossing black holes needs level 14 and the Sunlighter base mission. There is no collection log; achievements count the rest.
- **Achievement rewards:** an achievement may also give a reward (what kind is not decided: Lode, a paint, a title, a module). Not built; the screen shows only the picture, name, line and progress.
- **Enemies** are as strong as their galaxy (`enemies`), never as the player. Going home later feels easy. A boss is too strong for the ship you arrive with, but some fully fitted ship can beat it.
- **More contracts:** Deliver (pieces × distance, best ship Transporter) and Hunt (HP and shield of the enemy, best ship Fighter) beside Collect (Speed), so every ship stays useful. Contracts also from the owner's station in other galaxies. Story missions in the four chapters: `09-world.md`.
- **Paints** are bought or won in side threads (`09-world.md`).

### The year of play
A plan, not built. Drawn for the recommended answers of planning round 1 on the Questions page (galaxy split 24 / 80 / 160 / 100 h, zones as rings, a station in every system); it changes with the picks. Day n = hour n for the 1-hour-a-day player; ship hours are `balance.path`.

**Pacing rules** (from research on long games; the numbers are starting values, measured later, card `measure`):
- Always a goal under 5 minutes (a rock, a sale, a contract leg), one under 1 hour (the next module), one under 1 week (the next ship, galaxy or boss).
- The longest stretch without something new (a mechanic, place, enemy, ship or big unlock) grows slowly and never passes about 5 sessions; the same loop for more than 3-4 sessions with prices rising faster than pay is a grind wall: fix it with a side goal or a price cut, not more grind.
- Big unlocks are hard gates (a boss, a story step, a level); everything else is a price (soft gate). Each new galaxy resets how strong you feel (new enemies, new ores); going back is easy and pays less.
- Lab timers stay under one session early (minutes on day 1) and reach the 8-hour cap only after month 3.

| Phase | Hours (days) | What is new | Longest gap |
|---|---|---|---|
| First session | 0-1 | Intro film; Night shift chain: fly, 3 rocks, sell, fit the module you bought (minute 5); the Micro (minute 30); first contract; first lab job (10 min); the Mining crew if you dare | 10 min |
| First week | 1-7 | The Mili (h3); daily relay orders; M2 modules (level 5); the jump drive from a mission and the first jump to the Narrows (second station, Copper and Cobalt); the first Wakeful patrol in a Badlands ring | 1 h |
| Milky Way | 7-24 | The Mid Speed (h11) and the skill board (level 10); one new system about every 2 hours, its feature and clue; Wakeful outposts; the Ocean paint; Oru (h16) and the Quiet One (h21) in the Fence; chapter 1 ends at the Sunlighter base (h24, level 14) | 2 h |
| Ember Reach | 24-104 | The tunnel through the Drain; the Mid Transporter (h25); Krett packs (h26) and Wenna webs (h35); the first alien modules at their home systems; language research; M3 modules (level 18); the Big Speed (h47); the Burn, radiation (h55); the Krett boss (h60); the Big Transporter (h78); the Wenna boss (h80); the Wakeful side thread ends (red paint); the second Sunlighter map | 3 h |
| Shroud | 104-264 | Oolm and lights off (h106); dark systems; the Tesk market and tolls (h120); the Max (h121); the Oolm boss (h140); the Max Speed (h166); the Tesk boss (h175); the Scar (h185); the first Hush in the Hollow and its side thread (h200); the Max Fighter (h216); M4 modules (level 42); the Hive (h240); the third map | 5 h |
| The Halo | 264-365 | The Max Transporter (h274); Sunlighter systems and machines; the second Hush boss; the Hush thread ends (night paint); the last map, pointing past the Halo; the last weeks finish M4 with ores and salvage from all four galaxies | 7 h |
| After the year | 365+ | The endgame (open question `endgame`) | |
