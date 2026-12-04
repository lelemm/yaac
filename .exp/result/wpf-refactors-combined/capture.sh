#!/bin/bash
set -eu
out=/tmp/wpf-refactors-combined-proof
commit=b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control/control.py
(
 cd "$package"
 sha256sum yaac.exe wpf/Yaac.WpfPreview.dll wpf/Yaac.WpfPreview.exe fixture-scenes.json
) > "$out/package.sha256"
"$control" submit --package "$package" --theme dark --theme light --output "$out/startup" > "$out/startup.log" 2>&1
pairs=()
for scene in 64@keyboard 100@group feedback-960-compaction feedback-1280-compaction 03@from source-hover pane-wide-diff@side narrow-960x600-browser; do
 pairs+=(--fixture "dark:$scene" --fixture "light:$scene")
done
"$control" submit --package "$package" --scene-catalog "$out/scenes.json" "${pairs[@]}" --output "$out/matrix" > "$out/matrix.log" 2>&1
