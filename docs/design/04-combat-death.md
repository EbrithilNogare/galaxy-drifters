# §combat — Combat, damage, ship loss

Focus, beams, shields, HP, wrecks and losing a ship. Numbers: `data/combat.json`, `beam.json`, `foes.json`, `modules.json`. Code: `Features/Combat` (the Sim owns the timing, the View only draws).

![Fight](../../design/renders/gdd/flight-fight.webp)

## Built
### Fighting
- Click a ship to focus it (name, shield and HP bars, corner brackets). Double click: your lasers start burning beams at it; again: they stop. Details: `07-ui-controls.md` → Fighting.
- Only ships of `data/foes.json` can be fought: the **Mining crew**, the **Wakeful raider** and the Wakeful **kiter** (a Mili), **hunter** (a Big Speed) and **leader** (a Max Fighter), the bosses **Oru** and **the Quiet One** with her **drones** (`03-universe-zones.md` → Lairs). A foe has an id of its own and flies a ship `class` (default its id); hull comes from the class (or the foe's own `hull`: the bosses), shield, damage, guns, sensors, name, colour and loot from the foe. The first fight follows the tutorial (collect ore, sell it, buy a Shield, fit it over the Cargo module): the Nano with the Shield beats the lone Wakeful narrowly, the start kit alone loses (`FirstFightTests`). A friendly pilot is never a fighter (Core `Npc.Friendly`); you cannot attack your own race.
- **Packs** (`pack` and `callSeconds` in `foes.json`, `packReach` and `packPatience` in `combat.json`): foes of one pack kind near each other hunt together, so one that attacks or is hit brings its whole pack. A pack that still hunts after `callSeconds` (Krett 12) calls the nearest calm pack of the system, once; that one flies in and calls the next. A red line at the top says so ("They called another pack"). Beat a pack fast, or leave: a called pack forgets you too. A pack carries one name with its count ("Krett scout x3"), on the focused ship if there is one; a ship without a shield shows no shield bar. **Krett scouts** have a hull and no shield and fly in close (`keep` 0.3); they live in the Swallow (`03-universe-zones.md`).
- **Keeping distance:** an angry enemy holds `combat.keepShare` of the level-1 reach from you; a foe with `keep` (`foes.json`) holds that share instead. The **kiter** has the highest: it hovers just inside its reach, backs off when you come closer (at `pilotflight.backOff` of its chase speed) and still fires; it never leaves the system's circle, so at the rim it cannot back off. A ship with a standard engine in every slot out-runs that backing speed, whatever its class (`LoneEnemiesTests.TheSpeedTableOfWhoOutRunsAKiterBackingOff` computes it for every class); with fewer thrusters fitted it may not. No code per faction.
- **Fights of the Wakeful** are played by `WakefulFightTests` (both sides fire, nothing healed, 12 starts; the kits and the numbers are there): a Mid Speed with level 2 lasers and shields beats the hunter narrowly and the leader beats it, a Big Speed with a strong kit beats the leader, a Micro with two Shields and a Generator beats a kiter.
- A ship you hit gets angry, follows you and shoots back until it dies, you die, you stay beyond `enemyForgets` for `forgetSeconds` (10 s), or you enter a station's safe zone. Only that ship; its neighbours stay calm. In a hostile zone (Badlands, Deep Void) an enemy also attacks what its sensors see, after a short Alert (`03-universe-zones.md` → Enemy states); no one fires in a safe zone or where the zone locks weapons.

### Weapons: beams
- Lasers only (Pulse, Heavy, Shard). Every fitted laser burns a continuous beam for 1.0 s, rests 0.2 s, burns again while a target is in range (`combat.json` `beamOn`, `beamOff`).
- While burning it deals dps × 1.2, so a whole cycle deals exactly its dps (the numbers of `data/modules.json`). One tick of beam is one tick of damage.
- **Reach:** 645 px (32.25 cells) at M1, rising evenly to 860 px (43 cells) at M4 (`rangeScale`); a ship with several levels reaches the level averaged by damage. NPCs reach as level 1. An enemy's sensors (960 px, 48 cells) see farther than any laser reaches.
- **Krett modules** (sold at Splinter Station, `Features/Combat/Sim/CombatSystem.Beams.cs`): the beam of a **Shard Laser** goes on from the enemy it hits to the nearest second one within `shardReach` (400 px) that already fights you, with half its damage. A **Prism Plate** sends a part of every laser beam that hits you back at the shooter (a fifth at M3); two plates send no more than one.
- **Web Spinner** (Wenna, sold at Skein Station for Lode and Wenna Silk, `Features/Webs`): enemies within 12 cells of your ship at M1, 18 at M3 and 21 at M4 fly at half their top speed, the Wenna too; friends are not held, and two reach no farther than one. A ring of threads shows its reach while an enemy is near, and a thread runs to every enemy it holds.
- **Look** (`data/beam.json`): a thin white-hot core in a soft glow (yours cyan, theirs red-orange), flickering, swelling in over 0.08 s from the end of the gun's barrel. Your beam is drawn over every ship and rock; an NPC's stays behind nearer hulls. The 3D screens (Fit, Lab, Garage) cover it.
- **Impact:** on a shield, the cells of a wide cap of its ball light up and the bubble's outline shows, with a cyan flare and sparks; on the hull, exactly where the beam meets the model: orange sparks, a pale flash, small debris. The target's own state (shield points left at the last tick) picks which.
- Pooled ribbons and one dynamic mesh for sparks: nothing allocated per frame, no textures.

### Two sides
- A foe with `fights` (`foes.json`: the Krett and the Wenna) attacks the other side on sight like a player, with its pack, while a player's ship is within `warReach` (120 cells). They hurt each other with a quarter of their damage (`warDamage`), so a battle lasts, and call no other pack for it.
- Their beams at each other burn in their own light; red is at you. Who you shoot turns on you. A ship that falls to the other side leaves half of its loot and pays no XP.

### Damage
1. **Shield** takes hits first and recharges also in combat. Once it reaches zero it waits `shieldPause` (5 s) before it recharges. It is invisible until hit.
2. **HP** takes the rest. It repairs itself only outside combat (`combatSeconds`, 10 s after the last hit); Repair Bots make it faster. Single modules are never damaged.
- Shield points and regen come from fitted Shield modules.
- **Silk** (the Wenna, `silk` in `foes.json`; `View/Silk.cs`): lilac threads wound round the hull, always seen. They take the hits first, and fewer are left with every hit. Silk never recharges in a fight; after 10 s without a hit it is spun again in 3 s. Radiation does not touch it.
- **Gel** (the Oolm, `gel` in `foes.json`; `CombatSystem.Gel.cs`, `View/Gel.cs`): a jelly over the hull, always seen, with a bar of its own colour. It takes the hits first and grows back all the time, whole in 25 s, also in a fight. Hits open holes in it that close again: finish one ship before you turn to the next. Radiation does not touch it.
- **Hiding** (the Oolm, `hides`; Core's `Cloaked`): in a dark system nobody sees them, they are on no map and cannot be aimed at until they fire. A shot or a hit shows them for 4 s. From nearer than 26 cells their outline glimmers faintly. They live in the Leaving (`03-universe-zones.md`).
- **Snipers** (`reach` in `foes.json`): the Wenna shoot from 45 cells, farther than any laser of yours, and keep that distance. Fly close.

### Wrecks and loot
- A destroyed ship leaves a wreck. Click it: its loot (Scrap from the crew, the raider and the kiter, Boards and Lenses from the hunter, Cores and Relics from the leader) flies to you, the wreck breaks apart and fades. Salvage is kept apart from the cargo (`02-resources.md`).
- A wreck is the destroyed ship's own model, with its paint and guns (`WreckHull.cs`, shader `GD/WreckHull`): one dented, burnt-out hull with holes, its cracks and torn edges glowing through the explosion and cooling to black, then pale ash that crumbles away from 8 to 20 s after the end; up to four of its canisters stay there until you take them (all of its loot flies to you). Loot shows as salvage canisters in the resource's colour.

### Ship loss
- HP at zero: the ship and its cargo are lost. Lode, salvage, modules and setups stay. In that very tick the Sim puts the free Nano in the dock of Earth Station (any way of losing a ship does: a fight, the rocks beyond the rim).
- **The View plays the loss** (`data/combat.json` `explosionSeconds`, 2; 0 = none): the camera stays where the ship was lost while a copy of that ship (its class, paint, guns and heading) bursts: a flash, a cold shock disc tilted against the plane, a cloud of embers that cools to dark smoke (`Explosions.cs`), glowing chips, its parts drifting apart, turning and shrinking away. The HUD stays. A tap on the world (it moves nothing) or a key ends it, half a second in at the earliest. The camera then goes back to the Nano. A screen that was open is closed when the ship is lost; a second loss, a game loaded meanwhile and a stopped clock (time is the Sim's ticks) all end it cleanly. Every other ship that is destroyed bursts the same way where it was, while the game goes on; its hull is the wreck from the first moment, only its small parts fly off.
- Then the **Garage opens by itself** on the lost class with a line in the game's plain voice ("Your Mili was lost with its cargo."; for the free Nano: "Your Nano was lost. A new one is ready."). There you repair the ship for 10% of its price (`01-ship.md` → Garage), fly the free Nano or board another owned ship. The Nano wakes docked, so every deal works at once.
- The two parts do not know each other (`ShipLoss` in Core.View carries the signal): without the Garage the explosion ends at the ship; without Combat the Garage opens at once.

### Species bosses
- **Akkra** (Krett, far south in Trikk; lair `akkra` in `lairs.json`, 6000 hull): three tall crystal **spires** (600 hull, no guns) stand 34 cells round her nest. While the nest fights, they call packs of three scouts in turn, the next one some seconds after the last is dead, and later for every spire broken; 27 scouts at most. A spire's light beats faster before a call. While a spire stands she stays at home and shoots; with all three broken nobody comes any more and she charges at you. Her kill pays 10 000 Lode, 15 Antimatter, 10 Krett Teeth and 5 Relics, and she is back after an hour with new spires (`Features/Lairs/Sim/LairShips.Spires.cs`).
- **Lissa** (Wenna, south-west in Wehla; lair `lissa`, 9000 hull): four **spinners** (800 hull, a weak gun each) circle her 44 cells out, each on a long thread. While one of them lives, silk takes every hit for her (`Npc.Shell`) and she stays at home. When the last is dead the silk tears: for 50 seconds she can be hurt and follows you slowly. Then she spins four new ones, which run out along their threads. Her kill pays 12 000 Lode, 18 Antimatter, 10 Wenna Silk and 5 Relics, and she is back after an hour.

## Planned
- **Enemies of the world:** the four species, the Hush, the other bosses, with their own HP, shields and guns (`09-world.md`, `13-races.md`); their weapons for the six candidate races are not lasers (harpoons, shard volleys, bone lances, web casters, coil guns, sonic horns).
- **Species bosses** (life, damage and loot: `bosses` → `fight` in `design/gdd-data.js`; `tools/balance.js` checks that your ship of that hour loses if it never leaves, and wins with a few pauses in 45 to 65 s of shooting):
  - **Ullo** (Oolm, Lohun): every strong hit tears off a piece of gel. The pieces swim back and each that arrives heals it; a piece you destroy never comes back.
  - **The Auditor** (Tesk, Setik): the toughest hull and the longest guns of the four, and nothing to solve. His clerks, small Tesk scouts, swarm round you and draw your fire while he keeps shooting from afar; new ones come as long as he lives.
- **System rules** on the four species and the Hush (today only the player's ship obeys them): `03-universe-zones.md`.
- **Enemy behaviour** beyond the built states, sight and packs: the behaviours of `03-universe-zones.md` → Pilots and enemies.
- **Kill XP and boss XP** (`data/xp.json` has the numbers, no event pays them yet) and the shared-kill rule.
- **Power** slowing lasers and shield recharge when the battery is empty (`01-ship.md` → Planned).
- Alien salvage and drops; tier-5 salvage from bosses only.
- **Respawn at the last station docked at** (`SaveData.Home`, the system whose station; a system with two stations wakes at its first; never docked: Earth Station, Sol); the cargo-loss and respawn rules stay as built.
- No bolt models, ever: lasers are beams the game draws.
