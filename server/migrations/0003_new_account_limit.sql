-- Task accounts-no-turnstile: at most 3 new accounts per network address a day. Adds one column only, so the code that is still live keeps working while the deploy applies it.
-- A row 'r:<SHA-256 hex of the address key>' holds the start of its day in last_try and the number of accounts made since in used; the other rows leave used at 0.
ALTER TABLE tries ADD COLUMN used INTEGER NOT NULL DEFAULT 0;
