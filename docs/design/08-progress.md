# §progress — Progress, contracts, balance

XP and levels, ranks, missions and contracts, and the balance of the year of play. Numbers: `data/xp.json`, `levels.json`, `ranks.json`, `contracts.json`, `missions.json`, `trade.json`, `marks.json`, `ships.json`; goals and guesses: `design/gdd-data.js` → `balance`. Code: `Features/Levels`, `Features/Missions`.

![Missions screen](../../design/renders/gdd/missions.webp)
![Achievements](../../design/renders/gdd/achievements.webp)

## Built
### Levels
- XP counts what you do, not what it is worth, so levels follow time played. What pays XP is data (`data/xp.json`: the event and the amount). Paid today: a rock taken (1), each kind of mineral sold (2), a contract done (40), a main mission done (60).
- Level n needs n × 280 XP for the next level (`data/levels.json`).
- Ships and mark levels of modules need a player level (`ships.json` `level`, `marks.json` `level`). Getting a lost ship back needs none. A level-up shows a popup.
- Lab recipes, collectors and research also unlock by level (`10-lab.md`).

### Ranks
The level badge shows a rank (`data/ranks.json`): seven star classes M K G F A B O, four or five levels each, levels 1–30; past 30 the last class stays full. The class's star grows and whitens; a small star on its orbit for each step. Ranks are only shown, no rule reads them. Friendly pilots show a rank like yours.

### Missions and contracts (Missions screen)
- Tabs: missions, Contracts (the exchange), Done (finished missions with their history lines).
- **Main missions** (`data/missions.json`) come one after another, paid in Lode and the XP of "mission". A mission has a `kind`: `collect` (the default; **Night shift**: bring Iron to Earth Station, a part at a time) or `deliver` (**Past Mars**): at Earth Station the hand-in key reads "Load" and puts the parts aboard (`Orders.Progress` 1: no cargo space, not a resource, never sold or lost with the ship, saved as before), then being inside its place (`to`: system, point, radius, who waits) in that system hands them over by itself: Lode, XP, history line and what it `gives` (the jump drive, `05-energy-flight.md`). The HUD says the next thing ("load the parts at Earth Station", then "carry the parts to the miners" with cells and compass point), the Missions detail and Set course follow it (station first, then the place), and the Map's System level marks the place while the parts are aboard. **Copper from the Narrows** is a `collect` with a `place` (system, name): the HUD adds "mine it in The Narrows" while the hold lacks the ore and the ship is elsewhere, the Missions detail says where it is found, the Galaxy map rings that system in amber; handed in at Earth Station like Night shift (2000 Lode). **An impossible star** is a `find` (`to`: system, point, radius, who; no cargo and no station): the HUD says "fly to the impossible star" with the way (or the system), the Missions detail and Set course follow it, the Map marks the place in its system, and being inside it finishes the mission by itself (3000 Lode).
- **Contracts** (`data/contracts.json`): Earth Station offers 4 collect jobs at a time (Iron only), refreshed every 10 minutes; up to 3 can be taken, from anywhere (orders come by relay). Each pays above the normal price.
- Hand in at the station from the cargo, a part at a time; pay arrives with the last piece; dropping a contract loses only what was handed in. Each finished contract pays the XP of "contract".
- The tracked order shows under the HUD status block; a dot on the Missions key says an order can be handed in here (or the parts loaded).
- Earth's text is dry corporate humour (`09-world.md` → Voice).

### Achievements
For the player only, like Steam: picture, name, line. They give nothing in the game yet. Each is a counter the game already counts reaching a goal (`data/achievements.json`, `achkinds.json`, `achcounts.json`); a popup when earned; saved. Counters of unbuilt features (jumps, galaxies, paints) stay at 0.
Screen (Settings → Achievements, the round-4 pick "Kind dials"): six hexagon dials across the top, one per kind (`achkinds.json`: Mining, Fight, Fleet, Travel, Missions, History), each with the share earned as a big percentage (done/all × 100) and done/all, the progress toward the next ones (partial counts included) as light along its edge, and the kind's name; a press lights a dial and lists that kind's achievements under the dials as wide rows (medal with the achievement's picture, name, line, and a bar with `count/goal` or "Earned" in gold), in the order of the data. The list scrolls when it is longer than the room (a phone's page shows about three rows). The first open in a run stands on the kind the player counted something for last (else the last one earned, else Mining), then on the last dial pressed. On a phone every dial is at least `phoneTapMin` high. No date is saved with an achievement, so a done row shows no date.

### Balance tool
`node tools/balance.js` plays the whole year in numbers for a normal player, one who does only the best-paid thing, and one with a Lode trick. If it complains, change **prices** first, then XP and levels; change how ships feel (speed, damage) only for a reason. `--suggest` prints ship prices that hit the goals, `--enemies` shows every fight. It also checks the year plan below (`balance.year`): ship goals follow its hours, each ship step stands in the galaxy of its hour, and in every phase the longest stretch without something new (ships and the first M2/M3/M4 modules from the simulation, plus every step that is not small in `balance.year.steps`) stays under the phase's limit. `balance.guess` holds guesses about how people play: replace them with measured times as the game runs.

## Planned
- **Goal:** the player wants to own everything: all 11 ships and the best modules. At 1 hour a day this takes about a year (365 hours). It starts fast (first new ship after half an hour, three in the first 10 days) and slows towards the end; between two ships there is always a smaller thing to buy. There is no ending.
- **Kill, boss and mission XP** from kills and bosses (`data/xp.json` holds the numbers, no event pays them yet). Shared by damage (`03-universe-zones.md`).
- **Skills** (M7): one hexagon board of 66 nodes (`skills`), exactly the points of a year: one per level (2–46), one per boss (8), per named bounty (5) and per chapter or side-thread end plus the Night shift chain (8). Take points back at a station for Antimatter, dearer each time.
  - Six spokes from the middle (Mining, Combat, Flight, Build, Trade, Science), each a chain taken in order: 10 small nodes of a few percent, then its **keystone**: Mining robot (a module that picks up nearby rocks while on), Cloak (30 s invisible for 20 xenon, firing ends it), Free jumps, Long shift (the lab works 16 h offline instead of 8 h), Earth and back (jump to Earth Station and from there back), Plain speech (read alien chat without research).
  - No node boosts XP or Antimatter: the year plan is paced by levels and Antimatter.
- **Technology:** a module, recipe or key needs a **level and** the mission that gives it. Example: crossing black holes needs level 14 and the Sunlighter base mission. There is no collection log; achievements count the rest.
- **Achievement rewards:** titles and paints only, never power. Not built; the screen shows only the picture, name, line and progress.
- **Antimatter** (premium currency, not sold for money for now): 1–10 a kill by enemy tier, 2–100 a boss, more from missions (e.g. 1M Lode and 200 Antimatter) and the daily reward; spent on part of the price of M4 modules and the Max-size ships, Sunlighter research in the Halo, lab level 9 and 10 upgrades, extra fuel cells in the Halo, and skill respec. It paces the end and pulls players into missions.
- **Daily reward** (built, `data/daily.json`): a login reward of Antimatter that rises each calendar day (the player's own, local midnight) up to day 7, then stays the same. The first start of a day (or midnight passing during play) shows a small panel at the bottom (the seven days as hexagons, days taken checked, the day to take lit, a Take key); it never pauses the game. The first reward comes the day after the game began and only once the first main mission is done (the panel then waits for the next start). A day not played, or shown and not taken, sends it back to day 1; a clock set back changes nothing. The lab is the other daily reason (`10-lab.md`).
- **The first hour** is taught like an MMO: you are dropped into the world with tasks; the first steps teach taking a task, collecting ore, flying back and handing in (Night shift as a short chain, Earth Control talks). Skippable, never pauses the game. Built as six steps (`data/missions.json` `steps`): take the order, mine 40 Iron, hand it in, sell, buy a Shield and fit it over the Cargo module (the start kit alone loses the first fight), bring the rest; Earth Control's line shows a few seconds with a Skip key.
- **No difficulty choice, no endgame:** the year is the game; more galaxies may come in updates. Strangers first play when all four galaxies are done.
- **Enemies** are as strong as their galaxy (`enemies`), never as the player. Going home later feels easy. A boss is too strong for the ship you arrive with, but some fully fitted ship can beat it.
- **More contracts:** Deliver (pieces × distance, best ship Transporter) and Hunt (HP and shield of the enemy, best ship Fighter) beside Collect (Speed), so every ship stays useful. Contracts also from the owner's station in other galaxies. Story missions in the four chapters: `09-world.md`.
- **Named bounties:** a Wanted board at alien stations offers one named ship with a few escorts in a normal system, once only, from a set level; it pays Lode, Antimatter and a skill point. Two in Ember Reach (Krett, Wenna), three in Shroud (Oolm, Tesk, Umbra).
- **Paints** are bought (built: `data/paints.json`, `01-ship.md` → Paints), won in side threads (not yet given) or earned by achievements (`09-world.md`).
- **Gap fillers** between two ships: paints, alien modules, lab upgrades, skill keystones, achievement rewards. One hull shape per class.

### The year of play
A plan, not built. Drawn from the picks of planning round 1 (galaxy split 24 / 80 / 160 / 100 h, one zone per system, a station in every system but the black holes and the Halo, enemies alone except in lairs and dens). Day n = hour n for the 1-hour-a-day player; ship hours are `balance.path`.

**Pacing rules** (from research on long games; the numbers are starting values, measured later, card `measure`):
- Always a goal under 5 minutes (a rock, a sale, a contract leg), one under 1 hour (the next module), one under 1 week (the next ship, galaxy or boss).
- The longest stretch without something new (a mechanic, place, enemy, ship or big unlock) grows slowly and never passes about 5 sessions; the same loop for more than 3-4 sessions with prices rising faster than pay is a grind wall: fix it with a side goal or a price cut, not more grind.
- Big unlocks are hard gates (a boss, a story step, a level); everything else is a price (soft gate). Each new galaxy resets how strong you feel (new enemies, new ores); going back is easy and pays less.
- Lab timers stay under one session early (minutes on day 1) and reach the 8-hour cap only after month 3.

| Phase | Hours (days) | What is new | Longest gap |
|---|---|---|---|
| First session | 0-1 | Intro film; Night shift chain: fly, 3 rocks, sell, fit the Shield you bought (minute 5); the lone Wakeful near Mars (minute 7); the Micro (minute 30); first contract; first lab job (10 min); the Mining crew if you dare | 10 min |
| First week | 1-7 | The Mili (h3); the daily reward; M2 modules (level 5); the jump drive from a mission and the first jump to the Narrows (second station, Copper and Cobalt); the first lone Wakeful in a Badlands system | 1 h |
| Milky Way | 7-24 | The Mid Speed (h11) and the skill board (level 10); one new system about every 2 hours, its feature and clue; a Wakeful pirate den; the Ocean paint; Oru (h16) and the Quiet One (h21) in the Fence; chapter 1 ends at the Sunlighter base (h24, level 14) | 2 h |
| Ember Reach | 24-104 | The tunnel through the Drain; the Mid Transporter (h25); Krett packs (h26) and the Wenna (h35); the first alien modules at their home systems; language research; M3 modules (level 18); the Big Speed (h47); the Burn, radiation (h55); the Krett boss (h60); the Big Transporter (h78); the Wenna boss (h80); the Krett and Wenna bounties; the Wakeful side thread ends (red paint); the second Sunlighter map | 3 h |
| Shroud | 104-264 | Oolm and dark systems (h106); the Tesk market (h120); the Umbra in Uloh, who hear you in the dark, and their side thread; a third alien module for Oolm, Tesk and Umbra; lab levels 9 and 10; the Oolm, Tesk and Umbra bounties; the Max (h121); the Oolm boss (h140); the Max Speed (h166); the Tesk boss (h175); the Scar (h185); the first Hush in the Hollow and its side thread: it cannot be killed (h200); the Max Fighter (h216); M4 modules (level 42); the Hive in the Hollow (h240); the third map | 5 h |
| The Halo | 264-365 | The Max Transporter (h274); no stations, quiet horror among perfect Sunlighter systems, one lab research each; the second Hush boss; the Hush thread ends (night paint); the last map, pointing past the Halo; the last weeks finish M4 with ores and salvage from all four galaxies | 7 h |
| After the year | 365+ | Nothing special: the year is the game; more galaxies may come in updates | |

Every step of the year, with what the player does there, is in `balance.year.steps` (the release plan, drawn on the Play plan page); the balance tool checks the gaps, and the playthrough test (card `playthrough`) will play the built part.
