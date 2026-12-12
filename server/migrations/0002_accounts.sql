-- Accounts (task accounts-server): a nickname and a password, sign-in tokens, the account's save with revisions, and the time of the latest password try.
-- Adds tables only, so the code that is still live keeps working while the deploy applies it. Never edit this file after it ran: add 0003_….
CREATE TABLE users (
  id INTEGER PRIMARY KEY,
  nickname TEXT NOT NULL UNIQUE COLLATE NOCASE CHECK (length(nickname) BETWEEN 3 AND 20), -- as typed, unique ignoring case; the Worker allows only A-Z a-z 0-9 _ -
  password_hash TEXT NOT NULL,       -- bcrypt cost 5 of base64(HMAC-SHA-256(pepper, NFKC password)); the pepper is a Worker secret, never here
  created INTEGER NOT NULL,          -- milliseconds since 1970 (the server's clock)
  deactivated INTEGER                -- null = active; else ms when DELETE /account deactivated it: tokens and sign-in stop, the nickname stays taken, no row is removed
);

CREATE TABLE sessions (
  token_hash TEXT PRIMARY KEY,       -- SHA-256 of the sign-in token, 64 lowercase hex characters; the token itself is never stored
  user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  created INTEGER NOT NULL,
  expires INTEGER NOT NULL           -- after this the token is refused; the daily cleanup deletes the row
);
CREATE INDEX sessions_user ON sessions (user_id);
CREATE INDEX sessions_expires ON sessions (expires);

CREATE TABLE saves (
  user_id INTEGER PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE, -- one save per account
  save BLOB NOT NULL,                -- the bytes the game sent, never parsed here
  save_length INTEGER NOT NULL CHECK (save_length BETWEEN 1 AND 16384),
  save_version INTEGER,              -- the game's save version, from the X-Save-Version header; null when the game sent none
  revision INTEGER NOT NULL CHECK (revision >= 1), -- a new row starts at its time in ms (so a revision never repeats), +1 for every stored PUT; a PUT must name the revision it replaces
  updated INTEGER NOT NULL
);

CREATE TABLE tries (
  subject TEXT PRIMARY KEY,          -- 'n:<SHA-256 hex of the lowercased nickname>' (sign-in, also for unknown nicknames) or 'u:<user id>' (password change, account delete)
  last_try INTEGER NOT NULL          -- ms of the latest try, right or wrong: one try per 2 seconds; the daily cleanup deletes rows older than 15 minutes
);
