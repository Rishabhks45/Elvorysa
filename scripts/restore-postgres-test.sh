#!/usr/bin/env bash
set -euo pipefail
: "${PGDATABASE:?Set an isolated restore-test database}"
: "${PGHOST:?Set PGHOST explicitly}"
: "${PGUSER:?Set PGUSER explicitly}"
[[ "$PGDATABASE" == *_restore_test ]] || { echo "Refusing restore outside a *_restore_test database" >&2; exit 2; }
[[ $# == 1 && -f "$1" ]] || { echo "Usage: bash scripts/restore-postgres-test.sh /path/to/archive.dump" >&2; exit 2; }
archive=$(realpath "$1")
sha256sum -c "$archive.sha256"
tables=$(psql -X -v ON_ERROR_STOP=1 -Atqc "SELECT count(*) FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema')")
[[ "$tables" == 0 ]] || { echo "Restore target is not empty" >&2; exit 2; }
pg_restore --exit-on-error --single-transaction --no-owner --no-acl --dbname="$PGDATABASE" "$archive"
psql -X -v ON_ERROR_STOP=1 -c 'SELECT count(*) AS restored_tables FROM information_schema.tables WHERE table_schema = current_schema();'
echo "Restore completed. Verify migrations, record counts, application startup, and business-ledger reconciliation before marking recovery tested."
