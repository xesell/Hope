#!/usr/bin/env bash
# Rebuild and start only the Hope frontend on the server.
# Does not start Okoshko. Run from /opt/hope after git pull.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

compose=(docker compose -f docker/docker-compose.yml --env-file docker/.env)

if [ ! -f docker/auth-appsettings.Production.json ]; then
  echo "Missing docker/auth-appsettings.Production.json with Admin credentials." >&2
  exit 1
fi

for svc in auth core photos web; do
  "${compose[@]}" build "$svc"
done

"${compose[@]}" up -d auth core photos web

for i in 1 2 3 4 5 6 7 8 9 10; do
  code="$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5020/ || true)"
  pets="$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5020/pets || true)"
  admin="$(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:5020/admin || true)"
  if [ "$code" = "200" ] && [ "$pets" = "200" ] && [ "$admin" = "200" ]; then
    echo "Hope frontend is up on port 5020."
    exit 0
  fi
  sleep 3
done

echo "Hope frontend did not return HTTP 200 on port 5020." >&2
exit 1
