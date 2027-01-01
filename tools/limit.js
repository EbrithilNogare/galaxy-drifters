/* Time limit for the AI's shell commands on the PC. Claude's own limit only moves a command to the background,
   where it runs for ever (one sat for 6 hours on 2027-01-01). This kills it. Rules: docs/agents.md → Time limits.
     node tools/limit.js hook    PreToolUse hook (.claude/settings.json): notes the command and its deadline
     node tools/limit.js watch   started by the hook: kills the shells past their deadline, exits when none is left
   A killed job still reports exit code 0, so the next call is told what was killed.
   It never blocks a call. Windows only: cloud sessions have their own limits, GitHub has timeout-minutes. */
const fs = require('node:fs'), os = require('node:os'), path = require('node:path'), { spawn, spawnSync } = require('node:child_process');
const dir = path.join(os.tmpdir(), 'gd-limits'), lock = path.join(dir, 'watch.pid'), log = path.join(dir, 'killed.txt');
const MINUTE = 60000, DEFAULT = 10, MAX = 20, WAIT = 90;   // minutes

/* The call's `timeout` if it has one, else 10 minutes; never over 20. Only a wait for GitHub may take 90. */
function minutes(input) {
  if (/(^|&&|;)\s*node +["']?[^ "';]*tools[\\/]ci\.js["']? +wait\b/.test(String(input.command))) return WAIT;
  return input.timeout > 0 ? Math.min(input.timeout / MINUTE, MAX) : input.run_in_background ? MAX : DEFAULT;
}

/* A command as it is found again in a process list. Claude's shell adds quotes, backslashes, `$` and spaces to it,
   and a `< /dev/null` before a pipe or at the end, so both sides drop all of those. */
const norm = s => String(s).replace(/[^!-~]|["'\\$]/g, '').replaceAll('</dev/null', '');

/* The processes to kill for one note: shells that started with the call and carry its command. */
const matches = (note, processes) => processes.filter(p => p.start >= note.at - 5000 && p.start <= note.at + 2 * MINUTE && norm(p.line).includes(note.command)).map(p => p.pid);

function shells() {
  const script = "Get-CimInstance Win32_Process -Filter \"Name='bash.exe' or Name='pwsh.exe' or Name='powershell.exe'\" | ForEach-Object { @{pid=$_.ProcessId; start=([DateTimeOffset]$_.CreationDate).ToUnixTimeMilliseconds(); line=$_.CommandLine} } | ConvertTo-Json -Compress";
  const r = spawnSync('powershell.exe', ['-NoProfile', '-Command', script], { encoding: 'utf8', windowsHide: true, timeout: MINUTE, maxBuffer: 1 << 26 });
  return [].concat(JSON.parse(r.stdout || '[]'));
}

const alive = pid => { try { process.kill(pid, 0); return true; } catch { return false; } };

function hook(call) {
  const input = call.tool_input || {}, command = norm(input.command || '');
  if (process.platform !== 'win32' || !command) return;
  fs.mkdirSync(dir, { recursive: true });
  if (fs.existsSync(log)) {
    const additionalContext = `tools/limit.js killed these commands at their time limit; they did not finish, whatever their exit code says:\n${fs.readFileSync(log, 'utf8')}`;
    fs.rmSync(log, { force: true });
    process.stdout.write(JSON.stringify({ hookSpecificOutput: { hookEventName: 'PreToolUse', additionalContext } }));
  }
  const at = Date.now();
  fs.writeFileSync(path.join(dir, `${at}-${process.pid}.json`), JSON.stringify({ at, until: at + minutes(input) * MINUTE, command, text: String(input.command).slice(0, 200) }));
  if (fs.existsSync(lock) && alive(Number(fs.readFileSync(lock, 'utf8')))) return;
  const child = spawn(process.execPath, [__filename, 'watch'], { cwd: os.tmpdir(), detached: true, stdio: 'ignore', windowsHide: true });
  fs.writeFileSync(lock, String(child.pid));
  child.unref();
}

function watch() {
  const notes = fs.readdirSync(dir).filter(f => f.endsWith('.json')).map(f => path.join(dir, f));
  if (!notes.length) return fs.rmSync(lock, { force: true });
  const due = notes.map(file => ({ file, ...JSON.parse(fs.readFileSync(file, 'utf8')) })).filter(n => n.until <= Date.now());
  if (due.length) {
    const list = shells();
    for (const note of due) {
      const found = matches(note, list);
      for (const pid of found) spawnSync('taskkill', ['/T', '/F', '/PID', String(pid)], { windowsHide: true });
      if (found.length) fs.appendFileSync(log, `- ${note.text}\n`);
      fs.rmSync(note.file, { force: true });
    }
  }
  setTimeout(watch, 15000);
}

module.exports = { minutes, norm, matches };
if (require.main === module) {
  if (process.argv[2] === 'watch') watch();
  else {
    let input = '';
    process.stdin.on('data', d => { input += d; }).on('end', () => {
      try { hook(JSON.parse(input)); } catch (e) { process.stderr.write(`tools/limit.js: ${e.message}\n`); process.exitCode = 1; }   // 1: a warning, the call still runs
    });
  }
}
