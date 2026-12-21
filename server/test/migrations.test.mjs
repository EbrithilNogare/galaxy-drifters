/* The migrations on a database that already has rows: 0004 rebuilds the users table (a CHECK cannot be changed in place), and D1 enforces foreign keys, so a careless DROP would delete the sessions and saves of every account. */
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { applyMigrations, start } from './helpers.mjs';

test('0004 keeps the users, sessions and saves that exist, and lets a 1-character nickname in', async () => {
  const s = await start({}, './wrangler.jsonc', { migrate: false });
  try {
    await applyMigrations(s.env, { to: '0003' });
    const db = s.env.DB;
    await db.prepare("INSERT INTO users (id, nickname, password_hash, created) VALUES (7, 'Anna', 'hash', 1000)").run();
    await db.prepare("INSERT INTO sessions (token_hash, user_id, created, expires) VALUES ('t1', 7, 1000, 99999999999999)").run();
    await db.prepare('INSERT INTO saves (user_id, save, save_length, save_version, revision, updated) VALUES (7, ?, 3, 5, 12, 2000)').bind(new Uint8Array([1, 2, 3])).run();
    await assert.rejects(db.prepare("INSERT INTO users (nickname, password_hash, created) VALUES ('x', 'h', 1)").run(), /CHECK/, 'before 0004 one character was refused');

    await applyMigrations(s.env, { from: '0004' });

    assert.deepEqual((await db.prepare('SELECT id, nickname, password_hash, created, deactivated FROM users').all()).results, [{ id: 7, nickname: 'Anna', password_hash: 'hash', created: 1000, deactivated: null }]);
    assert.equal((await db.prepare('SELECT COUNT(*) AS n FROM sessions WHERE user_id = 7 AND token_hash = ?').bind('t1').first()).n, 1, 'the session survived');
    const save = await db.prepare('SELECT revision, save_length, updated FROM saves WHERE user_id = 7').first();
    assert.deepEqual({ ...save }, { revision: 12, save_length: 3, updated: 2000 }, 'the save survived');
    assert.equal((await db.prepare("SELECT COUNT(*) AS n FROM sqlite_master WHERE name LIKE '%\\_keep' ESCAPE '\\' OR name = 'users_new'").first()).n, 0, 'no helper table is left');
    await db.prepare("INSERT INTO users (nickname, password_hash, created) VALUES ('x', 'h', 1)").run();
    await assert.rejects(db.prepare("INSERT INTO users (nickname, password_hash, created) VALUES ('anna', 'h', 1)").run(), /UNIQUE/, 'still unique ignoring case');
    await assert.rejects(db.prepare("INSERT INTO sessions (token_hash, user_id, created, expires) VALUES ('t2', 999, 1, 2)").run(), /FOREIGN/, 'the sessions still point at users');
    await db.prepare('DELETE FROM users WHERE id = 7').run();
    assert.equal((await db.prepare('SELECT COUNT(*) AS n FROM sessions WHERE user_id = 7').first()).n, 0, 'and still cascade');
  } finally { await s.harness.close(); }
});
