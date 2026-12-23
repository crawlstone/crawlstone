#!/usr/bin/env bash
# Runs Crawlstone in Development (fake admin) for a QA pass: serve.sh <port> <database>. Stop it by the printed PID.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__Crawlstone="Host=127.0.0.1;Port=5432;Database=${2:-crawlstone};Username=crawlstone;Password=crawlstone"
exec dotnet run --project src/Crawlstone --no-build --no-launch-profile --urls "http://127.0.0.1:${1:-5080}"
