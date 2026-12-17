#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
export POSTGRES_PASSWORD
POSTGRES_PASSWORD=$(openssl rand -hex 24)
container=$(docker run --rm -d -e POSTGRES_PASSWORD -p 127.0.0.1::5432 postgres:18-alpine)
trap 'docker stop "$container" >/dev/null' EXIT
for attempt in $(seq 1 60); do
    if docker exec "$container" pg_isready -h 127.0.0.1 -U postgres >/dev/null; then break; fi
    sleep 1
done
address=$(docker port "$container" 5432/tcp)
export SPORTS_TEST_DB="Host=127.0.0.1;Port=${address##*:};Database=postgres;Username=postgres;Password=$POSTGRES_PASSWORD"
dotnet run --project tests/BookingChecks
