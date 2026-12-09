# Reviewer memory
Patterns of mistakes worth catching (not project facts). One line each: date — pattern — how to spot it. Under 60 lines.

- 2026-12-09 — Guardrail docs claim more than the hook enforces (blocklist regex, Bash-only matcher, crash = exit 1 = allowed) — probe `verdict()` with variants (`git -c x commit`, `git pull/add/config`, `gh api`, `wrangler deploy`, globbed secret paths) and pipe bad JSON to the CLI; machine check: yes, a bypass table in check.js.
- 2026-12-09 — Loop steps that edit files after the commit (Learn, run log) leave main dirty for the next task — read the step order against "Ship"; machine check: partly (step 0 refuses a dirty tree).
- 2026-12-09 — My own Bash is hooked too: test strings with git-write words or the secret file name get blocked. Never override git settings, even per process, to simulate another machine (denied): prove it by reading the code.
- 2026-12-09 — Ship models: comments pair an outside feature with an inside one ("airlock under the roof hatch") but the coordinates differ (Nano hatch -.55,1.95 vs airlock .74,.12) — compare the numbers of each paired feature in hull vs floor; machine check: yes (hatch decal xy vs `light_red` anchor xy in check.py).
- 2026-12-09 — Public text "verified" only as links/badges resolving, not as true: read each tag's commit, match picture captions to `design/gdd.html`'s captions, and walk setup commands as a fresh clone against check.js; machine check: partly (check.js could test relative links and img src).
