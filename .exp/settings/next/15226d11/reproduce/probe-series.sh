#!/usr/bin/env bash
set -eu
sha=$(git rev-parse HEAD)
base="$PWD/target/settings-next"
plans="$PWD/../wpf-settings/target/settings-evidence/probes"
mkdir -p "$base/native"
status=0
while IFS=$'\t' read -r name scene plan; do
    ../yaac-capture-control/control.py probe --package "$PWD/dist/wpf-capture/$sha" \
        --fixture "dark:$scene" --fixture "light:$scene" --plan "$plans/$plan.json" \
        --output "$base/native/$name" >"$base/native/$name.log" 2>&1 || status=1
done <<'PLANS'
wsl	13d	wsl-chooser-order
ssh	22k	ssh-key-file-navigation
browser	pane-wide-browser	browser-loaded-tab-order
terminal	term-panel-open@search	terminal-search-query
PLANS
exit "$status"
