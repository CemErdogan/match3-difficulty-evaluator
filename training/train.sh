#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
RUN_ID="${1:-match3-ppo}"
GRPC_PYTHON_BUILD_SYSTEM_ZLIB=true uv sync --quiet
uv run mlagents-learn config/match3_ppo.yaml --run-id="$RUN_ID" --results-dir results "${@:2}"
