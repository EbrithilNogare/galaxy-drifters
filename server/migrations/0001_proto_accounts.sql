-- PROTOTYPE, removed after the test (docs/decisions.md). Accounts and sign-in tokens.
CREATE TABLE users (
  id INTEGER PRIMARY KEY,
  nickname TEXT NOT NULL UNIQUE COLLATE NOCASE,
  email TEXT NOT NULL UNIQUE COLLATE NOCASE,
  salt_c TEXT NOT NULL,      -- salt for the slow hash on the device
  salt_s TEXT NOT NULL,      -- salt for the server's HMAC
  check_value TEXT NOT NULL, -- HMAC-SHA-256(pepper, device hash : salt_s)
  created INTEGER NOT NULL
);
CREATE TABLE sessions (
  token_hash TEXT PRIMARY KEY, -- SHA-256 of the bearer token; the token itself is never stored
  user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  expires INTEGER NOT NULL
);
