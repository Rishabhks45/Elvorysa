#!/usr/bin/env bash
set -euo pipefail
: "${API_ORIGIN:?Set the staging API origin}"
: "${WEB_ORIGIN:?Set the staging storefront origin}"
[[ "$API_ORIGIN" == https://* && "$WEB_ORIGIN" == https://* ]] || { echo "Use HTTPS staging origins" >&2; exit 2; }
curl --fail --silent --show-error --max-time 15 "$API_ORIGIN/api/v1/health/ready"
for path in / /shop /brands /offers /collections /help /robots.txt /sitemap.xml; do
  printf '\nChecking %s\n' "$path"
  curl --fail --silent --show-error --max-time 30 --output /dev/null "$WEB_ORIGIN$path"
done
echo "HTTP smoke checks passed. This does not verify browser interaction, SMTP or payment settlement."
