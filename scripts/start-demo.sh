#!/bin/sh
set -eu
cd "$(dirname "$0")/.."

# Keep the demo independent of Railway and any other local installation.
config=.sports-demo.env
if [ ! -f "$config" ]; then
    umask 077
    temp=$(mktemp .sports-demo.env.XXXXXX)
    trap 'rm -f "$temp"' EXIT
    {
        echo SITE_HOST=localhost
        echo SPORTS_DEMO_ENABLED=true
        echo SPORTS_ADMIN_EMAIL=admin@example.test
        for key in DB ADMIN CHIEF STAFF CUSTOMER; do
            secret=$(openssl rand -hex 24)
            echo "SPORTS_${key}_PASSWORD=$secret"
        done
    } > "$temp"
    # Publish a complete file without replacing another invocation's credentials.
    ln "$temp" "$config" || test -f "$config"
fi

docker compose --env-file "$config" -p sports-local-demo -f compose.yaml -f compose.demo.yaml up -d --build web
echo "Demo: http://localhost:18080"
echo "Sign-in details: $config (see Dev-Docs/HOSTING.md for account emails)"
