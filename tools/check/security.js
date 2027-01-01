/* Check topic: security (docs/security.md): the AI team's hooks and memory (their length: quick.js), the agent guard's cases, the secret guard,
   and on a computer (not GitHub) the pre-commit hook switched on. */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const { root, bad, read, lines, files, short } = require('./ctx');

module.exports = () => {
  /* The AI team (docs/agents.md): every agent keeps its git hook and its memory, spawns no agents; memories stay short. */
  for (const f of files(path.join(root, '.claude/agents'), /\.md$/)) {
    const name = path.basename(f, '.md'), head = read(f).split('\n---')[0], no = why => bad.push(`${short(f)}: ${why}`);
    if (!new RegExp(`^name: ${name}$`, 'm').test(head)) no(`name must be ${name}`);
    if (!/^model: (sonnet|opus|haiku|fable)$/m.test(head)) no('needs a model');
    if (!/^disallowedTools:.*\bAgent\b/m.test(head)) no('must not spawn agents (disallowedTools: Agent)');
    if (!/matcher: Bash\|PowerShell\n\s+hooks:\n\s+- type: command\n\s+command: node "\$CLAUDE_PROJECT_DIR\/tools\/agent-guard\.js" shell/.test(head.replace(/\r/g, ''))) no('lost its shell hook (matcher Bash|PowerShell → tools/agent-guard.js shell)');
    for (const [, script] of head.matchAll(/command: node "\$CLAUDE_PROJECT_DIR\/([^"]+)"/g)) if (!fs.existsSync(path.join(root, script))) no(`its hook runs ${script}, which does not exist (a missing hook lets every call through)`);
    if (/^tools:/m.test(head) && !/^tools:.*\b(Edit|Write)\b/m.test(head) && !head.includes(`agent-guard.js" memory ${name}`)) no('read-only agent must keep its memory-only write hook');
    if (!fs.existsSync(path.join(root, '.claude/agent-memory', name, 'MEMORY.md'))) no(`has no .claude/agent-memory/${name}/MEMORY.md`);
  }
  const { verdict } = require('../agent-guard.js');
  const SHELL_CASES = { // command → must it be blocked? Every bypass found in a review becomes a line here.
    'git status': 0, 'git diff HEAD': 0, 'git log --oneline -5': 0, 'git -C game status': 0, 'git show HEAD:CLAUDE.md': 0, 'git grep TOKEN': 0,
    'gh run list --limit 5': 0, 'gh run view 1 --log-failed': 0, 'npx wrangler dev': 0, 'node tools/unity.js test': 0, 'cat .env.example': 0, 'rg TOKEN': 0,
    'git commit -m x': 1, 'git push': 1, 'git -c user.name=x commit': 1, 'git --no-pager commit': 1, 'git.exe commit': 1, 'bash -c "git commit"': 1,
    'git pull': 1, 'git add -A': 1, 'git rm x': 1, 'git config core.hooksPath ""': 1, 'git stash': 1, 'git reset --hard': 1,
    'gh api -X PUT repos/x/contents/y': 1, 'gh workflow run deploy-server.yml': 1, 'gh auth token': 1, 'npx wrangler deploy': 1, 'wrangler d1 execute db --remote --command x': 1,
    'cat .env': 1, 'cat ./.env*': 1, 'Get-Content server/.dev.vars': 1, 'grep -r TOKEN .': 1, 'grep -rn x .': 1,
    'node tools/ci.js start build-web.yml -f dev=false': 1, 'node tools/ci.js wait check.yml': 0, 'node "tools/ci.js" "start" x.yml': 1, "node 'tools/ci.js' start x.yml": 1,
    'node.exe tools\\ci.js start x.yml': 1, 'git grep "ci.js start" docs': 0, 'until [ -n "$id" ]; do id=$(gh run list); done': 1, 'while ($true) { gh run view 1 }': 1,
  };
  for (const [cmd, blocked] of Object.entries(SHELL_CASES))
    if (!!verdict({ tool_input: { command: cmd } }, 'shell') !== !!blocked) bad.push(`tools/agent-guard.js: "${cmd}" should be ${blocked ? 'blocked' : 'allowed'}`);
  for (const [cmd, blocked] of Object.entries({ 'until [ -n "$id" ]; do id=$(gh run list); done': 1, 'gh run watch 1 --interval 60': 0, 'node tools/ci.js start build-web.yml': 0, 'git push': 0 }))
    if (!!verdict({ tool_input: { command: cmd } }, 'poll') !== !!blocked) bad.push(`tools/agent-guard.js poll: "${cmd}" should be ${blocked ? 'blocked' : 'allowed'}`);
  if (!/agent-guard\.js\\?" poll/.test(read(path.join(root, '.claude/settings.json')))) bad.push('.claude/settings.json lost its poll hook (PreToolUse Bash|PowerShell → tools/agent-guard.js poll)');
  if (!/limit\.js\\?" hook/.test(read(path.join(root, '.claude/settings.json')))) bad.push('.claude/settings.json lost its time limit hook (PreToolUse Bash|PowerShell → tools/limit.js hook)');
  const { minutes, matches, norm } = require('../limit.js');
  for (const [input, want] of [[{ command: 'x' }, 10], [{ command: 'x', run_in_background: true }, 20], [{ command: 'x', timeout: 60000 }, 1], [{ command: 'x', timeout: 7200000 }, 20], [{ command: 'grep "node tools/ci.js wait" x' }, 10], [{ command: 'node tools/ci.js wait check.yml', run_in_background: true }, 90]])
    if (minutes(input) !== want) bad.push(`tools/limit.js: ${JSON.stringify(input)} should get ${want} minutes`);
  const note = { at: 100000, command: norm("cd x && node -e 'a(\"b\")'") }, quoted = `bash -c "eval 'cd x && node -e '\\''a(\\"b\\")'\\'''"`;
  if (norm(`a "b\\\\c $?" | d`) !== norm(`eval 'a \\"b\\'$'''\\c $?\\" < /dev/null | d'`).slice(4)) bad.push('tools/limit.js must see through the quoting of Claude\'s shell');
  if (matches(note, [{ pid: 1, start: 100500, line: quoted }, { pid: 2, start: 900000, line: quoted }, { pid: 3, start: 100500, line: 'bash -c ls' }]).join() !== '1') bad.push('tools/limit.js must find its own command in the process list, and no other');
  const { glob, parseStatus } = require('../gate.js');
  const GLOBS = [['game/**/x.cs', 'game/x.cs', 1], ['game/**/x.cs', 'game/a/b/x.cs', 1], ['game/**/x.cs', 'game/ax.cs', 0], ['tools/*.js', 'tools/check/a.js', 0],
    ['tools/*.js', 'tools/gate.js', 1], ['docs/', 'docs/design/12-save.md', 1], ['a.md', 'aXmd', 0], ['tests/saves/**', 'tests/saves/v2.json', 1]];
  for (const [g, f, hit] of GLOBS) if (glob(g).test(f) !== !!hit) bad.push(`tools/gate.js glob "${g}" should ${hit ? '' : 'not '}match ${f}`);
  if (parseStatus(' M a b.md\0R  new name.cs\0old.cs\0?? x/y.js\0').join('|') !== 'a b.md|new name.cs|x/y.js') bad.push('tools/gate.js parseStatus reads git status -z wrong');
  const crash = spawnSync(process.execPath, [path.join(root, 'tools/agent-guard.js'), 'shell'], { input: 'not json', encoding: 'utf8' });
  if (crash.status !== 2) bad.push('tools/agent-guard.js must block (exit 2) when its input is broken');
  
  const { problems } = require('../guard.js');
  const GUARD_CASES = [ // [file, one line, must the guard stop it?] Every rule has a bad sample; good ones prove it is not too wide.
    ['server/src/log.ts', `const key = '${'eu01x' + '0'.repeat(31) + 'NRAL'}';`, 1], ['server/src/log.ts', `const key = '${'f'.repeat(36) + 'NRAL'}';`, 1], // New Relic licence keys, EU (eu01x…) and US form: made at run time so this file holds none
    ['server/src/log.ts', `const key = '${'eu01x' + '0'.repeat(31) + 'NRJB'}';`, 1], // the API-keys form of the browser key: public in a build, never in a commit
    ['server/src/log.ts', `const key = '${'NRBR-' + 'a'.repeat(24)}';`, 1], // the NRBR- form of the browser key
    ['game/Assets/_Game/App/View/Net.cs', 'request.certificateHandler = new AcceptAll();', 1], ['game/Assets/_Game/App/View/Net.cs', 'class AcceptAll : CertificateHandler { }', 1], ['game/Assets/_Game/App/View/Net.cs', 'class AcceptAll : UnityEngine.Networking.CertificateHandler { }', 1], ['game/Assets/_Game/App/View/Net.cs', 'var h = (CertificateHandler)null;', 1],
    ['game/Assets/_Game/App/View/Net.cs', 'ServicePointManager.ServerCertificateValidationCallback = (a, b, c, d) => true;', 1],
    ['game/Assets/_Game/App/View/Saves.cs', 'new BinaryFormatter().Deserialize(stream);', 1],
    ['game/Assets/_Game/App/View/Login.cs', 'PlayerPrefs.SetString("token", value);', 1], ['game/Assets/_Game/App/View/SessionStore.cs', 'PlayerPrefs.SetString("token", value);', 0],
    ['game/Assets/_Game/App/View/Login.cs', 'Debug.Log($"signed in with {token}");', 1], ['game/Assets/_Game/App/View/Login.cs', 'Debug.LogError("bad password " + password);', 1],
    ['game/Assets/_Game/App/View/Login.cs', 'Debug.Log("signed in"); PlayerPrefs.SetInt("volume", 3);', 0], ['game/Assets/_Game/App/View/Net.cs', 'request.certificateHandler = pin; // guard:allow pinned key, review 2027', 0],
    ['game/Assets/_Game/Platform/Web/Store.jslib', 'localStorage.setItem("token", t);', 1], ['game/Assets/_Game/Platform/Web/Store.jslib', 'eval(code);', 1],
    ['game/Assets/WebGLTemplates/GD/TemplateData/boot.js', 'el.innerHTML = message;', 1], ['game/Assets/_Game/Platform/Web/Store.jslib', 'el.textContent = message;', 0],
  ];
  for (const [file, line, stop] of GUARD_CASES)
    if (!!problems(file, line).length !== !!stop) bad.push(`tools/guard.js: "${line}" in ${file} should be ${stop ? 'stopped' : 'let through'}`);

  const guard = spawnSync(process.execPath, [path.join(root, 'tools/guard.js')], { encoding: 'utf8' });
  if (guard.status) bad.push(guard.stderr.trim());
  if (!process.env.CI && spawnSync('git', ['config', 'core.hooksPath'], { cwd: root, encoding: 'utf8' }).stdout.trim() !== '.githooks')
    bad.push('the security hook is off: run  git config core.hooksPath .githooks');
};
