# §ship / §build / §modules / §power — Ships & fitting

Numbers: `design/gdd-data.js` → `ships`, `looks`, `modules`, `marks`, `shipRules`.
Rules as code: `design/ship-rules.js` (pure logic, port this to `src/` later). Tests: `node design/ship-rules.test.js`.
Playable: `design/garage.html` (https://claude.ai/artifact/ScEJ4v25MAtJmpHmnx47ak).

## Ship classes
11 classes: Nano, Micro, Mili, Mid Speed, Mid Transporter, Big Speed, Big Transporter, Max, Max Speed, Max Fighter, Max Transporter.
A class fixes: floors × inner grid, engine slots, laser slots, base HP / cargo / speed / mass, price.
Sizes of Nano to Mid Transporter and Max come from the user. The other sizes, and all prices from Mid up, are AI first values.

**Paints** are separate from the class. Some are bought at a station, the others are the reward of a side thread (`09-world.md`); every paint works on every ship. They change only the outside.

## Three places for modules
- **Inner grid:** Shield, Generator, Cargo, Repair Bot, Pickup Booster. May be rotated: a tap on a cell tries every way the module can cover it, unturned first, then turned (as `design/ship-rules.js` does); a command with the turned flag forces the turn.
- **Engine slots:** under the bottom row of every floor, split evenly. Fitted from the inner view. Not part of the grid. Engine slot n is the thruster on the model's anchor `engine_n` (its tile lies on the deck that thruster is on); a thruster shows in flight only on a slot with a module.
- **Laser slots:** on the top layer (outside). Only lasers (Pulse, Heavy). Not a grid: slots sit in chunks of at most 2×2 on a hull shape that
  differs per ship (sockets in `ship-sprites.js`). The same outline is the ship's outside model.

**View:** one layer at a time, in 3D on the ship's real model (decisions 2026-12-14): a deck is the hull cut open above it, the Hull its whole outside. Keys beside the ship show Floor 2, Floor 1 and Hull; picking a module opens a layer where it fits (`design/gdd-data.js` → `ui.screens`). **Guns:** a ship shows exactly the guns fitted, each laser slot the model of its module (`gun_laser`, `gun_heavy`), nothing on an empty slot; an NPC the guns of `data/foes.json`.

**A new game** (`data/start.json`): the Nano with a Shield, a Generator and a Cargo in its three inner cells, a Thruster and a Pulse laser, and 500 Lode (so it holds 700 and flies at 160). Dropping a module on a fitted one swaps them; the rules are in C# (`Features/Fit/Sim/FitRules`), ported from `design/ship-rules.js`.

Nothing is mandatory. No bridge, no corridors, no walking inside. An empty ship flies; a ship full of shields works.

## Levels
M1–M4. **Shield, Generator and Cargo grow:** 1×1, 1×2, 2×2, 2×2. Everything else is always 1×1.
Bigger levels give more per cell. Power use of growing modules follows their cells. The 1-wide Nano can use growing modules only up to M2.

## Costs
M1 and M2 cost Lode. M3 and M4 also cost ore from the cargo on board and/or a few pieces of salvage (`modules[].needs`), plus 2 (M3) or 5 (M4) module parts from the lab (`marks[].parts`, `02-resources.md`). Selling gives back half the Lode, no resources.

## Power
- Built-in power = 2 + 1 per engine and laser slot, plus a small built-in battery. A Generator adds power and its own battery.
- Modules draw power only in combat. The battery covers what the generators cannot; outside combat it refills.
- With an empty battery, modules run at power made ÷ power needed, never below 25%. This slows laser damage, engine thrust and shield recharge.
- It never lowers shield points, HP, cargo or base speed, and never switches anything off.

## Garage and shared modules
- Own several ships (one per class), fly one. **Switching ships needs a station.** The garage (Garage key, docked) boards one of yours or buys a class for its price (`data/ships.json`) once your level reaches the class's; the ship you leave waits there and is repaired, and the one you board starts with its whole hull.
- A ship lost in a fight stays yours to buy back for 10% of its price (`data/garage.json` `lostShare`), with no level needed; the free Nano is never lost.
- **Modules can be swapped anywhere**, except in combat. Buying and selling needs a station.
- Each class remembers its setup, even while not owned.
- One owned module can sit in the setups of any number of ships, but one ship cannot use the same copy twice.
- Only selling removes a module from setups, and only where too few copies are left.
- A swap, sale or ship switch that would not leave room for the carried cargo is refused (a switch checks the new ship's own hold, before its cargo modules).
- Fitting never refills shield points or HP.
