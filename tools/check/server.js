/* Check topic: the server (docs/architecture.md → Server). The generated schema.sql and types.ts match the migrations (tools/db.js), the built-in balance config matches data/ (server/gen-config.cjs),
   the Worker type-checks, and its tests pass (the real Worker in a local Workers runtime with a local D1: wrangler's test harness).
   Needs `npm ci` once. On GitHub (CI is set) missing packages fail the check; on a computer without them the step is skipped with a note. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const { root, bad } = require('./ctx');

const tail = run => (run.stdout + run.stderr).trim().split('\n').slice(-15).join('\n');

module.exports = () => {
  const db = require('../db.js');
  for (const f of db.run(true)) bad.push(`${f} is out of date with server/migrations: run node tools/db.js`);

  if (!require('../../server/gen-config.cjs').fresh()) bad.push('server/src/config.gen.ts is out of date with data/: run node server/gen-config.cjs');

  if (!fs.existsSync(path.join(root, 'node_modules', 'wrangler'))) {
    if (process.env.CI) bad.push('server: packages are missing: add "npm ci" before node tools/check.js in the workflow');
    else console.log('server: type-check and tests skipped, packages are missing (run npm ci)');
    return;
  }
  for (const [name, args] of [['typecheck', ['run', 'typecheck']], ['server tests', ['run', 'test', '-w', 'server']]]) {
    const run = spawnSync('npm', args, { cwd: root, encoding: 'utf8', shell: true, timeout: 240000 });
    if (run.status) bad.push(`${name} failed:\n${tail(run)}`);
  }
};
