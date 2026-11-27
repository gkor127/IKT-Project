#!/usr/bin/env bash
# Visszaállítás mentésből.  Használat: ./scripts/restore.sh /var/backups/eszkozfoglalo/db_2026-11-27_0200.sql.gz
# FIGYELEM: a jelenlegi adatbázis tartalma elvész!
set -euo pipefail

if [ $# -ne 1 ] || [ ! -f "$1" ]; then
  echo "Használat: $0 <mentés.sql.gz>"
  exit 1
fi

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
cd "$PROJECT_DIR"
source .env

read -r -p "Biztosan felülírod az adatbázist a(z) $1 mentéssel? (igen/nem) " valasz
[ "$valasz" = "igen" ] || { echo "Megszakítva."; exit 1; }

docker compose stop backend
docker compose exec -T db psql -U "$POSTGRES_USER" -d postgres -c "DROP DATABASE IF EXISTS $POSTGRES_DB;"
docker compose exec -T db psql -U "$POSTGRES_USER" -d postgres -c "CREATE DATABASE $POSTGRES_DB;"
gunzip -c "$1" | docker compose exec -T db psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" > /dev/null
docker compose start backend

echo "Visszaállítás kész."
