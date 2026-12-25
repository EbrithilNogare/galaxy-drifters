/* Makes the one key every Android build is signed with, run once by the user: node tools/android-key.js
   A phone updates the game only when the new APK is signed with the same key as the installed one, so this key is never replaced:
   it stops when GitHub or this computer has one already. The password is made here and never shown.
   Goes to: GitHub secrets ANDROID_KEYSTORE_BASE64 and ANDROID_KEYSTORE_PASS (build-android.yml), and a copy to keep in ~/galaxy-drifters-android-key/. */
const fs = require('node:fs'), os = require('node:os'), path = require('node:path'), crypto = require('node:crypto'), { spawnSync } = require('node:child_process');
const NAME = 'Galaxy Drifters Release Key', ALIAS = 'galaxy-drifters', DAYS = '18250'; // 50 years; build-android.yml looks for NAME in the APK, Build.cs gets ALIAS
const dir = path.join(os.homedir(), 'galaxy-drifters-android-key');

function run(cmd, args, options = {}) {
  const r = spawnSync(cmd, args, { cwd: path.join(__dirname, '..'), encoding: 'utf8', ...options });
  if (r.status !== 0) throw new Error(`${cmd} ${args[0]} failed: ${(r.stderr || r.error?.message || '').trim()}`);
  return r.stdout;
}

function main() {
  if (/^ANDROID_KEYSTORE_/m.test(run('gh', ['secret', 'list']))) throw new Error('GitHub has the Android key already. A new one would stop every installed game from updating.');
  if (fs.existsSync(dir)) throw new Error(`${dir} is there already: a key was made before.`);
  fs.mkdirSync(dir, { mode: 0o700 });   // only this user can open it
  const at = f => path.join(dir, f), pass = crypto.randomBytes(24).toString('hex'), env = { ...process.env, GD_KEY_PASS: pass };
  try {
    fs.writeFileSync(at('password.txt'), pass + '\n', { mode: 0o600 });
    run('openssl', ['req', '-x509', '-newkey', 'rsa:4096', '-nodes', '-sha256', '-days', DAYS, '-subj', `/CN=${NAME}`, '-keyout', at('key.pem'), '-out', at('cert.pem')]);
    run('openssl', ['pkcs12', '-export', '-name', ALIAS, '-inkey', at('key.pem'), '-in', at('cert.pem'), '-out', at('release.keystore'), '-passout', 'env:GD_KEY_PASS'], { env });
    for (const f of ['key.pem', 'cert.pem']) fs.unlinkSync(at(f));
    fs.chmodSync(at('release.keystore'), 0o600);
  } catch (e) { fs.rmSync(dir, { recursive: true }); throw e; } // made by this run and given to nobody yet: the next run starts clean
  run('gh', ['secret', 'set', 'ANDROID_KEYSTORE_BASE64'], { input: fs.readFileSync(at('release.keystore')).toString('base64') });
  run('gh', ['secret', 'set', 'ANDROID_KEYSTORE_PASS'], { input: pass });
  console.log(`Done: GitHub has the Android key.\nPut the two files of ${dir} into your password manager, then delete the folder.\nIf the key is ever lost, installed games can no longer be updated.`);
}

try { main(); } catch (e) { console.error(e.message); process.exitCode = 1; }
