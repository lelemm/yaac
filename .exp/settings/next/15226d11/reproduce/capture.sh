#!/usr/bin/env bash
set -euo pipefail
sha=$(git rev-parse HEAD)
out="$PWD/target/settings-next"
batch=$1
shift
args=()
for scene do args+=(--fixture "dark:$scene" --fixture "light:$scene"); done
../yaac-capture-control/control.py submit --package "$PWD/dist/wpf-capture/$sha" "${args[@]}" --output "$out/wpf/$batch" | tee "$out/$batch.log"
