---
name: work
description: The orchestrator loop of the AI team - read the board, take the next story of the active epic, plan it, build it with one coder, check, review once, ship. Use when the user says "continue", "work", "next task" or asks what is next, and whenever a story is added, changed or finished.
---

# Work: the orchestrator loop

You are the orchestrator (main session, Opus, high effort): you plan, brief, judge evidence and ship. Tokens go into the game: code first, and short texts in full, plain sentences (cards, briefs and docs too).

## The board
https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK (`db_query`, `db_write`; slug `c9f7e874-8638-431a-81ae-72e063a244d0`, collection `tasks`). Query what you need, never load it all.
- **Epic** (`type: "epic"`): something the user can play at its end. One epic is `doing`; the user tests it when its stories are done, and their feedback goes before new stories.
- **Story**: one feature the player notices = one card, one builder, one commit. `{ ticket (#N, next = highest + 1), model, effort (what a session starts with for it, from the table below; "start ticket #N" means read the card and use these), title, note, status, type, priority 1-3, size S|M|L, milestone, epic, blockedBy, steps, question, answer, order }`. `steps`: the checklist `[{ t, done }]`; its tasks are never cards of their own. `type`: design, art, story, balance, code, server, tools.
- **Status**: `idea` (the backlog) → `ready` (a story of the active epic) → `doing` → `done`.
- **Next story** = first a **user complaint**: a card with `from: "user"` (what the user complained about or asked for in playtests, the Models page or chat), `ready`, nothing in `blockedBy` unfinished, lowest `order` first; only when none is left, a `ready` story of the `doing` epic (lowest `priority`, then `order`). A new complaint becomes a card with `from: "user"`, `priority: 1` before anything else is started.
- New ideas and leftovers go to the backlog as one line. The backlog is sorted only between epics: then merge, drop, and pick the next epic with the user.

## One story
0. **Start.** Unfinished work first (a `doing` card, our own changes in `git status`); others' changes stay alone. `git pull`. `gh run list --limit 8`: a red run on `main`, the nightly one too, is the first task. New answers on cards, the Questions page (slug `c3c77ac2-a260-44a3-a870-bc6c92655a27`, collection `answers`) and the Models page (slug `a25fa58b-9687-4f06-be7e-294fa3a8593a`, collection `feedback`, `status: "new"`) are applied, then closed.
1. **Plan** (you, short, in the card): `Done when` as 3–7 checkable lines from the player's side, the `steps`, what is out. What else does it touch (saves, phone, other features, balance)? A real choice that is not in `docs/decisions.md` → ask, with a recommendation; user away → write `question`, `context`, `options` on the card and take another story.
2. **Design**, only for a new look or an open mechanic: decide it with the user first.
3. **Build**: one builder, brief below. A small change: do it yourself.
4. **Check**: `node tools/gate.js --may "<globs>" --before <snapshot>` once (snapshot before the build: `--snapshot <file>`). Look at the pictures yourself; a report is not proof. `LOOK` → read that diff; a loosened check needs the user's yes.
5. **Review once** (`reviewer`), only for size M or L, saves, security or Core. Must-fix items go back once. Still wrong → change the approach or the model, or ask. Never a third round.
6. **Ship**: stage only the story's files, commit to `main` with the attribution lines, push. Start the next story; CI is judged in the next step 0, or with `node tools/ci.js wait check.yml unity-check.yml` in the background. Red → fix first.
7. **Close**: card `done` with one line on how to try it. Design docs: only what is true now, once per story.

**Circle alarm:** the same thing fails twice, or a story needs more than its plan said → stop, write down the cause in one line, and re-plan or ask. No side refactors, no extra sweeps.

## Where tests run
| Where | What |
|---|---|
| PC, while building | the changed feature's tests (`node tools/dotnet.js test --filter X`), Unity compile, one picture per changed screen |
| PC, once before shipping | the gate: `check.js`, the guard, Unity compile, balance when numbers changed |
| GitHub, every push | `check.yml`, `unity-check.yml` (all Unity tests), the release web build |
| GitHub, every night or by hand | `nightly.yml`: a long AI playthrough, every scenario in the real web build. By hand: `node tools/ci.js start nightly.yml -f hours=24` |

Slow commands that do not depend on each other (Sim scenarios, tests of different features, Blender check pictures) run at the same time in one call, at most three; Unity always alone. A script you write to check or measure something ends in about a minute, unless a reliable answer needs longer. Faster never means fewer checks.

Never heavy runs or loops on the user's PC: `tools/limit.js` kills any command after 20 minutes, so a job that needs longer goes into `nightly.yml`. `playtester` runs once, at the end of an epic.

## Who builds
| Work | Agent, model, effort |
|---|---|
| Mechanical change, small test | coder, sonnet, medium |
| A feature, tool, workflow, server route | coder, sonnet, high |
| New Core system, hard bug, or after a failed fix round | coder, opus, high |
| 3D models | you, with the `modeler` skill |
| Review | reviewer, sonnet, high; opus for saves, security, Core |

Pass `model` and `effort` in every call. Never just wait (user, 2026-12-22): while a builder, gate or CI run goes, other stories run too.
- **Lanes:** one builder in the main folder holds Unity; one or two more in worktrees (`isolation: "worktree"`) on files nobody else touches (Sim, data, tools, server), no Unity, checked by dotnet tests; you build models, briefs and design choices meanwhile.
- Only one lane at a time changes the save form (`Core/Sim/Save*.cs`). Lanes do not write agent memory; they report lessons.
- Taking a lane in: apply its diff to `main` when the Unity lane is free, regenerate the generated files, compile, pictures, gate, commit; one story, one commit. Then remove the worktree.

## Brief
```
Story: <id> — <goal in one sentence>
Done when: <the plan's lines>
Read: <files, sections>      May change: <paths>      Must not: <things>
Decided already: <what matters>
Return: <numbers, pictures>
```

## Records (keep them tiny)
- `docs/decisions.md`: only the user's decisions and choices that are hard to undo. No "— AI" lines for details.
- `.claude/agent-memory/orchestrator/MEMORY.md`: lessons only, no run log. A repeated mistake becomes a check, not a paragraph.

## Unattended
The loop's rules (usage pace, claiming cards, one MAIN session, HELPERs): `.claude/loop.md`.
