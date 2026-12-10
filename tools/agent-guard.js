/* Guardrail hook for the AI team's agents (.claude/agents/*.md → hooks). Reads the tool call as JSON on stdin;
   exit code 2 blocks the call and tells the agent why. Any error also blocks (fail closed).
   It stops accidents, not an attacker. Rules and why: docs/agents.md → Guardrails. Cases: tools/check.js → AI team.
   node tools/agent-guard.js shell           Bash / PowerShell: git and gh only to read, no deploys, no secret files
   node tools/agent-guard.js poll            Bash / PowerShell, every session: no polling loop around gh
   node tools/agent-guard.js memory <agent>  Edit / Write: only inside .claude/agent-memory/<agent>/ (reviewer) */
const path = require('node:path');
const GIT_READ = new Set(['status', 'diff', 'log', 'show', 'blame', 'ls-files', 'ls-tree', 'rev-parse', 'rev-list', 'grep', 'describe', 'shortlog', 'cat-file', 'check-ignore', 'merge-base', '--version']);
const GIT_OPTION_WITH_VALUE = /^(-c|-C|--git-dir|--work-tree|--namespace|--exec-path|--config-env)$/;
const GH_READ = /^(run (list|view|download|watch)|workflow (list|view)|pr (view|list|diff|checks))$/;
const WRANGLER_REMOTE = /^(deploy|publish|secret|rollback|delete|versions|triggers|--remote)$/;
const SECRET = /(^|[\\/'"=])\.(env|dev\.vars)\b/;
const RECURSIVE_GREP = /\b(grep|findstr)\b[^|;&\n]*\s(-[a-zA-Z]*[rR][a-zA-Z]*\b|--recursive|\/s\b)/;

function shell(cmd) {
  const w = cmd.match(/[^\s'"`;|&<>(){}]+/g) || [];
  for (let i = 0; i < w.length; i++) {
    const exe = w[i].split(/[\\/]/).pop().toLowerCase().replace(/\.exe$/, '');
    if (exe === 'git') {
      let j = i + 1;
      while (j < w.length && w[j].startsWith('-') && !GIT_READ.has(w[j])) j += GIT_OPTION_WITH_VALUE.test(w[j]) ? 2 : 1;
      if (!GIT_READ.has(w[j])) return `git ${w[j] || ''}: agents only read git (status, diff, log, show, ...); the orchestrator adds, commits, pulls and pushes.`;
    }
    if (exe === 'gh' && !GH_READ.test(w.slice(i + 1, i + 3).join(' '))) return 'gh: agents only read runs, workflows and pull requests (gh run list/view/download/watch).';
    if (exe === 'wrangler' && w.slice(i + 1).some(x => WRANGLER_REMOTE.test(x))) return 'wrangler: agents run it only locally; deploys and the remote database go through the deploy workflow.';
  }
  for (const word of w) if (SECRET.test(word) && !/example$/i.test(word)) return `agents never read secret files (${word}); see docs/security.md.`;
  if (RECURSIVE_GREP.test(cmd)) return 'a recursive grep in the shell can print secret files: use the Grep tool, it skips ignored files.';
  for (let i = 1; i < w.length - 1; i++)
    if (/^node(\.exe)?$/i.test(w[i - 1].split(/[\\/]/).pop()) && w[i].split(/[\\/]/).pop() === 'ci.js' && w[i + 1] === 'start') return 'tools/ci.js start runs a workflow: only the orchestrator starts runs (agents may use ci.js wait).';
  return poll(cmd);
  return null;
}

/* Every session (settings.json → poll): no loop of our own around gh. The API allows 5,000 calls an hour for all
   sessions and agents together; a loop without a pause used it all up (2026-12-10). tools/ci.js waits cheaply. */
function poll(cmd) {
  return /\b(until|while)\b/.test(cmd) && /\bgh(\.exe)?\s+(run|api|workflow|pr)\b/.test(cmd) ? 'a loop around gh burns the shared GitHub API limit: wait with `node tools/ci.js wait <workflow>` (run_in_background) instead.' : null;
}

function verdict(call, mode, agent) {
  const t = call.tool_input || {};
  if (mode === 'shell') return shell(String(t.command || ''));
  if (mode === 'poll') return poll(String(t.command || ''));
  if (mode === 'memory') {
    const norm = p => { const r = path.resolve(p); return process.platform === 'win32' ? r.toLowerCase() : r; };
    const file = norm(String(t.file_path || t.notebook_path || '')), mine = norm(path.join(__dirname, '..', '.claude/agent-memory', agent || '?')) + path.sep;
    return file.startsWith(mine) ? null : `this agent writes only its memory (.claude/agent-memory/${agent}/). Put the change in your report instead.`;
  }
  return `unknown mode "${mode}"`;
}

module.exports = { verdict };
if (require.main === module) {
  let input = '';
  process.stdin.on('data', d => { input += d; }).on('end', () => {
    let why;
    try { why = verdict(JSON.parse(input), ...process.argv.slice(2)); } catch (e) { why = `the guard hook failed (${e.message}), so the call is blocked.`; }
    if (why) { process.stderr.write(`Blocked by tools/agent-guard.js: ${why}\n`); process.exitCode = 2; }
  });
}
