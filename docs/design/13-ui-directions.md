# §gui-next — Missions screen: 20 directions and the pick

A canvas of 20 ways to draw the Missions screen on one sample mission: https://claude.ai/artifact/6Q2ibS3eTgjLMtncxzn8Ho (a brief page, 20 boards, a note under each). Its numbers are samples; it was drawn with steel and orange, not in the Console glass look of `docs/design-system.md`, which stays the look. Only the layouts count.
**The pick (2026-12-21, `docs/decisions.md`):** 01 Dispatch Console and 08 Contract Exchange (built), plus the block order of 09, the Ready / Fix chips of 19, orders on the map from 03 and the phone layout of 18 (board tasks).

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

## Still to build
- Active detail in a fixed order: Situation, Mission, Conditions, Support, Payment (09).
- Ready / Fix chips: what a mission needs (level, earlier mission, cargo, fuel cells, weapons) against your ship, in the list and the detail (19).
- Orders on the map, Set course opens it (03). Phones: one card at a time, the next peeking in, 56-unit keys (18).
Already built: 3 contract slots, offers that refresh, one tracked order under the HUD status block, Drop.
