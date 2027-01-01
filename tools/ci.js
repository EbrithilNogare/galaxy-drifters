/* Wait for GitHub runs without burning the API limit (5,000 calls an hour, shared by every session and agent).
   node tools/ci.js wait <workflow.yml>... [--commit <sha>] [--must]   waits for each workflow's run of that commit (default HEAD); --must: a commit without a run fails (the gate before a deploy)
   node tools/ci.js start <workflow.yml> [-f key=value]...    starts a workflow on main, then waits for that run
   Prints one line per run: workflow, conclusion, url. Exit 1 if any run did not succeed. A workflow with a path filter
   that this commit does not touch has no run: that prints "no run" and is not a failure.
   How it stays cheap: it checks the limit first and sleeps to the reset when under 200 calls; it looks for a new run
   at most 25 times, 8 s apart; then one `gh run watch` at 30 s. Never poll gh in a loop of your own: run this in the
   background (run_in_background) and wait for it to finish. */
const { execFileSync, spawnSync } = require('node:child_process'), path = require('node:path');
const root = path.join(__dirname, '..');
const gh = (...a) => execFileSync('gh', a, { cwd: root, encoding: 'utf8' }).trim();
const sleep = s => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, s * 1000);
const [cmd, ...rest] = process.argv.slice(2);

function budget() { // the rate_limit endpoint itself costs nothing
  const core = JSON.parse(gh('api', 'rate_limit', '--jq', '.resources.core'));
  if (core.remaining >= 200) return;
  const wait = Math.max(0, core.reset - Math.floor(Date.now() / 1000)) + 5;
  console.log(`GitHub API: ${core.remaining} calls left, sleeping ${Math.ceil(wait / 60)} min until the reset.`);
  sleep(wait);
}

const runs = workflow => JSON.parse(gh('run', 'list', '--workflow', workflow, '--limit', '10', '--json', 'databaseId,headSha,event'));
function find(workflow, filter) {
  for (let i = 0; i < 25; i++) { // a new run shows up within seconds: ask every 8 s for up to 200 s (it was every 20 s, so a run was noticed up to 20 s late)
    const run = runs(workflow).find(filter);
    if (run) return run.databaseId;
    sleep(8);
  }
  return null;
}

function watch(workflow, id) {
  let r = {};
  for (let i = 0; i < 3 && !r.conclusion; i++) { // a network error ends `gh run watch` early: watch again
    spawnSync('gh', ['run', 'watch', String(id), '--interval', '30', '--exit-status'], { cwd: root, stdio: 'ignore' });
    r = JSON.parse(gh('run', 'view', String(id), '--json', 'conclusion,url'));
  }
  console.log(`${workflow}: ${r.conclusion || 'unfinished'} ${r.url}`);
  return r.conclusion === 'success';
}

function main() {
  const flag = n => { const i = rest.indexOf(n); return i >= 0 ? rest.splice(i, 2)[1] : null; };
  if (cmd === 'wait') {
    const sha = execFileSync('git', ['rev-parse', flag('--commit') || 'HEAD'], { cwd: root, encoding: 'utf8' }).trim();
    const must = rest.includes('--must'); if (must) rest.splice(rest.indexOf('--must'), 1);
    if (!rest.length) throw new Error('wait needs at least one workflow file, e.g. check.yml');
    budget();
    let ok = true;
    for (const w of rest) {
      const id = find(w, r => r.headSha === sha);
      if (id) ok = watch(w, id) && ok; else { console.log(`${w}: no run for ${sha.slice(0, 7)} (its path filter may skip this commit)`); ok = ok && !must; }
    }
    process.exitCode = ok ? 0 : 1;
  } else if (cmd === 'start') {
    const [workflow, ...fields] = rest;
    if (!workflow) throw new Error('start needs a workflow file, e.g. build-web.yml');
    budget();
    const last = Math.max(0, ...runs(workflow).map(r => r.databaseId)); // run ids grow: no clocks involved
    gh('workflow', 'run', workflow, '--ref', 'main', ...fields);
    const id = find(workflow, r => r.event === 'workflow_dispatch' && r.databaseId > last);
    if (!id) throw new Error(`Started ${workflow}, but its run did not show up within 3 min.`);
    process.exitCode = watch(workflow, id) ? 0 : 1;
  } else console.log(require('node:fs').readFileSync(__filename, 'utf8').split('*/')[0].slice(3));
}
try { main(); } catch (e) { console.error(e.message); process.exitCode = 1; }
