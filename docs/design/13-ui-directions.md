# §gui-next — New GUI: Missions first (open, waiting for the user's pick)

The pixel GUI (`docs/design-system.md`) matched a pixel game; the world is now low-poly 3D. Missions is the hardest screen, so it tests the new look; the pick later becomes Trade, Garage, Fit, Account and the HUD.
**20 directions drawn on the same sample mission:** https://claude.ai/artifact/6Q2ibS3eTgjLMtncxzn8Ho (a Design canvas: a brief page, 20 boards, a note under each). Numbers on it are samples, not game data.
When the user picks, replace `docs/design-system.md` (do not keep both) and log the pick in `docs/decisions.md`.

## Five questions the Missions screen answers (in this order)
1. **Who asks, and why:** sender, relay delay, their words.
2. **What do I do:** objectives with counts and progress, and conditions.
3. **Where:** system, jumps, fuel cells, zone danger, Set course.
4. **What do I get:** coins, XP, technology, paint; `???` while a discovery is secret.
5. **Can I do it now:** level, earlier mission, ship (cargo, speed, weapons, fuel cells): fix before flying.

## Three kinds, three needs
- **Story missions:** few, rich, read once, never fail. Want the words, a picture, one clear next step.
- **Contracts:** endless, compared. Want sort and filter, pay against time, slots, one-tap accept.
- **Done:** the log; each mission writes one history line (30 in all).

## What one mission carries
Exists in `design/story-data.js`: thread and step, sender, `ask`, goal and `n`, `place`, reward (`gives`, paint, `secret`), `learn`. Contracts: kind, line, pay multiplier.
**New fields the data needs** for complicated missions: `objectives[]` (several, ordered, optional), `conditions[]` ("lights off", "touch nothing"), `needs` (level, earlier mission, ship), and for contracts a client, slots, an offer board with a refresh timer.

## The 20 directions
01 Dispatch Console · 02 Hologram Comms · 03 Chart Table (the map is the screen) · 04 Work Order (a form) · 05 Ticket Board · 06 Route Map (metro lines) · 07 Terminal · 08 Contract Exchange (a table) · 09 Tactical Briefing (numbered paragraphs) · 10 Cockpit Monitors (like Fit) · 11 Honeycomb · 12 Swiss Dispatch · 13 Blueprint Sheet · 14 Flight Planner (bundle jobs on one route) · 15 Captain's Log · 16 Evidence Wall · 17 Radar Scope · 18 Thumb Deck (phone) · 19 Fit Check (ship against mission) · 20 Cinematic.
The brief page scores each on story, many contracts, phone, build cost and fit with the 3D world.

## Suggestion (AI's, not decided)
01 as the skeleton, 08 for the contracts tab, 09's fixed paragraph order, 19's ready / fix chips, 03 for the map, 18 for phones. 04 or 10 if a stronger personality is wanted.

## Decided (2026-12-11)
1. The new look covers everything: HUD bars, menu row, all screens.
2. Contracts: 3 slots at once, abandoning is free.
3. Tracking: one mission shown on the HUD as one line (the user said A or B; A taken, B is a small change later).

## Still open
Which direction (or mix) of the 20.
