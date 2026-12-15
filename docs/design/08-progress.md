# §progress — Progress, contracts, balance

Numbers: `design/gdd-data.js` → `balance`, `shipRules`, `universe.galaxies`. Test: `node tools/balance.js`.

## Goal
The player wants to **own everything**: all 11 ships and the best modules for them. At 1 hour a day this takes about a year (365 hours).
It starts fast (first new ship after half an hour, three in the first 10 days) and slows down a little towards the end. Between two ships there is always a smaller thing to buy.
Paints are bought or won in side threads. There is no ending: when you own everything, you can keep flying.

## Levels
XP comes from mining, kills, contracts and missions. It counts what you do, not what it is worth, so levels follow the time played. Kill XP is shared by damage (`03-universe-zones.md`).
What pays XP is data (`data/xp.json`: the event that pays and how much; today a rock taken pays 1, each kind of mineral sold 2, and the numbers for kills, bosses and contracts wait for their features), level n needs n × 55 XP for the next one (`data/levels.json`). Ships and module levels need a player level. This keeps the pace even if somebody finds a trick for Lode. Getting a lost ship back needs no level.

## Ranks
The level badge shows a rank (data/ranks.json; round 3 pick "Star classes", steps from "Orbits"): seven star classes from the red dwarf M to the blue supergiant O, four or five levels each, levels 1 to 30 in all; past 30 the last class stays full. The class's star grows and whitens; a small star on its orbit for each level inside the class. Ranks are only shown: no rule reads them.

## Skills
- One skill point per level, plus some from bosses and missions. Take points back at a station for Lode, dearer every time.
- One hexagon board: start in the middle, grow toward six branches. Most points give a few percent. Each branch ends in a **keystone** that changes how you play (`skills.keystones`): a mining robot that picks up nearby rocks while on, a 30 s cloak, free jumps, a lab keystone (designed with the lab later), Earth and back (jump to Earth Station and from there back to where you were, nothing else), read alien chat without research.
- The mining robot is the one exception to "nothing is picked up automatically" (`02-resources.md`): it has to be switched on.

## Technology
A module, recipe or key needs a **level and** the mission that gives it. Example: crossing black holes needs level 14 (where a normal player is at hour 24) and the Sunlighter base mission.
Achievements count everything else; there is no collection log. An achievement may also give a reward (decisions 2026-12-15; which ones and what: not decided yet).

## Enemies
Their strength depends only on the galaxy (`enemies`), never on the player. Going home later feels easy.
A boss is too strong for the ship you arrive with, but some fully fitted ship can beat it.

## Contracts
Endless small jobs made by the game, under Missions → Contracts: from Earth Station Control in the Milky Way, from the owner's station elsewhere (`story-data.js` → `contracts`). Each kind suits one ship role, so every ship stays useful:

| Kind | Pays for | Best ship |
|---|---|---|
| Collect | Minerals, above the normal price | Speed |
| Deliver | Pieces × distance | Transporter |
| Hunt | HP and shield of the enemy | Fighter |

**How they work** (`data/contracts.json`; built for the slice with Collect only, Iron at Earth Station): Earth offers a few jobs at a time (4) and changes them every 10 minutes; up to 3 are taken at once, from anywhere (orders come by relay).
A job is handed in at its station from the cargo, a part at a time (a Nano holds less than a big job), and pays when the last piece is in; dropping one costs nothing but what was handed in. Each finished contract gives the XP of `data/xp.json` "contract".
**Main missions** (`data/missions.json`, the playable ones of `design/story-data.js` → `missions`) come one after another the same way, paid in Lode and the XP of "mission". The slice has the first, Night shift (300 Iron to Earth Station).

## How to balance
1. Change numbers only in `gdd-data.js`, then run `node tools/balance.js`. It plays the year for a normal player, for one who only does the best-paid thing, and for one with a Lode trick.
2. If it complains, change **prices** first, then XP and levels. Change how ships feel (speed, damage) only for a reason.
3. `--suggest` prints ship prices that hit the goals, `--enemies` shows every fight.
4. `balance.guess` holds guesses about how people play. Replace them with measured times as soon as the game runs.
