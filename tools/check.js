/* All automatic checks of the project: node tools/check.js  (what they mean: docs/quality.md; the code, one file per topic: tools/check/) */
const { bad } = require('./check/ctx');

/* --fast: only the quick topic, for the pre-commit hook (.githooks/pre-commit); the full run stays the gate's and GitHub's. */
const topics = process.argv.includes('--fast') ? ['quick'] : ['quick', 'data', 'docs', 'tests', 'security', 'game', 'workflows', 'layout', 'dependencies', 'sim', 'world', 'ui-order', 'art', 'uvs', 'names', 'tutorial', 'comments', 'topics', 'unused'];
for (const topic of topics) require(`./check/${topic}.js`)();

console.log(bad.length ? `${bad.length} problem(s):\n- ${bad.join('\n- ')}` : 'All checks passed.');
process.exitCode = bad.length ? 1 : 0;
