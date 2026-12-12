-- User's decision 2026-12-12: nicknames are 1 to 32 characters (they were 3 to 20). SQLite cannot change a CHECK, so the table is rebuilt: same columns, new bound, rows copied.
-- D1 always enforces foreign keys, and DROP TABLE users deletes the rows of sessions and saves that point at it (ON DELETE CASCADE): so both are copied aside first and put back after the rename.
-- Also safe on a live database with accounts in it (a test applies 0001 to 0004 over seeded rows).
PRAGMA defer_foreign_keys = on;
CREATE TABLE sessions_keep AS SELECT * FROM sessions;
CREATE TABLE saves_keep AS SELECT * FROM saves;
CREATE TABLE users_new (
  id INTEGER PRIMARY KEY,
  nickname TEXT NOT NULL UNIQUE COLLATE NOCASE CHECK (length(nickname) BETWEEN 1 AND 32), -- as typed, unique ignoring case; the Worker allows only A-Z a-z 0-9 _ -
  password_hash TEXT NOT NULL,       -- bcrypt cost 5 of base64(HMAC-SHA-256(pepper, NFKC password)); the pepper is a Worker secret, never here
  created INTEGER NOT NULL,          -- milliseconds since 1970 (the server's clock)
  deactivated INTEGER                -- null = active; else ms when DELETE /account deactivated it: tokens and sign-in stop, the nickname stays taken, no row is removed
);
INSERT INTO users_new (id, nickname, password_hash, created, deactivated) SELECT id, nickname, password_hash, created, deactivated FROM users;
DROP TABLE users;
ALTER TABLE users_new RENAME TO users;
INSERT INTO sessions SELECT * FROM sessions_keep;
INSERT INTO saves SELECT * FROM saves_keep;
DROP TABLE sessions_keep;
DROP TABLE saves_keep;
