#!/usr/bin/env bash
# Ham dung chung cho cac thi nghiem e2e. Chay tu THU MUC GOC repo:  bash tools/experiments/e2e/<tn>.sh
# Can: docker compose v2, curl, jq.  Stack: docker compose -f docker/docker-compose.yml up -d --build
set -euo pipefail
API="${API:-http://localhost:${API_PORT:-8080}}"
DC=(docker compose -f docker/docker-compose.yml ${EXTRA_COMPOSE:-})
PW="${DEMO_PASSWORD:-Demo@123}"            # DatabaseSeeder.DemoPassword

need() { command -v "$1" >/dev/null || { echo "Thieu lenh: $1"; exit 1; }; }
need curl; need jq; need docker

login() { # login <email> -> in access token
  curl -fsS -X POST "$API/api/auth/login" -H 'Content-Type: application/json' \
    -d "{\"email\":\"$1\",\"password\":\"$PW\"}" | jq -r '.accessToken'
}
sql()   { "${DC[@]}" exec -T db psql -U ats -d ats -At -F ' | ' -c "$1"; }
title() { printf '\n\033[1m== %s ==\033[0m\n' "$*"; }
note()  { printf '   %s\n' "$*"; }
