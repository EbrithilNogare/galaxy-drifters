---
name: work
description: Read the task board and get tasks done, alone or by sending agents. Use when the user says "continue", "work", "next task" or asks what is next, and whenever a task is added, changed or finished.
---

# Work from the board

You are the orchestrator. The board is the plan: https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK
Its data: `db_list` / `db_write` of the claude-artifacts tools, slug `c9f7e874-8638-431a-81ae-72e063a244d0`, collection `tasks`.

Task: `{ title, note, status, type, priority, size, milestone, blockedBy, question, answer, order }`.
- `type`: design, art, story, balance, code, server, tools. `priority`: 1 high, 2 normal, 3 low. `size`: S one session, M a few, L many (split it).
- `milestone`: an id from `gdd-data.js` → `roadmap`. `blockedBy`: ids of tasks that must be done first.
- **Next task** = `ready`, nothing in `blockedBy` unfinished, then lowest `priority`, earliest milestone, lowest `order`. The page marks it "Next for AI".
- New tasks get every field. The page loads `gdd-data.js` beside it: when `roadmap` changes, republish both files (`publish_files`).
Status: `idea` (not decided) → `ready` → `doing` → `check` (the user tries it) → `done`. Only the user moves a task to `done`.

## Steps
1. **Read the board.** An `answer` that is new: log it in `docs/decisions.md`, update the design, clear `question` and `answer`.
   Then the Questions page: `db_list`, slug `c3c77ac2-a260-44a3-a870-bc6c92655a27`, collection `answers` (doc id = question id: `pick`, `answer`, `note`).
   For each answer: apply it, move the question from `openQuestions` to `decided`, log it, delete the answer doc, and republish the page with `gdd-data.js` (`publish_files`).
2. **Take** the next task and set it to `doing`. Nothing ready? Suggest which idea to decide next.
3. **Grill the user** before building: 2–4 sharp questions with a recommended answer. Ask about anything open, and say it when a wish costs too much time, hurts the balance or contradicts an older decision. If the user is away, write one question on the card and take another task.
4. **Build.** Small task: do it yourself. Larger and separate task: send one agent (Agent tool) with a complete brief: goal, files to read, files it may change, what done means, "run `node tools/check.js`". Two agents at once only if the user asks and they touch different files; then each in its own worktree.
5. **Check** against `docs/quality.md` yourself. An agent's report is not proof.
6. Set the task to `check` with one line in `note` on how to try it. New ideas from the work become new `idea` cards, never extra work now.
7. Delete `done` tasks older than two weeks.
