---
name: work
description: The orchestrator loop of the AI team - read the board, pick the next task, brief the coder (models it builds itself with the `modeler` skill), run the gate and the reviewer, verify the evidence, commit, learn. Use when the user says "continue", "work", "next task" or asks what is next, and whenever a task is added, changed or finished.
---

# Work: the orchestrator loop

You are the orchestrator (main session, Opus, high effort). You decide, brief, judge evidence, commit and learn; agents build and review. The team, its guardrails and how the user drives it: `docs/agents.md`.

## The board
https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK — data: `db_list` / `db_write`, slug `c9f7e874-8638-431a-81ae-72e063a244d0`, collection `tasks`.
Task: `{ title, note, status, type, priority, size, milestone, blockedBy, question, answer, order }`. `type`: design, art, story, balance, code, server, tools. `priority` 1 high … 3 low. `size` S one session, M a few, L many (split it). `milestone`: `gdd-data.js` → `roadmap`. A note starting `[PC]` needs Unity or Blender on the user's PC.
Status: `idea` → `ready` → `doing` → `check` (the user tries it) → `done`. Only the user moves a task to `done`. New tasks get every field. When `roadmap` changes, republish the page with `gdd-data.js`, `data.gen.js` and `design.gen.js` (`publish_files`; gdd-data.js fails without data.gen.js).
**Next task** = `ready`, nothing in `blockedBy` unfinished, can run in this session (`[PC]` needs `node tools/unity.js compile` to work here), then lowest `priority`, earliest milestone, lowest `order`.
**Focus (user, 2026-12-18):** close M1–M4 into a 30-minute loop the player can play (mine, sell, fit, buy a ship) before anything else; no new proposal rounds or look redos until `npm run playthrough` says the loop holds. A look task is taken only when it blocks that loop.

## Model feedback
The Models page (`design/models.html`, https://claude.ai/artifact/M3wB6NvSt8TaLpQTS64aUH, slug `a25fa58b-9687-4f06-be7e-294fa3a8593a`) keeps the user's notes in its database, collection `feedback`, one doc per model id: `{ text, status, reply, at }`. `status`: `new` (user wrote it) → `doing` → `done` (the AI answered in `reply`; the user can write again, which sets `new`).
At the start of a session, `db_query` `feedback` where `status == "new"`: each is a task. Do it yourself with the `modeler` skill, spec first. When it is done: `blender -b --factory-startup -P art/specfacts.py -- <id>` (Measured block), the two renders in `design/renders/spec/`, then `node tools/models.js pack <dir>` and republish the page with `publish_files` (`index.html`, `models.json`, `q.webp`, `top.webp`), set the doc to `done` with a one-line `reply`. Feedback that needs a decision → `reply` with a question and set `status: "asked"`.

## The loop
0. **Start.** Unfinished work first: a card in `doing`, or changes in `git status --porcelain` that belong to it (its brief's files) → if its last commit is pushed, judge its CI run (green → card to `check`; red → fix); if it has changes in the tree, finish it from step 5; if it cannot be finished now, **park** it: `git stash push -u -m "parked <task>" -- <its files>`, card back to `ready` with the stash name and why in `note`. Changes that belong to no task of ours (the user or another session) are left alone: never finished, stashed or committed. Then `git pull`. Read `.claude/agent-memory/orchestrator/MEMORY.md`. `gh run list --limit 5`: a red run on `main` is the first task. New `answer` on a card, or docs in the Questions page (slug `c3c77ac2-a260-44a3-a870-bc6c92655a27`, collection `answers`, doc id = question id): apply it, log it in `docs/decisions.md`, delete the question from `openQuestions`, delete the answer doc, republish. An answer has `picks` (letters; a variant list may have many), `meta` and `note`: `meta: "ai"` = research and decide yourself (log it as AI); `"idk"` = take the recommendation, or ask again more simply if it matters; `"explain"` = keep the question, rewrite its `info` and options, bump its `round`; a note alone is the user's own answer. After a round: look for conflicts between the picks and with `docs/decisions.md`, then ask the next round (planning rounds: `docs/design/08-progress.md` → The year of play).
   Replies: `db_query` `tasks` for a `replyAt` whose `replySeen` differs: each is the user's word on that card (numbers they measured, what they saw, a wish). Act on it like an answer (a fix → the card back to `ready`; a fact → the right doc), then set `replySeen` to `replyAt`.
   The board's buttons: **Something is wrong** puts a `check` card back in `ready`, priority 1, first in line, with "You (date): …" on top of `note`: that is the user's bug report, fix it first. An `answer` of "You decide…" means `meta: "ai"`, "Please explain…" means `explain` (above). A note starting "AI check" or "Paused" is the AI's own label: remove it when the card changes.
1. **Take** the next task, set it to `doing`.
2. **Think before deciding.** What else does it touch (data, docs, other features, web / Android / iOS, saves, server, CI)? Risks, benefits, can it be undone? A choice not in `docs/decisions.md` → ask the user 2–4 sharp questions with a recommended answer; say it when a wish costs too much, hurts the balance or contradicts a decision. User away → write the question on the card (`question`, plus `context`: what led to it, what each choice changes, with dates and no jargon; `options`: short choices, the recommended one first), take another task. A task stuck after the 2 rounds of step 6 with the user away: park it (step 0) and take another.
3. **Brief** (template below). A small change (a few edits, no Unity or Blender run): do it yourself and go to 5.
4. **Build**: send the builder with the model and effort from the table. One builder at a time (Parallel below).
5. **Gate** (a script, not an agent): `node tools/gate.js --may "<the brief's May change, comma-separated globs>" --before <snapshot>` (take the snapshot before step 4: `node tools/gate.js --snapshot <scratchpad>/before.json`). It runs check.js, the security guard, Unity compile + test when `game/` changed, balance when numbers changed, and fails on files outside the brief. `FAIL` (exit 1) → back to the builder (SendMessage to the same agent keeps its context). `LOOK` (exit 3) → read the diff of the protected files it lists; a removed, loosened or skipped check → ask the user before going on. After the reviewer, `git status --porcelain` must be what it was, apart from its `MEMORY.md`.
6. **Playtest** (a change the player can see or feel): send `playtester` with the scenario; its verdict goes to the reviewer as evidence. **Review**: send `reviewer` (fresh) with the brief and the builder's evidence. No reviewer for a mechanical task (table's first row) or a size S change of docs, data or a tool: the gate and your own look at the diff are enough. `FIX` → builder fixes the must-fix items, then the gate again. At most 2 rounds, then one row up in the table, then stop and ask the user. Better variants: cheap and clearly better → do now; else an idea card. User questions → collect them.
7. **Verify yourself**: open the pictures, read the test numbers and logs. An agent's report is not proof. Visible change → you looked at a picture of it.
8. **Ship**: if anything changed after the last gate run (a fix round), run `node tools/check.js` again first; the pre-commit hook runs the quick checks (memory lengths, copied data numbers) anyway. Stage only the task's files (`git add <paths>`, never `git add -A`: the user or another session may be changing other files; leave those and mention them), commit to `main` (what and why, the attribution lines), push. Wait for the checks it starts with `node tools/ci.js wait check.yml unity-check.yml` in the background (`run_in_background`; the Unity check takes 10–15 min); start a workflow with `node tools/ci.js start <file> -f …`. Never poll `gh` in a loop of your own: the API limit (5,000 calls an hour) is shared by every session and agent; ci.js sleeps to the reset when it runs low. In a `/loop`, leave it to the next firing's step 0. Red → fix now.
9. **Board**: task → `check` only when its checks are green. The user reads it a week later, 100 commits on: fill `when` (date), `commit`, `why` (what it solves, plain words), `try` (numbered steps: where — game link, design doc, models page — what to do, what you should see), `fine` (what "fine, close it" means) and `verdict` (`try` play it, `read` a doc, `look` a picture, `skip` nothing left to check). When a later task changes what an older `check` card shows, write that in the old card's `since`. New ideas → `idea` cards, never extra work now.
10. **Learn** (below). The run-log line goes into the task's own commit; a separate `Process: …` commit only when a rule, check or agent file changed.
11. **Next**: go on while a ready task exists that needs no answer from the user. Else stop and answer in the CLAUDE.md format.

## Unattended (`/loop continue`)
The user may leave the loop running until the plan's limits run out. Each firing does one whole task (steps 0–10), then calls ScheduleWakeup: 60 s when another task is ready; 900 s when waiting for CI; 1800 s when waiting for the user or the usage limit. A firing cut off by the limit leaves work in the tree: the next firing's step 0 finishes or parks it. If the loop itself died, the user types `/loop continue` again. Stop the loop (`stop: true`) when no ready task can be done without the user, or when a red `main` failed 2 fixes; leave the summary in the CLAUDE.md format. Questions go on the cards, never wait in chat.

## Choose agent, model and effort (pass `model` and `effort` in every Agent call)
| Work | Agent | Model | Effort |
|---|---|---|---|
| Mechanical: rename, move, docs or data in sync, small test | coder | sonnet | medium |
| A normal feature (slice features follow m1-fly's pattern), tool, workflow, server route, test suite, a bundle of them | coder | sonnet | high |
| New core system, architecture, a hard bug, speed, after 2 failed rounds (only these: a big bundle is not a reason) | coder | opus | high |
| Any model: by the recipe, parts, exports, a new family or a new look (user, 2026-12-16) | none: the main session builds it itself in this chat, one model at a time, with the `modeler` skill | the session's own | |
| Review (default) | reviewer | sonnet | high |
| Review of a new core system or a risky change (security, saves, guards) | reviewer | opus | high |
| Playtest a visible change (scenario on sim + web, judge the pictures) | playtester | sonnet | high |
Design, story and balance text: do it yourself with the user; agents build what was decided.

## Cost rules (user, 2026-12-10)
- One task per session: after a task ships, tell the user to start a fresh session (`continue`); the orchestrator's own context is the largest cost.
- Briefs are narrow: only the card's Done when; side jobs (agents, refactors, doc sweeps) become cards.
- One web build + play run per task, at the end; in fix rounds use dotnet, Unity compile/test and editor shots.
- Bundle slice tasks that touch the same screen or scene into one brief and one review.

## Brief template (the agent knows nothing else)
```
Task: <board id> — <goal in one sentence>
Done when: <checkable lines, from the card>
Read: <files and sections; big files: what to search>
May change: <paths>        Must not: <paths or things>
Decided already: <decisions.md lines that matter>
Checks: <commands that must pass>      Evidence: <pictures, numbers to return>
```

## Parallel work
Default one builder at a time: commits go straight to `main` and Unity locks its project. Two at once only when the user asks, or when the tasks touch different tools and files (you on a model in Blender + a coder on the server): each with `isolation: worktree` (it branches from `main`, so commit first), merge one by one, run the checks after each. Never two agents running Unity.

## Learn (after every task, in at most 5 minutes)
- Add one line (at most ~200 characters) to the run log in the orchestrator memory: `date · task · agents/model/effort · agent tokens (from the task notifications) · review rounds · CI · what went wrong`. After every 5 tasks, look at the tokens per task and say in the summary whether the single `/loop` session got too costly (decision 2026-12-09).
- Something went wrong or cost too much → fix the cause in the most automatic place: a check in `tools/` > an agent file or this skill > an agent's memory > a board card. Log each process change in `docs/decisions.md` (`Process: …`).
- Never weaken a check, the guard, a hook, a workflow or a permission without the user's yes.
- Keep every memory file under 60 lines: merge repeats into one lesson, delete lessons that became checks or docs.
- Delete `done` tasks older than two weeks.
