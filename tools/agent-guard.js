/* Guardrail hook for the AI team's agents (.claude/agents/*.md → hooks). Reads the tool call as JSON on stdin;
   exit code 2 blocks the call and tells the agent why. Rules and why: docs/agents.md → Guardrails.
   node tools/agent-guard.js bash            Bash: no git writes (only the orchestrator commits), no secret files
   node tools/agent-guard.js memory <agent>  Edit/Write: only inside .claude/agent-memory/<agent>/ (guard, reviewer) */
const path = require('node:path');
const GIT_WRITE = /\bgit\s+(-C\s+\S+\s+)?(commit|push|reset|rebase|merge|cherry-pick|revert|tag|clean|stash|checkout|switch|restore|am|apply|filter-branch|filter-repo|update-ref|worktree|branch\s+-[dDmMf])\b/;
const SECRET = /(^|[\\/])\.(env|dev\.vars)(\.[\w-]+)?$/;

function verdict(call, mode, agent) {
  const t = call.tool_input || {};
  if (mode === 'bash') {
    const cmd = String(t.command || '');
    if (GIT_WRITE.test(cmd)) return 'only the orchestrator changes git state (commit, push, branches, history). Leave your work in the files and report it.';
    for (const [word] of cmd.matchAll(/[^\s'"`;|&<>()]+/g))
      if (SECRET.test(word) && !/example$/.test(word)) return `agents never read secret files (${word}); see docs/security.md.`;
    return null;
  }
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
    const why = verdict(JSON.parse(input || '{}'), ...process.argv.slice(2));
    if (why) { process.stderr.write(`Blocked by tools/agent-guard.js: ${why}\n`); process.exitCode = 2; }
  });
}
