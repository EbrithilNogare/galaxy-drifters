# §combat — Combat, damage, ship loss

Numbers: `design/gdd-data.js` → `shipRules`.

## Damage
1. **Shield** takes hits first. It recharges also in combat. Once it reaches zero, it waits 5 s (`shipRules.shieldPause`) before it recharges. Every Shield module recharges itself.
   The shield is invisible. A hit on a shield with points left shows a patch of hexagons on a ball around the ship, exactly where the shot
   (or anything else) is stopped, and it fades in 0.75 s. Picture: `SPRITES.shieldHit`; in the game this becomes a shader.
2. **HP** takes the rest. It repairs itself only outside combat (10 s after the last hit). Repair Bots make it faster.
Both are free. Single modules are never damaged.

## Ship loss
HP at zero → the ship and its cargo are lost. Coins, salvage, modules, looks and the ship's setup stay.
The player wakes up at the last docked station and can fly another owned ship, get the lost ship back for 10% of its price (same setup, ready to fly),
or take the free Nano.

## Weapons
Lasers only: Pulse, Heavy. A shot has one colour and a soft glow, no white core. Aiming: see `07-ui-controls.md`.
