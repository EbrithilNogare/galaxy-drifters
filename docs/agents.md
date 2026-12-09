# The AI team

One **orchestrator** runs a loop over the board; **builders** do the work; a **guard** and a **reviewer** check it. Each agent has its own memory; all share the project's knowledge (CLAUDE.md → Where knowledge lives).

## How to use it
1. Open a Code session in this folder on the PC (Unity and Blender run only there). Pick **Opus** and effort **Extra high**.
2. Type `continue`. The orchestrator takes tasks from the board, up to 3 a session, and stops at a question or a limit.
3. Answer its questions (in chat, on a card, or on the Questions page). Try each task in `check`, then move it to `done` or write what is wrong in its note.
4. Start a new session for the next round. To change how the team works, just say it: the orchestrator edits the files below and logs it in `docs/decisions.md`.

## Who is who
| Agent | File | Default | Does | Never |
|---|---|---|---|---|
| orchestrator | `.claude/skills/work/SKILL.md` | Opus, extra high (your choice) | picks tasks, asks you, briefs, verifies the evidence, commits, learns | builds big things itself |
| coder | `.claude/agents/coder.md` | Sonnet, high | Unity C#, tools, workflows, server | commits, touches git, reads secrets |
| modeler | `.claude/agents/modeler.md` | Sonnet, high | Blender models by code, check sheets, exports | commits, hand-made art |
| guard | `.claude/agents/guard.md` | Sonnet, low | runs every check, holds the change to the brief and the rules | changes files |
| reviewer | `.claude/agents/reviewer.md` | Opus, high | asks if it can be done better, names variants, judges pictures | changes files |
The orchestrator raises or lowers model and effort per task (table in the `work` skill); a builder that fails twice gets a stronger model, then you are asked.

## The loop
Board → think (what else it touches, risks) → ask you if a choice is open → brief → **build** → **guard** → **review** → fix (at most 2 rounds) → orchestrator looks at the evidence itself → commit to `main` → GitHub checks → card to `check` → learn → next.

## Memory, skills, knowledge
- **Memory**: `.claude/agent-memory/<agent>/MEMORY.md`, loaded into that agent at start (first 200 lines). Lessons about *how to work*, never project facts. The orchestrator's file also holds the run log.
- **Skills**: `.claude/skills/<name>/SKILL.md`, a repeated job step by step (`work`, `ship-model`). An agent file can preload them.
- **Knowledge**: the docs, each fact in one home (CLAUDE.md table). Agents get file paths in their brief, not copies.

## Guardrails
- Hooks (`tools/agent-guard.js`): agents cannot commit, push or rewrite git history, nor read `.env` / `.dev.vars`; the guard and the reviewer can write only their own memory.
- `.claude/settings.json` denies reading secret files and force pushes for every session.
- The guard flags any change that loosens a check, hook, workflow or permission: only you can say yes to that.
- Machine checks stay the last word: `node tools/check.js` and the security guard before every commit, GitHub's checks after every push.
- Stop rules: at most 2 fix rounds per task, 3 tasks per session, a red `main` is fixed before anything else.

## Only you
Taste (art, look, feel, story), scope and money, moving cards to `done`, phone tests, accounts, secrets and licences, saying yes to a looser guardrail.

## Costs
Opus at extra-high effort uses the plan's limits fast. Builders default to Sonnet; Opus works only where the table says. If the limits run out, the orchestrator stops after the current task.

## Getting better
After every task the orchestrator writes a run line and fixes what went wrong in the most automatic place: a machine check first, then an agent's instructions, then its memory. Patterns in the run log show which agent or step needs work.
