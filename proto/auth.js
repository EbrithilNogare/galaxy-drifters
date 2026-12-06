/* PROTOTYPE, removed after the test. The device does the slow hash (PBKDF2-SHA-256, 600 000 rounds); the password never leaves it. */
const $ = id => document.getElementById(id);
const enc = new TextEncoder();
const hex = b => [...new Uint8Array(b)].map(x => x.toString(16).padStart(2, '0')).join('');
const KEY = 'gd-proto-token';
const log = line => { $('log').textContent = `${new Date().toLocaleTimeString()}  ${line}\n` + $('log').textContent; };

async function slowHash(password, salt) {
  const t = performance.now();
  const key = await crypto.subtle.importKey('raw', enc.encode(password.normalize('NFKC')), 'PBKDF2', false, ['deriveBits']);
  const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', hash: 'SHA-256', salt: enc.encode(salt), iterations: 600000 }, key, 256);
  const ms = Math.round(performance.now() - t);
  log(`device hash: ${ms} ms`);
  return hex(bits);
}

async function leaked(password) {
  const h = hex(await crypto.subtle.digest('SHA-1', enc.encode(password))).toUpperCase();
  const r = await fetch(`https://api.pwnedpasswords.com/range/${h.slice(0, 5)}`); // only 5 characters leave the device
  return (await r.text()).split('\n').some(line => line.startsWith(h.slice(5)));
}

async function call(method, path, body) {
  const token = localStorage.getItem(KEY);
  const t = performance.now();
  const r = await fetch($('api').value + path, {
    method,
    headers: { ...(body ? { 'content-type': 'application/json' } : {}), ...(token ? { authorization: `Bearer ${token}` } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  });
  const data = await r.json().catch(() => ({}));
  log(`${method} ${path} → ${r.status} in ${Math.round(performance.now() - t)} ms ${JSON.stringify(data.token ? { token: '(hidden)' } : data)}`);
  return { ok: r.ok, status: r.status, data };
}

async function register() {
  const nickname = $('r-nick').value.trim(), email = $('r-email').value.trim(), password = $('r-pass').value;
  if ([...password].length < 12 || [...password].length > 128) return log('password must be 12-128 characters');
  if (await leaked(password)) return log('this password is in known leaks, choose another');
  const salt = hex(crypto.getRandomValues(new Uint8Array(16)));
  const r = await call('POST', '/auth/register', { nickname, email, salt, hash: await slowHash(password, salt) });
  if (r.ok) { localStorage.setItem(KEY, r.data.token); await me(); }
}

async function login() {
  const login = $('l-login').value.trim(), password = $('l-pass').value;
  const start = await call('POST', '/auth/start', { login });
  if (!start.ok) return;
  const r = await call('POST', '/auth/login', { login, hash: await slowHash(password, start.data.salt) });
  if (r.ok) localStorage.setItem(KEY, r.data.token);
  await me();
}

async function me() {
  const r = await call('GET', '/me');
  $('who').textContent = r.ok ? `signed in as ${r.data.nickname}` : 'not signed in';
}

async function logout() {
  await call('POST', '/auth/logout', {});
  localStorage.removeItem(KEY);
  await me();
}

$('register').onclick = register;
$('login').onclick = login;
$('me').onclick = me;
$('logout').onclick = logout;
$('api').onchange = me;
me();
