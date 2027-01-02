#!/usr/bin/env bash
# Sauvegarde de la base, à lancer chaque nuit par cron (docs/installation-serveur.md). Garde 14 jours.
set -euo pipefail
cd "$(dirname "$0")"
dossier="${CVIA_BACKUP_DIR:-/var/backups/makecvjob}"
umask 077
mkdir -p "$dossier"
fichier="$dossier/makecvjob-$(date +%Y-%m-%d-%H%M).dump"
docker compose exec -T postgres pg_dump -U cvia -Fc cvia > "$fichier.partiel"
# Une sauvegarde coupée en route ne doit pas passer pour une bonne.
docker compose exec -T postgres pg_restore --list < "$fichier.partiel" > /dev/null
mv "$fichier.partiel" "$fichier"
find "$dossier" -name 'makecvjob-*.dump' -mtime +14 -delete
echo "Sauvegarde écrite : $fichier ($(du -h "$fichier" | cut -f1))"
