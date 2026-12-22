#!/usr/bin/env bash
# Runs Flint in Development (fake admin) for a QA pass: serve.sh <port> <database>. Stop it by the printed PID.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__Flint="Host=127.0.0.1;Port=5432;Database=${2:-flint};Username=flint;Password=flint"
exec dotnet run --project src/Flint --no-build --no-launch-profile --urls "http://127.0.0.1:${1:-5080}"
