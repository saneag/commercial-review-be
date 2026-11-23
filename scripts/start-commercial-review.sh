#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"

if (( EUID != 0 )); then
    exec sudo -- bash "$SCRIPT_DIR/start-commercial-review.sh" "$@"
fi

# Works for manual invocation and for the systemd boot service.
systemctl start docker
export COMPOSE_PARALLEL_LIMIT=1
exec 9>/run/lock/commercial-review-start.lock
flock -n 9 || { echo "Commercial Review startup is already running." >&2; exit 1; }
exec python3 "$SCRIPT_DIR/start-commercial-review.py" "$@"
