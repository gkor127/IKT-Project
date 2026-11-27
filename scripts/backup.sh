#!/usr/bin/env bash
# Napi adatbázis-mentés. Cronba felvéve (crontab -e):
#   0 2 * * * /opt/eszkozfoglalo/scripts/backup.sh >> /var/log/eszkozfoglalo-backup.log 2>&1
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
BACKUP_DIR="${BACKUP_DIR:-/var/backups/eszkozfoglalo}"
KEEP_DAYS="${KEEP_DAYS:-14}"

cd "$PROJECT_DIR"
source .env

mkdir -p "$BACKUP_DIR"
FILE="$BACKUP_DIR/db_$(date +%Y-%m-%d_%H%M).sql.gz"

docker compose exec -T db pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" | gzip > "$FILE"
echo "$(date '+%F %T') Adatbázis mentve: $FILE ($(du -h "$FILE" | cut -f1))"

# Hibajegy-fotók (uploads volume)
PHOTOS="$BACKUP_DIR/uploads_$(date +%Y-%m-%d_%H%M).tar.gz"
docker compose exec -T backend tar czf - -C /app/uploads . > "$PHOTOS"
echo "$(date '+%F %T') Fotók mentve: $PHOTOS ($(du -h "$PHOTOS" | cut -f1))"

# Régi mentések törlése
find "$BACKUP_DIR" \( -name 'db_*.sql.gz' -o -name 'uploads_*.tar.gz' \) -mtime +"$KEEP_DAYS" -delete

# TODO: másolat másik gépre, pl.:
# rsync -a "$BACKUP_DIR/" backup@masik-gep:/backups/eszkozfoglalo/
