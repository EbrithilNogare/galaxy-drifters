#!/usr/bin/env bash
# Purpose: what a cloud session (environment "galaxy-drifters env", Ubuntu 24.04) installs before work starts:
# the .NET SDK 10 for the Sim's tests, the npm packages, Playwright's Chromium. Node 22, gh and Chromium are
# pre-installed there. The environment's setup script runs this file (docs/operations.md); safe to run again.
set -euo pipefail
cd "$(dirname "$0")/.."

node -e 'if (+process.versions.node.split(".")[0] < 22) { console.error("node 22 or newer is needed, found " + process.version); process.exit(1); }'

if ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.0\.'; then
  SUDO=""; if [ "$(id -u)" != 0 ]; then SUDO="sudo"; fi
  $SUDO apt-get update -q
  $SUDO apt-get install -y -q dotnet-sdk-10.0
fi

npm ci
npx playwright install chromium
node tools/dotnet.js build
