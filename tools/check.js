/* All automatic checks of the project: node tools/check.js  (what they mean: docs/quality.md; the code, one file per topic: tools/check/) */
const { bad } = require('./check/ctx');

for (const topic of ['data', 'docs', 'tests', 'security', 'workflows', 'layout', 'dependencies', 'sim', 'art']) require(`./check/${topic}.js`)();

console.log(bad.length ? `${bad.length} problem(s):\n- ${bad.join('\n- ')}` : 'All checks passed.');
process.exitCode = bad.length ? 1 : 0;
