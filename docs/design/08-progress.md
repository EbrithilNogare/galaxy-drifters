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
