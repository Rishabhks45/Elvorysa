#!/usr/bin/env bash
set -euo pipefail
umask 077
: "${PGDATABASE:?Set PGDATABASE explicitly}"
: "${PGHOST:?Set PGHOST explicitly}"
: "${PGUSER:?Set PGUSER explicitly}"
: "${BACKUP_DIR:?Set a protected absolute directory outside the repository}"
case "$BACKUP_DIR" in /*) ;; *) echo "BACKUP_DIR must be absolute" >&2; exit 2;; esac
[[ "$PGDATABASE" =~ ^[a-zA-Z0-9_-]+$ ]] || { echo "Invalid database name" >&2; exit 2; }
mkdir -p "$BACKUP_DIR"
file="$BACKUP_DIR/${PGDATABASE}-$(date -u +%Y%m%dT%H%M%SZ).dump"
[[ ! -e "$file" ]] || exit 2
tmp=$(mktemp "$BACKUP_DIR/.backup.XXXXXXXX")
trap 'rm -f "$tmp"' EXIT
pg_dump --format=custom --no-owner --no-acl --file="$tmp"
pg_restore --list "$tmp" >/dev/null
mv "$tmp" "$file"
sha256sum "$file" > "$file.sha256"
printf 'Backup archive created: %s\n' "$file"
