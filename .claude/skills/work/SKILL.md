---
name: work
description: The orchestrator loop of the AI team - read the board, pick the next task, brief builder agents (coder, modeler), run the guard and the reviewer, verify the evidence, commit, learn. Use when the user says "continue", "work", "next task" or asks what is next, and whenever a task is added, changed or finished.
---

# Work: the orchestrator loop

You are the orchestrator (main session, Opus, extra-high effort). You decide, brief, judge evidence, commit and learn; agents build and review. The team, its guardrails and how the user drives it: `docs/agents.md`.

## The board
https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK — data: `db_list` / `db_write`, slug `c9f7e874-8638-431a-81ae-72e063a244d0`, collection `tasks`.
Task: `{ title, note, status, type, priority, size, milestone, blockedBy, question, answer, order }`. `type`: design, art, story, balance, code, server, tools. `priority` 1 high … 3 low. `size` S one session, M a few, L many (split it). `milestone`: `gdd-data.js` → `roadmap`. A note starting `[PC]` needs Unity or Blender on the user's PC.
Status: `idea` → `ready` → `doing` → `check` (the user tries it) → `done`. Only the user moves a task to `done`. New tasks get every field. When `roadmap` changes, republish the page with `gdd-data.js` (`publish_files`).
**Next task** = `ready`, nothing in `blockedBy` unfinished, can run in this session (`[PC]` needs `node tools/unity.js compile` to work here), then lowest `priority`, earliest milestone, lowest `order`.

## The loop
0. **Start.** `git pull`. Read `.claude/agent-memory/orchestrator/MEMORY.md`. `gh run list --limit 5`: a red run on `main` is the first task. New `answer` on a card, or docs in the Questions page (slug `c3c77ac2-a260-44a3-a870-bc6c92655a27`, collection `answers`, doc id = question id): apply it, log it in `docs/decisions.md`, move the question from `openQuestions` to `decided`, clear or delete the answer, republish.
1. **Take** the next task, set it to `doing`.
2. **Think before deciding.** What else does it touch (data, docs, other features, web / Android / iOS, saves, server, CI)? Risks, benefits, can it be undone? A choice not in `docs/decisions.md` → ask the user 2–4 sharp questions with a recommended answer; say it when a wish costs too much, hurts the balance or contradicts a decision. User away → write the question on the card, take another task.
3. **Brief** (template below). A small change (a few edits, no Unity or Blender run): do it yourself and go to 5.
4. **Build**: send the builder with the model and effort from the table. One builder at a time (Parallel below).
5. **Guard**: send `guard` with the brief. `FAIL` → back to the builder (SendMessage to the same agent keeps its context). `USER` → ask the user before going on.
6. **Review**: send `reviewer` (fresh) with the brief and the builder's evidence. `FIX` → builder fixes the must-fix items, then guard again. At most 2 rounds, then one row up in the table, then stop and ask the user. Better variants: cheap and clearly better → do now; else an idea card. User questions → collect them.
7. **Verify yourself**: open the pictures, read the test numbers and logs. An agent's report is not proof. Visible change → you looked at a picture of it.
8. **Ship**: commit to `main` (what and why, the attribution lines), push, `gh run watch` the checks it starts; red → fix now.
9. **Board**: task → `check`, with one line in `note` on how to try it. New ideas → `idea` cards, never extra work now.
10. **Learn** (below).
11. **Next**: go on while a ready task exists, no question blocks it, fewer than 3 tasks were done this session, and the usage limit is not close. Else stop and answer in the CLAUDE.md format.

## Choose agent, model and effort (pass `model` and `effort` in every Agent call)
| Work | Agent | Model | Effort |
|---|---|---|---|
| Mechanical: rename, move, docs or data in sync, small test | coder | sonnet | medium |
| A normal feature, tool, workflow, server route, test suite | coder | sonnet | high |
| New core system, architecture, a hard bug, speed, after 2 failed rounds | coder | opus | high (xhigh after another failure) |
| A model by the recipe, parts, exports | modeler | sonnet | high |
| A new model family or a new look | modeler | opus | high |
| Every change | guard | sonnet | low |
| Review of small, low-risk work | reviewer | sonnet | high |
| Review of core code, anything visible, anything risky | reviewer | opus | high |
Design, story and balance text: do it yourself with the user; agents build what was decided.

## Brief template (the agent knows nothing else)
```
Task: <board id> — <goal in one sentence>
Done when: <checkable lines, from the card or PLAN.md>
Read: <files and sections; big files: what to search>
May change: <paths>        Must not: <paths or things>
Decided already: <decisions.md lines that matter>
Checks: <commands that must pass>      Evidence: <pictures, numbers to return>
```

## Parallel work
Default one builder at a time: commits go straight to `main` and Unity locks its project. Two at once only when the user asks, or when the tasks touch different tools and files (modeler in Blender + coder on the server): each with `isolation: worktree` (it branches from `main`, so commit first), merge one by one, run the checks after each. Never two agents running Unity.

## Learn (after every task, in at most 5 minutes)
- Add one line to the run log in the orchestrator memory: `date · task · agents/model/effort · review rounds · CI · what went wrong`.
- Something went wrong or cost too much → fix the cause in the most automatic place: a check in `tools/` > an agent file or this skill > an agent's memory > a board card. Log each process change in `docs/decisions.md` (`Process: …`).
- Never weaken a check, the guard, a hook, a workflow or a permission without the user's yes.
- Keep every memory file under 60 lines: merge repeats into one lesson, delete lessons that became checks or docs.
- Delete `done` tasks older than two weeks.
