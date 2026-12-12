# Orchestrator memory
Lessons about running the team (how to work, not project facts), then the run log. Under 60 lines: merge, prune.

## Lessons
- 2026-12-09 — Tests passed while the web build drew nothing (models imported with the wrong shader). Ask for a picture of anything visible and open it yourself.
- 2026-12-09 — GitHub keeps one waiting run per concurrency group and cancels the older one: start the next run of the same workflow only after the last one started.

- 2026-12-09 — Review your own guardrails like an attacker would: the first hook was a blocklist on Bash only and failed open; the reviewer found 14 bypasses in one pass.
- 2026-12-09 — A running agent keeps the hooks it started with: after changing an agent file, send a fresh agent, not SendMessage.
- 2026-12-09 — `git add -A` swept someone else's package.json change (Playwright) into my commit: stage the task's paths only.

- 2026-12-10 — A release build-web deploys to Pages: auto mode refuses it, so ask the user; a dev run (artifact only) is fine.
- 2026-12-10 — ProjectSetup.Run rewrites Boot.unity with new random ids: revert that churn, commit only the settings it meant to change.

- 2026-12-10 — Never poll gh in a loop without a pause: an `until` loop with no sleep spent the GitHub API limit in minutes (403 for an hour). Find the run id once after a short wait (Monitor with sleep 10), then `gh run watch`.

## Run log (date · task · agents/model/effort · agent tokens · review rounds · CI · what went wrong)
- 2026-12-09 · unity-spike-build · none (before the team) · 0 · Unity check red 2× (image version 3, Unity rewrote files) · fixed in 3 pushes
- 2026-12-09 · ai-team · guard sonnet/low PASS, reviewer opus/high FIX (8 must-fix), guard again · 27k + 65k + 33k · 1 round · Check green · guardrails too weak, loop left dirty trees
- 2026-12-09 · ai-team-answers · guard sonnet/low FAIL (rule the safety check refused, not written) · reviewer sonnet/high PASS · 22k + 22k · 0 rounds · — · auto mode refused "skip the reviewer for docs": keep reviewing every change
- 2026-12-09 · staging-rule · guard sonnet/low PASS ×2, reviewer sonnet/high FIX (step 0 would stash foreign changes) · 20k + 23k + ? · 1 round · — · lesson: a new rule must be read against every other step
- 2026-12-09 · unity-spike-play (AI half) · coder sonnet/high, guard sonnet/low PASS, reviewer sonnet/high PASS (hardenings done by me) · 112k + 24k + 29k · 0 rounds · Check green · another session committed my package.json in its own commit: two sessions in one tree
- 2026-12-09 · readme · written by me, guard sonnet/low FAIL then PASS, reviewer sonnet/high FIX (5 must-fix) · 40k + 65k + recheck · 1 round · Check on push · checked links resolve, not that claims were true or setup works on a fresh clone
- 2026-12-10 · web-gzip (user's question mid-loop) · me + guard sonnet/low FAIL→PASS ×2, reviewer sonnet/high PASS (variant: project setting) · 26k+30k+33k · 1 round · Check + Unity check green, dev build green · auto mode refuses build-web release (deploys Pages): the user starts it
- 2026-12-10 · model-nano · modeler sonnet/high (blocked: lab too wide → user chose scale) , guard sonnet/low PASS ×2, reviewer opus/high FIX (hatch ≠ airlock, rule doc, skill LAB line) · 260k+22k+70k · 1 round · Check green · a builder that stops and asks with options saved a wrong rebuild
- 2026-12-10 · unity-docs · coder sonnet/high, guard sonnet/low USER→PASS ×2, reviewer opus/high FIX (7 must: gdd.html §tech still old stack, planned things written as existing, lost PLAN settings) · 194k+23k+103k · 1 round · pending · doc rewrites miss hard-coded page text; brief them to grep gdd.html too
- 2026-12-10 · repo-move · coder sonnet/high, committed at the user's request, then reviewer sonnet/high FIX (2 small) · 204k+61k · 0 rounds · green · merged the other session's branch; the new dependency check caught its unlisted action
- 2026-12-10 · web-loader · coder sonnet/high, guard PASS ×2, reviewer opus/high FIX (error path, PWA docs) · 130k+30k+55k · 1 round · green · –2.6 s to first frame
- 2026-12-10 · debug-models · coder sonnet/high, guard FAIL (copied 7.27) →, reviewer opus/high FIX (not really removable) · 263k+22k+82k · 1 round · pending · cells shown as metres: I caught it in the picture, not a test
- 2026-12-10 · build-fast · coder sonnet/high, guard PASS ×2, reviewer opus/high FIX (WebGL-only editor API would break unity-check and phone builds) · 190k+22k+61k · 1 round · pending · platform APIs in Editor code need #if: card build-followups has the check idea
- 2026-12-10 · sim-core · coder opus/high, guard PASS ×2, reviewer opus/high FIX (hostile saves crash/freeze, a ✓ claim without a test, stale plan lines) · 243k+28k+100k · 1 round · pending · ask reviewers to probe loaders with hostile input
- 2026-12-10 · unity-shell · coder opus/high (stopped once by the usage limit, resumed), guard PASS ×2, reviewer opus/high FIX (bake order in editor callers, scan without a positive control) · 283k+28k+100k · 1 round · pending · measure size per dependency: Newtonsoft alone was +2.2 MB
- 2026-12-10 · json-reader · coder sonnet/high, guard PASS ×2, reviewer opus/high FIX (save size cap, proof on Unity's runtime: Mono printed floats differently) · 262k+28k+85k · 1 round · deployed · test engine-free code on Unity's runtime too, not only dotnet
- 2026-12-10 · ore-look (Iron) · modeler sonnet/high, guard PASS, reviewer opus/high FIX (colours in code, centring) · 124k+19k+59k · 1 round · deployed · export all restamps 72 .glb every time: a tool should restore them (card idea)
- 2026-12-10 · model-micro · modeler sonnet/high, guard PASS, reviewer opus/high FIX (doors blocked, stool on walkway) · 209k+20k+88k · 1 round · deploying · props-overlap check would catch it
- 2026-12-10 — Cost review: 37% of the session's tokens were me re-reading my own long conversation; the gate script replaced the guard agent; CI waits only through tools/ci.js. Start a fresh session every 2–3 tasks and after a limit break; open one key picture per task.
- 2026-12-10 · fix-red-main (unity-developer skill 232 > 150 lines, imported by another session) · me + reviewer sonnet/high FIX (UI Toolkit, ECS, HDRP, Cloud Build lines) · 26k · 1 round · green
- 2026-12-10 · model-mili · modeler sonnet/high, gate FAIL (model viewer catalog stale: now in the ship-model skill) → PASS, reviewer opus/high FIX (colour 2 4%, tanks in wall, floating stripes) · 168k+12k+88k · 1 round · green
- 2026-12-10 · deck-core (refactor) · modeler sonnet/high, gate PASS, reviewer sonnet/high PASS (docstring notes by me) · 118k+39k · 0 rounds · green · a byte-identical export + geometry hash is the right proof for a model refactor
- 2026-12-10 · m1-fly · coder opus/high, gate LOOK (expected), reviewer opus/high FIX (play passed only with a locally tweaked play.js, plugin not removable, no data ranges) · 326k+70k+114k · 1 round · pending · rerun the builder's key proof myself with the repo's tools
- 2026-12-10 · ui-kit · coder opus/high, stopped by the user near the 5-hour limit (85%), parked in stash · ? · — · — · check usage (get_usage) before sending an Opus builder; one task per session
- 2026-12-10 — Run log: version-sync (1 FIX round), save-format (1 FIX: spec contradicted 01-ship.md — read the mechanic's doc before a format brief), gate/ci process (1 FIX), play-loop (1 FIX). Gate script worked every time; resumed builders for fixes kept cost low.
- 2026-12-11 · fix-locale (Mac, cs culture: 2 Sim tests red on a clean main) · me + reviewer sonnet/high PASS (variant done: tests under cs-CZ, positive control) · 42k · 0 rounds · pending · a new machine finds machine-dependent bugs: run the checks first on any new session host
- 2026-12-11 · gdd-3d-world (first slice of the L card) · coder sonnet/high, gate PASS ×2, reviewer sonnet/high FIX (remake line named no command) · 113k+45k · 1 round · green · the gdd artifact now reports another org's ownership + outside guests: asked the user before republishing
- 2026-12-11 · ui-kit · coder sonnet/high (switched mid-build to TMP by the user), gate FAIL (folder .meta outside May) → PASS, reviewer opus/high FIX (dead TMP copies, per-frame bar rebuild, weak test, docs) · 434k+158k · 1 round · green · put the folder's own .meta in May globs; this Mac has no Playwright browser (builder wrapped play.js with channel chrome)
- 2026-12-11 · slice-sol · coder sonnet/high, gate PASS, reviewer sonnet/high FIX (no decisions line, removal broke drift.json ids, start view a grey slab, Nano pilot = player) · 332k+98k+51k · 1 round · green · ask builders for a top-down shot of any big model they place near the start
- 2026-12-11 · m2 + slice-fight (bundled, one test pass at the end, by the user's wish) · coder sonnet/high, gate PASS ×2, reviewer sonnet/high FIX (system Send doubled in replays, Mining not removable, rock without look) · 458k+189k+131k · 1 round · green · I caught the angry pilot hiding the player in a picture; bundling 2 features in one brief cost about the same as one feature did before
- 2026-12-11 — User: build several features, then test once; no tests of the obvious; when testing, hunt for the unexpected. Bundled briefs + one end run worked (m2 + slice-fight).
- 2026-12-11 · slice GUI (hud + zoom, trade, fit, level; 2 batches) · coder sonnet/high ×2 (B stopped once on a stale UnityLockfile the guard wouldn't let it delete), gate PASS, reviewer sonnet/high FIX (Fit not the user's design, dead shop items, phone overlaps) · 311k+450k+232k+414k+156k · 1 round · green · a builder replaced a User design with an 'AI' decision line: brief screens with ui.screens' checklist
- 2026-12-12 · planet_terran feedback (Models page note; user said 'all other models': no model or spec gaps found, 94/94 have both) · me + reviewer sonnet/high PASS (3 small fixes: alpha .35, warm cloud, single-sided) · 48k · 0 rounds · Check pending · the Models page artifact belongs to another org with outside guests: asked before republishing
