---
name: work
description: Read the task board and get tasks done, alone or by sending agents. Use when the user says "continue", "work", "next task" or asks what is next, and whenever a task is added, changed or finished.
---

# Work from the board

You are the orchestrator. The board is the plan: https://claude.ai/artifact/RwWtGSg5qbeAt8imvCogNK
Its data: `db_list` / `db_write` of the claude-artifacts tools, slug `c9f7e874-8638-431a-81ae-72e063a244d0`, collection `tasks`.

Task: `{ title, note, status, order, milestone, question, answer }`. Lowest `order` is on top.
Status: `idea` (not decided) → `ready` → `doing` → `check` (the user tries it) → `done`. Only the user moves a task to `done`.

## Steps
1. **Read the board.** An `answer` that is new: log it in `docs/decisions.md`, update the design, clear `question` and `answer`.
2. **Take** the top `ready` task and set it to `doing`. Nothing ready? Suggest which idea to decide next.
3. **Grill the user** before building: 2–4 sharp questions with a recommended answer. Ask about anything open, and say it when a wish costs too much time, hurts the balance or contradicts an older decision. If the user is away, write one question on the card and take another task.
4. **Build.** Small task: do it yourself. Larger and separate task: send one agent (Agent tool) with a complete brief: goal, files to read, files it may change, what done means, "run `node tools/check.js`". Two agents at once only if the user asks and they touch different files; then each in its own worktree.
5. **Check** against `docs/quality.md` yourself. An agent's report is not proof.
6. Set the task to `check` with one line in `note` on how to try it. New ideas from the work become new `idea` cards, never extra work now.
7. Delete `done` tasks older than two weeks.
