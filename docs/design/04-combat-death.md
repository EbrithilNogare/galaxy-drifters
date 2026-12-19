# §combat — Combat, damage, ship loss

Focus, beams, shields, HP, wrecks and losing a ship. Numbers: `data/combat.json`, `beam.json`, `foes.json`, `modules.json`. Code: `Features/Combat` (the Sim owns the timing, the View only draws).

![Fight](../../design/renders/gdd/flight-fight.webp)

## Built
### Fighting
- Click a ship to focus it (name, shield and HP bars, corner brackets). Double click: your lasers start burning beams at it; again: they stop. Details: `07-ui-controls.md` → Fighting.
- Only ships of `data/foes.json` can be fought: today the **Mining crew** and a **Wakeful raider**. The first fight follows the tutorial (collect ore, sell it, buy a Shield, fit it over the Cargo module): the Nano with the Shield beats the lone Wakeful narrowly, the start kit alone loses (`FirstFightTests`). A friendly pilot is never a fighter (Core `Npc.Friendly`); you cannot attack your own race.
- A ship you hit gets angry, follows you and shoots back until it dies, you die, you stay beyond `enemyForgets` for `forgetSeconds` (10 s), or you enter a station's safe zone. Only that ship; its neighbours stay calm. In a hostile zone (Badlands, Deep Void) an enemy also attacks what its sensors see, after a short Alert (`03-universe-zones.md` → Enemy states); no one fires in a safe zone or where the zone locks weapons.

### Weapons: beams
- Lasers only (Pulse, Heavy). Every fitted laser burns a continuous beam for 1.0 s, rests 0.2 s, burns again while a target is in range (`combat.json` `beamOn`, `beamOff`).
- While burning it deals dps × 1.2, so a whole cycle deals exactly its dps (the numbers of `data/modules.json`). One tick of beam is one tick of damage.
- **Reach:** 430 px (21.5 cells) at M1, twice that at M4 (`rangeScale`); a ship with several levels reaches the level averaged by damage. NPCs reach as level 1.
- **Look** (`data/beam.json`): a thin white-hot core in a soft glow (yours cyan, theirs red-orange), flickering, swelling in over 0.08 s from the end of the gun's barrel. Your beam is drawn over every ship and rock; an NPC's stays behind nearer hulls. The 3D screens (Fit, Lab, Garage) cover it.
- **Impact:** on a shield, the cells of a wide cap of its ball light up and the bubble's outline shows, with a cyan flare and sparks; on the hull, exactly where the beam meets the model: orange sparks, a pale flash, small debris. The target's own state (shield points left at the last tick) picks which.
- Pooled ribbons and one dynamic mesh for sparks: nothing allocated per frame, no textures.

### Damage
1. **Shield** takes hits first and recharges also in combat. Once it reaches zero it waits `shieldPause` (5 s) before it recharges. It is invisible until hit.
2. **HP** takes the rest. It repairs itself only outside combat (`combatSeconds`, 10 s after the last hit); Repair Bots make it faster. Single modules are never damaged.
- Shield points and regen come from fitted Shield modules.

### Wrecks and loot
- A destroyed ship leaves a wreck. Click it: its loot (Scrap from both enemies of today) flies to you, the wreck breaks apart and fades. Salvage is kept apart from the cargo (`02-resources.md`).
- A wreck is the shared wreck model (`wreck_fresh`) cut into chunks and scaled to the ship it was; loot shows as salvage canisters in the resource's colour.

### Ship loss
- HP at zero: the ship and its cargo are lost. Lode, salvage, modules and setups stay. In that very tick the Sim puts the free Nano in the dock of Earth Station (any way of losing a ship does: a fight, the rocks beyond the rim).
- **The View plays the loss** (`data/combat.json` `explosionSeconds`, 2; 0 = none): the camera stays where the ship was lost while a copy of that ship (its class, paint, guns and heading) bursts: a flash, a ring, sparks and chips, its parts drifting apart, turning and shrinking away. The HUD stays. A tap on the world (it moves nothing) or a key ends it, half a second in at the earliest. The camera then goes back to the Nano. A screen that was open is closed when the ship is lost; a second loss, a game loaded meanwhile and a stopped clock (time is the Sim's ticks) all end it cleanly.
- Then the **Garage opens by itself** on the lost class with a line in the game's plain voice ("Your Mili was lost with its cargo."; for the free Nano: "Your Nano was lost. A new one is ready."). There you repair the ship for 10% of its price (`01-ship.md` → Garage), fly the free Nano or board another owned ship. The Nano wakes docked, so every deal works at once.
- The two parts do not know each other (`ShipLoss` in Core.View carries the signal): without the Garage the explosion ends at the ship; without Combat the Garage opens at once.

## Planned
- **Enemies of the world:** more Wakeful raiders, the four species, the Hush, bosses, with their own HP, shields and guns (`09-world.md`, `13-races.md`); their weapons for the six candidate races are not lasers (harpoons, shard volleys, bone lances, web casters, coil guns, sonic horns).
- **System rules** (radiation, dark, heat): `03-universe-zones.md` (zone rules and safe zones are built there).
- **Enemy behaviour** beyond the built states and sight: packs, and the behaviours of `03-universe-zones.md` → Pilots and enemies.
- **Kill XP and boss XP** (`data/xp.json` has the numbers, no event pays them yet) and the shared-kill rule.
- **Power** slowing lasers and shield recharge when the battery is empty (`01-ship.md` → Planned).
- Alien salvage and drops; tier-5 salvage from bosses only.
- **Respawn at the last station docked at** (one station today); the cargo-loss and respawn rules stay as built.
- No bolt models, ever: lasers are beams the game draws.
