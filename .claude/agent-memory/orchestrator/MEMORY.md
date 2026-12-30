# Orchestrator memory
Lessons about running the team. Short lines, no run log.

- Tests passed while nothing was drawn: open a picture of anything visible yourself.
- Stage only the story's paths; the user or another session may have changes in the same tree.
- Read the mechanic's design doc and where a View root lives before writing a brief; a narrow "May change" that names the wrong file stops the builder.
- Briefs name the off-path player (does X first, skips, loads, jumps, loses the ship) and the longest text for layouts.
- World-size or pacing change: ask for loop times before and after.
- Flaky test: force the suspected cause once; never repeat runs or load this PC.
- `cmd | tail` hides a failed exit code; write long output to a file.
- After a `data/` change: `node server/gen-config.cjs`, `node tools/data.js`. After `package-lock.json` changes: `npm ci`.
- Never poll `gh` in a loop; `node tools/ci.js wait` does it.
- A secret's name proves nothing: the code that puts it into a public build checks its shape.
- `ProjectSetup.Run` rewrites Boot.unity with new ids: revert that churn.
- A running agent keeps its old hooks and instructions: after changing an agent file send a fresh one.
- The Models page belongs to another org with guests: ask before republishing it.
- A new system with a new station or backdrop model needs `node tools/unity.js run GD.EditorTools.ProjectSetup.Run` (SolSetup writes SolModels.asset; commit it, revert Boot.unity churn): the gate and dotnet miss it, only the Unity check fails.
- Unity edit-mode tests run only on GitHub, so a green gate hides three recurring reds: GUI text is drawn in CAPITALS, rect widths are 0, and View tests that list a system's arcs or systems (a new system changes Sol's arcs). Tell every coder, push one story at a time, read CI before the next push.
- A coder that adds a Unity edit-mode test must run `node tools/unity.js test` once (no filter; about 2 min) before reporting: a test that only compiles was red on GitHub (Skip lesson key lookup).
- Never link (`mklink /J`, symlink) `node_modules` into a worktree: `git worktree remove` deletes through the link, and `node_modules` holds a link to `server/` too (2026-12-22: both emptied). A worktree gets its own `npm ci`.
- `art/export.py` with only some models writes a `parts.glb` without the others' parts: take `parts.glb` only from a full export (`all`).
- A worktree made by the Agent tool rewrites `core.hooksPath` to the full path of `.githooks`: the guard still runs, but `check.js` calls the hook off. Set it back with `git config core.hooksPath .githooks` after each one.
- A rule about prices, paints or loot can change `tests/scenarios/*.json`: name that folder in the brief's "May change".
- Read the user's pick on the Design choices page once more right before shipping what was picked: a pick can change while it is being built (planets, J became H).
2026-12-30 — a playtest's finding can be a decision of the user: search docs/decisions.md for its words before fixing it (the way there on the HUD, built and taken out again).
