-- Story admin-roles: what an account may do, and accounts an admin has switched off. Adds two columns only, so the code that is still live keeps working while the deploy applies it.
-- The Worker checks the role's value (src/admin.ts → ROLES), not a CHECK: a CHECK cannot be changed without rebuilding the table.
ALTER TABLE users ADD COLUMN role TEXT NOT NULL DEFAULT 'player'; -- 'player' or 'admin'
ALTER TABLE users ADD COLUMN disabled INTEGER; -- null = active, else ms when an admin disabled it: tokens and sign-in stop until an admin enables it (deactivated is the player's own delete, which no admin undoes)
