#!/usr/bin/env bash
# Bazanı və yüklənmiş şəkilləri backups/ qovluğuna yazır, 14 gündən köhnələri silir.
set -euo pipefail
cd "$(dirname "$0")"
umask 077
mkdir -p backups
stamp=$(date +%Y%m%d-%H%M%S)
docker compose exec -T db pg_dump -U zapateria -Fc zapateria > "backups/db-$stamp.dump.tmp"
mv "backups/db-$stamp.dump.tmp" "backups/db-$stamp.dump"
docker compose exec -T web tar cz -C /app/wwwroot/assets images > "backups/images-$stamp.tgz.tmp"
mv "backups/images-$stamp.tgz.tmp" "backups/images-$stamp.tgz"
find backups -type f -mtime +14 -delete
echo "Hazırdır: $stamp"
