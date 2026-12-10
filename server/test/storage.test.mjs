/* Tests of the storage guard: near D1's size limit no NEW guest is accepted, guests that already have a row keep saving.
   The limit is lowered to 1 byte for this server only (NEW_GUEST_DB_LIMIT_BYTES), so a database with any table is "full". */
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { newKey, start } from './helpers.mjs';

let harness, env, put, get;
before(async () => ({ harness, env, put, get } = await start({ NEW_GUEST_DB_LIMIT_BYTES: '1' })));
after(() => harness.close());

test('a full database refuses a new guest with 503 and what to do, and stores nothing', async () => {
  const key = newKey();
  const res = await put(key, 'x');
  assert.equal(res.status, 503);
  const body = await res.json();
  assert.equal(body.error, 'storage_full');
  assert.match(body.message, /stays saved on this device/);
  assert.equal((await get(key)).status, 404);
});

test('a guest that already has a row keeps saving, and reading works', async () => {
  const key = newKey();
  const hash = createHash('sha256').update(key).digest('hex');
  await env.DB.prepare('INSERT INTO guests (secret_hash, save, save_length, created, updated) VALUES (?1, ?2, 3, 1, 1)').bind(hash, new Uint8Array([97, 98, 99])).run();
  assert.equal(await (await get(key)).text(), 'abc');
  const res = await put(key, 'new');
  assert.equal(res.status, 200);
  assert.equal(await (await get(key)).text(), 'new');
});
