# The AI team

One **orchestrator** runs a loop over the board; **builders** do the work; the **gate** (`tools/gate.js`, every machine check) and a **reviewer** check it. Each agent has its own memory; all share the project's knowledge (CLAUDE.md → Where knowledge lives).

## How to use it
1. Open a Code session in this folder on the PC (Unity and Blender run only there). Pick **Opus** and effort **High**.
2. Type `continue` for one round with you there, or `/loop continue` to leave it running until the limits run out: questions then wait on the cards.
3. Answer its questions (in chat, on the board, or on the Questions page). Finished tasks go straight to `done`; play the game and say in chat what you dislike.
4. Start a new session for the next round. To change how the team works, just say it: the orchestrator edits the files below and logs it in `docs/decisions.md`.

## Who is who
| Agent | File | Does | Never |
|---|---|---|---|
| orchestrator | `.claude/skills/work/SKILL.md` | picks tasks, asks you, briefs, verifies the evidence, commits, learns; builds every 3D model itself (skill `modeler`: Blender by code, check sheets, exports) | builds big code itself, hand-made art |
| coder | `.claude/agents/coder.md` | Unity C#, tools, workflows, server | commits, touches git, reads secrets |
| reviewer | `.claude/agents/reviewer.md` | asks if it can be done better, names variants, judges pictures | changes files |
| playtester | `.claude/agents/playtester.md` | runs scenarios on the Sim and in the web build, opens every picture, judges it against `docs/quality.md` | changes files, builds unasked |
Each agent file names its default model; the orchestrator picks model and effort per task (table in the `work` skill); a builder that fails twice gets a stronger model, then you are asked.

## The loop
Board → think (what else it touches, risks) → ask you if a choice is open → brief → **build** → **gate** → **playtest** (anything the player sees or feels) → **review** → fix (at most 2 rounds) → orchestrator looks at the evidence itself → commit to `main` → GitHub checks → card to `done` → learn → next.

## Memory, skills, knowledge
- **Memory**: `.claude/agent-memory/<agent>/MEMORY.md`, loaded into that agent at start (first 200 lines). Lessons about *how to work*, never project facts. The orchestrator's file also holds the run log.
- **Skills**: `.claude/skills/<name>/SKILL.md`, a repeated job step by step (`work`, `modeler`, `ship-model`). An agent file can preload them.
- **Knowledge**: the docs, each fact in one home (CLAUDE.md table). Agents get file paths in their brief, not copies.

## Guardrails
- Hooks (`tools/agent-guard.js`, on Bash and PowerShell): agents only read git and GitHub runs, never deploy, never read `.env` / `.dev.vars`; the reviewer edits only its own memory, and the orchestrator checks it changed nothing else; only the orchestrator starts GitHub runs (`tools/ci.js start`). Every session, the orchestrator too, has a hook against loops around `gh` (they used up the shared API limit once): `tools/ci.js` waits instead. The hooks stop accidents, not an attacker; `tools/check.js` tests them against every way around them found so far.
- `.claude/settings.json` denies reading secret files and force pushes for every session; GitHub's ruleset on `main` refuses force pushes and deletion anyway (`docs/security.md`).
- The gate lists every change to a check, hook, workflow or permission file; the orchestrator reads it, and only you can say yes to loosening one.
- Machine checks stay the last word: `node tools/check.js` and the security guard before every commit, GitHub's checks after every push.
- Stop rules, parking unfinished work and the unattended loop: the `work` skill.

## Only you
Taste (art, look, feel, story), scope and money, saying what you dislike, phone tests, accounts, secrets and licences, saying yes to a looser guardrail.

## Costs
The plan is Claude Pro: the orchestrator runs at high effort, not extra high. Builders default to Sonnet; Opus works only where the table says. When the limits run out, `/loop` waits and goes on in the next window.

## Getting better
After every task the orchestrator writes a run line and fixes what went wrong in the most automatic place: a machine check first, then an agent's instructions, then its memory. Patterns in the run log show which agent or step needs work.
