#!/usr/bin/env bash
set -euo pipefail
evidence="$PWD/target/settings-review"
commit=$(git rev-parse HEAD)
package="$PWD/dist/wpf-capture/$commit"
control="$PWD/../yaac-capture-control/control.py"

for job in opener fallback blank-key; do
    scene=22k
    if [[ "$job" == opener ]]; then
        scene=13
    fi
    "$control" probe --package "$package" --fixture "dark:$scene" --fixture "light:$scene" \
        --plan "$evidence/$job.json" --output "$evidence/$job" > "$evidence/$job.log" 2>&1 || true
done
"$control" submit --package "$package" --fixture dark:22k --fixture light:22k \
    --fixture dark:narrow-360x480-settings-targets --fixture light:narrow-360x480-settings-targets \
    --output "$evidence/paint" > "$evidence/paint.log" 2>&1
