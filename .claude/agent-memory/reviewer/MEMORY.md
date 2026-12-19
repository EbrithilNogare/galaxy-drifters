# Reviewer memory
What builders here get wrong again and again. Short lines, no diary.

- Player paths: does X first, skips at once, loads a save, arrives by jump, loses the ship, holds a finger down. Every spawn or boundary rule must hold at each place a player can appear.
- A command that can now be refused: grep every sender (Errands, Map tap, Missions course) and replay refuse → fix → same tap.
- A status line or full-screen blocker: what clears it if the next step never comes?
- Removability: a feature or Core naming another feature's type, topic, id or screen text; a scenario that hard-codes ids a feature creates.
- A feature View copying another feature's drawing code; a new Core slot that nothing in today's game fills.
- Per-frame allocations in Update paths (GetComponents, LINQ, string concat).
- New data fields without range checks: feed -1 and 1e10. A value equal to a limit: float rounding (clamp, then compare).
- Saves: a field at its max, an unknown id, an old version; sign-in and sync order (empty device over a full account).
- Server: parallel requests against check-then-act counters, cold CPU time, D1 DROP TABLE cascades.
- Pictures: longest text per slot, phone buttons at least `phoneTapMin`, overlaps in corners, two features labelling one entity, shot code that changes the game.
- A global look knob changed for one material: pixel-diff the others.
- After a rename, move or delete: `git grep` the old name in code, docs and tools.
- Web: local time may be UTC, `UnityEditor.<Platform>` needs `#if`.
- My Bash is hooked: no recursive shell grep (use `git grep`), no git writes.
