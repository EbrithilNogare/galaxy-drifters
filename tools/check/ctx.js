/* Shared by the check topics: the repository root, the list of problems, small file helpers. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..', '..'), bad = [];
const read = f => fs.readFileSync(f, 'utf8'), lines = f => read(f).trimEnd().split('\n').length;
const files = (dir, end) => !fs.existsSync(dir) ? [] : fs.readdirSync(dir, { recursive: true }).map(f => path.join(dir, f)).filter(f => end.test(f));
const short = f => path.relative(root, f).replaceAll('\\', '/');

/* Every file of the repository that is not git-ignored (tracked, or new and not yet added), as paths with "/" from the root.
   Files that are tracked but already gone from disk (a move in progress) are left out. */
let listed;
function repoFiles() {
  if (!listed) {
    const run = spawnSync('git', ['ls-files', '--cached', '--others', '--exclude-standard', '-z'], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 });
    if (run.status) throw new Error('git ls-files failed: ' + run.stderr);
    listed = [...new Set(run.stdout.split('\0').filter(Boolean))].filter(f => fs.existsSync(path.join(root, f)));
  }
  return listed;
}

module.exports = { root, bad, read, lines, files, short, repoFiles };
