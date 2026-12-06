/* The game's version: X.Y from the newest tag vX.Y, and the number of commits since that tag.
   Tag v0.2 on a commit → that commit is 0.2.0, the next one 0.2.1. Rules: docs/operations.md → Versions.
   node tools/version.js         → 0.1.6
   node tools/version.js --json  → {"version":"0.1.6","commit":"76f82d3"} */
const { execFileSync } = require('node:child_process'), path = require('node:path');
const git = (...a) => execFileSync('git', a, { cwd: path.join(__dirname, '..'), encoding: 'utf8' }).trim();

function version() {
  let tag;
  try { tag = git('describe', '--tags', '--abbrev=0', '--match', 'v[0-9]*.[0-9]*', '--exclude', 'v*.*.*'); }
  catch { throw new Error('No tag like v0.1 found. Fetch tags (git fetch --tags) or create the first one.'); }
  const m = /^v(\d+)\.(\d+)$/.exec(tag);
  if (!m) throw new Error(`Tag ${tag} is not like v0.1`);
  return { version: `${m[1]}.${m[2]}.${git('rev-list', '--count', `${tag}..HEAD`)}`, commit: git('rev-parse', '--short=7', 'HEAD') };
}

module.exports = { version };
if (require.main === module) {
  const v = version();
  console.log(process.argv.includes('--json') ? JSON.stringify(v) : v.version);
}
