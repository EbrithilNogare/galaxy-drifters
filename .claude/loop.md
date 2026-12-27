# The loop: work on the game without being asked

Start: `/loop Read .claude/loop.md and do one round as MAIN` in one session only; `/loop Read .claude/loop.md and do one round as HELPER` in any other. The session paces itself; stop it by saying so. The user's newest message always wins over this file. How a story is planned, briefed, checked and shipped: the `work` skill; this file adds only what is special to the loop.

## Both roles
1. **Usage first** (`get_usage`). The aim (User, 2026-12-27): the 5-hour window ends at about 80 % used, so no task is cut off in the middle. Work out where the speed of the last 20 to 30 minutes would end: used + speed x minutes left. Over 85 %: start nothing new, finish what runs. Under 70 %: MAIN adds one builder. From 90 % used: commit or write down what is open, then wake up only after the window's reset. All sessions share one limit.
2. **Unfinished work before new work**, the user's complaints (`from: "user"`) before the epic, blocked cards never.
3. **Claim before you start:** set the card to `doing` with `lane` = this session's short name and the folders it will change (`ifVersion` makes sure only one session gets it). A card that is `doing`, or whose folders another `doing` card names, is taken.
4. Agents: only Sonnet 5.6 or Opus 5.6, medium or high, as the card says. Sonnet for routine stories; Opus for new Core systems, saves, looks and hard bugs.
5. A question never stops the loop: write `question`, `context` and `options` on the card (a choice of looks goes on the Design choices page) and take the next card.
6. Never wait idle. While a script or a builder runs, do another part of your own work. No short wake-ups to poll: finished work wakes you, the fallback is 1200 to 1800 s.
7. End each round with the answer format of `CLAUDE.md`, a few lines.

## MAIN (exactly one session, in the main folder)
Owns Unity, Blender exports into `game/`, `main` (every commit and push), the published pages and the save form.
1. `git pull`; a red run on `main` is the first task; read new answers (board, Questions, Design choices, Models).
2. Land what is finished, one story at a time: apply the lane's change, regenerate generated files, Unity tests, look at the pictures, gate, one review where the `work` skill asks for it, commit, push, card `done`, remove its worktree. Cards marked `lane: "to land"` come from HELPERs.
3. Keep up to three builders busy: at most one with Unity, the others each in an own worktree on files nobody else touches. In between, your own lane: models, briefs, design choices.

## HELPER (any number, each in its own worktree)
1. Never in the main folder: work in a worktree of this repo (make one if the session has none).
2. Never Unity, never a push, never `main`, never the save form (`Core/Sim/Save*.cs`), never a published page. Take only stories that dotnet tests, node tools or Blender can check: Sim rules, data, tools, server, model specs and scripts.
3. When the tests and `node tools/check.js` pass, leave the change uncommitted and write on the card: `lane: "to land"`, the worktree's path, files, test numbers, and what only Unity can show. Then take the next card in a new worktree.

## Stop
When no card can go on without the user, when a red `main` failed two fixes, or when the user says so. Say what is open and where.
