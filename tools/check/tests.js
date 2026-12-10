/* Check topic: scripts that test themselves: the ship rules and the pace of the year. */
const path = require('node:path'), { spawnSync } = require('node:child_process');
const { root, bad } = require('./ctx');

module.exports = () => {
  for (const script of ['design/ship-rules.test.js', 'tools/balance.js']) {
    const run = spawnSync(process.execPath, [path.join(root, script)], { encoding: 'utf8' });
    if (run.status) bad.push(`${script} failed:\n${(run.stdout + run.stderr).trim().split('\n').slice(-12).join('\n')}`);
  }
};
