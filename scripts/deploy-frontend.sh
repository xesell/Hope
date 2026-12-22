#!/usr/bin/env bash
# Rebuild and start only the Hope frontend on the server.
# Does not start Okoshko. Run from /opt/hope after git pull.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

docker compose -f docker/docker-compose.yml --env-file docker/.env up -d --build web

for i in 1 2 3 4 5 6 7 8; do
  code="$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5020/ || true)"
  if [ "$code" = "200" ]; then
    echo "Hope frontend is up on port 5020."
    exit 0
  fi
  sleep 3
done

echo "Hope frontend did not return HTTP 200 on port 5020." >&2
exit 1
