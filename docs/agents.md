# The AI team

The loop, the board and where tests run: `.claude/skills/work/SKILL.md`. Each agent: `.claude/agents/<name>.md`.

## How to use it
1. Open a Code session in this folder on the PC (Unity and Blender run only there), **Opus**, effort **High**.
2. Type `continue` for one story, or `/loop Read .claude/loop.md and do one round as MAIN` to let it run (more sessions: `as HELPER`); questions then wait on the cards.
3. Play the game when an epic is finished and say in chat what you dislike. That goes first.

| Agent | Does | Never |
|---|---|---|
| orchestrator (the main session) | plans stories, briefs, judges, ships; builds 3D models | big code |
| coder | Unity C#, tools, workflows, server | git writes, deploys, secrets |
| reviewer | one sharp review of bigger stories | changes files |
| playtester | plays the web build at the end of an epic | changes files |

## Guardrails
- Hooks (`tools/agent-guard.js`): agents only read git and GitHub runs, never deploy or read secret files; no session loops around `gh`. `tools/check.js` tests the hooks.
- Time limits (`tools/limit.js`, every session on the PC): a shell command is killed after its own `timeout`, or 10 minutes (20 in the background), and never runs over 20; only `tools/ci.js wait` may take 90. A job that needs longer belongs in `nightly.yml`.
- `.claude/settings.json` denies secret files and force pushes; GitHub's ruleset protects `main`.
- The gate lists every change to a check, hook, workflow or permission; only the user can allow a looser one.

## Only you
Taste, scope, money, phone tests, accounts, secrets, licences, a looser guardrail.
