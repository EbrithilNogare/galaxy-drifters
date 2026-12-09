---
name: newrelic
description: Read production or dev logs and errors from New Relic (EU) with NRQL through NerdGraph. Use when the user asks what is failing in production, for recent errors or warnings, to check logs, or to debug something a player hit.
---

# Read logs from New Relic

What the log fields mean and which key is which: `docs/operations.md` → Logs: one place, New Relic. This file is only how to query.
**Read-only.** Never print, log, write or commit the key. Change no files unless asked.

## Setup
- Key: user key `NRAK-…` in env `NEW_RELIC_API_KEY`. Not set → stop and tell the user.
- Endpoint (EU, not the US one): `https://api.eu.newrelic.com/graphql`, key in the `API-Key` header.
- Host blocked by the proxy → `read_documentation` topic `environment.network`, tell the user which host to allow.
- Account with logs: `4794324`. The other one (`4794325`, Storage Account) is empty. List with `{ actor { accounts { id name } } }`; check the key with `{ actor { user { name } } }`.

## Rule: always filter by app (mandatory)
The account is shared with 2 other apps. **Every query must have `app = 'galaxy-drifters'` in its WHERE**, and every log line we send must carry `app:"galaxy-drifters"` (the Unity logger, the browser agent and the Worker all set it). A query without it reads other apps' lines and gives wrong answers.
Lines without `app` are not ours: never count them. If a query with the filter is empty, say so; do not drop the filter to find something.

## Query
Build the JSON with `jq` so quotes in NRQL never break; run from `/tmp` or the scratchpad.

```bash
nrql() { # usage: nrql 'SELECT ... SINCE 24 hours ago'
  curl -s -m 60 https://api.eu.newrelic.com/graphql -H "Content-Type: application/json" -H "API-Key: $NEW_RELIC_API_KEY" \
    -d "$(jq -n --arg q "{ actor { account(id: 4794324) { nrql(query: \"$1\") { results } } } }" '{query:$q}')"
}
nrql "SELECT count(*), latest(level) AS lvl, latest(timestamp) AS last FROM Log WHERE app = 'galaxy-drifters' AND level NOT IN ('Info','Debug') SINCE 24 hours ago FACET message LIMIT 50" \
  | jq -r '.data.actor.account.nrql.results[] | [.last,.lvl,.count,.message[0:160]] | @tsv' | sort -rn
```

## Gotchas
- **Look at the real level names first:** `SELECT count(*) FROM Log SINCE 24 hours ago FACET level`. Unity lines arrive capitalised (`Info`, `Warning`, `Error`), the docs say lowercase, so `level IN ('error','warn')` matched nothing. Use `NOT IN ('Info','Debug')` or the exact names.
- See which apps send: `SELECT count(*) FROM Log SINCE 7 days ago FACET app`.
- One `FROM` only. `SELECT ... FROM Log` already has it; a second one is a syntax error.
- `FACET message` plus `latest(timestamp)` gives "grouped by message, newest first": sort the output yourself (`ORDER BY` on it is unreliable).
- Then narrow by `platform` (`web`, `app`, `server`), `environment` (`prod`, `dev`), `version`, `sessionId` when the fields exist. Unity client lines may lack them: check with `SELECT keyset() FROM Log SINCE 1 day ago`.
- Empty result → check `SELECT count(*) FROM Log WHERE app = 'galaxy-drifters' SINCE 7 days ago`: zero means our logging does not send `app` yet or is not set up (the server part is still planned), not that all is well.
- `<color=...>` text in a message is a Unity/DOTween console line (the client), not the Worker. DOTween "Target or field is missing/null" = a tween running on a destroyed object.

## Answer
Short list: what the key/accounts are, counts per message (newest first), likely cause, what is not covered (e.g. server logs missing).
