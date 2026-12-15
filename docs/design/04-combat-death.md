# §combat — Combat, damage, ship loss

Numbers: `design/gdd-data.js` → `shipRules`.

## Damage
1. **Shield** takes hits first. It recharges also in combat. Once it reaches zero, it waits 5 s (`shipRules.shieldPause`) before it recharges. Every Shield module recharges itself.
   The shield is invisible. A hit on a shield with points left shows a patch of hexagons on a ball around the ship, exactly where the shot
   (or anything else) is stopped, and it fades in 0.75 s. Picture: `SPRITES.shieldHit`; in the game this becomes a shader.
2. **HP** takes the rest. It repairs itself only outside combat (10 s after the last hit). Repair Bots make it faster.
Both are free. Single modules are never damaged.

## Ship loss
HP at zero → the ship and its cargo are lost. Lode, salvage, modules, looks and the ship's setup stay.
The player wakes up at the last docked station and can fly another owned ship, get the lost ship back for 10% of its price (same setup, ready to fly),
or take the free Nano.

## Weapons
Lasers only: Pulse, Heavy. A laser fires a **beam**, not shots: while a ship fires at a target in range, every fitted laser burns a continuous beam for 1.0 s, rests 0.2 s and burns again (`data/combat.json` `beamOn`, `beamOff`).
While it burns it deals dps × 1.2, so over a whole cycle a ship deals exactly its dps: the numbers of `data/modules.json` and `tools/balance.js` do not change. The Sim owns the timing (one tick of beam is one tick of damage, a burst starts one `laser.shot` event); the View only draws. Out of range there is no beam.
**Look** (`data/beam.json`, colours and times are data): a thin white-hot core inside a soft glow in the shooter's colour (yours cyan, theirs red-orange), flickering a little, swelling in from the gun over 0.08 s. It starts at the end of the gun's barrel (the middle of the model's `laser_glow` cap), is thin (`glowWidth`, `coreWidth` of `data/beam.json`), and **your own beam is drawn over every ship and rock** (never hidden by your own deck or a hull in front); an NPC's stays behind hulls nearer the camera. The 3D screens (Fit, Lab, Garage) are pictures on the GUI, so they cover it (decisions 2026-12-15). Where it lands depends on the target: on a **shield** the cells of a wide cap of its ball light up again and again and the whole bubble's outline shows, with a small cyan flare and cyan sparks
(2026-12-13: smaller glow, more bubble, no spreading ring: it read as a dark disc between the ships); on the **hull**, exactly where the beam meets the model (the line from the gun cast against the boxes of the target's meshes, no physics), small orange sparks, a pale flash now and then and small chips of debris. The two are told by the target's own state (did its shield still have points at the last tick). Cheap: pooled ribbons and one dynamic mesh for every spark, nothing allocated per frame, no textures. Aiming: see `07-ui-controls.md`.

## Laser reach
A laser reaches 430 px (`laserRange`, 21.5 cells) at module level M1 and twice that at the top level (M4), in a straight line between (`rangeScale` [1, 2] in `data/combat.json`; decisions 2026-12-14): M2 1.33×, M3 1.67×. A ship with lasers of several levels reaches as far as their level averaged by their damage (Fit writes it, `ShipStats.GunLevel`); NPCs and a game without the fitting feature reach as level 1.

## Own race
You cannot attack human ships. Earth's friendly pilots (Micro, Mili, Max Fighter round the station and the station's traffic; `friendly` in `data/crews.json`) have no weapons and no HP in the Sim: a click marks one in green with its rank and name, a double click does nothing, and it never attacks. A friendly pilot is never a fighter, whatever its class (Core's `Npc.Friendly`); otherwise only ship classes listed in `data/foes.json` can be fought.
Today that is the **Mining crew**: Mid Transporters of Earth's Mining Operation, human but not friendly. Each is passive and calm until you shoot it; then only that ship follows you, shoots back (the same beam) and stays angry until it dies, you die, or you have been farther away than `enemyForgets` for `forgetSeconds` (10 s) in a row. Its wreck gives Scrap like any other. Its label is yellow-orange and reads "Mining crew".
