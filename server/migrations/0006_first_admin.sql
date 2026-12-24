-- Story admin-roles: makes the first admin (the user confirmed the account is theirs, 2026-12-24). Does nothing when no account has this nickname; it never creates one.
UPDATE users SET role = 'admin' WHERE nickname = 'NOGARE_ADMIN';
