-- Guest saves (task guest-save-server): one save per device, found by the SHA-256 of a random secret the device made.
-- The secret itself is never stored. Accounts (M6) attach to a guest row later. Never edit this file after it ran: add 0002_….
-- (It was changed once from a 256 KB to a 16 KB limit before its first deploy.)
CREATE TABLE guests (
  id INTEGER PRIMARY KEY,
  secret_hash TEXT NOT NULL UNIQUE,  -- SHA-256 of the device secret, 64 lowercase hex characters
  save BLOB NOT NULL,                -- the bytes the game sent, never parsed here
  save_length INTEGER NOT NULL CHECK (save_length BETWEEN 1 AND 16384),
  save_version INTEGER,              -- the game's save version, from the X-Save-Version header; null when the game sent none
  created INTEGER NOT NULL,          -- milliseconds since 1970 (the server's clock)
  updated INTEGER NOT NULL
);
