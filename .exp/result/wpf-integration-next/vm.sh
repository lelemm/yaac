#!/bin/bash
set -eu
out=/tmp/wpf-integration-next-proof
commit=c9f41ad39035d92792330d9910ee85b08883d4bc
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control/control.py
catalog="$out/scenes.json"
deadline=$((SECONDS+180))
until rg -Fqx "Package $package" "$out/windows.log"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
sha256sum "$package/yaac.exe" "$package/wpf/Yaac.WpfPreview.dll" > "$out/package.sha256"
"$control" submit --package "$package" --theme dark --theme light --output "$out/startup" > "$out/startup.log" 2>&1 || true
matrix=()
for scene in 100 100@group d-inbox-inputs d-inbox-many28@min 64@keyboard 34 22 pane-wide-files; do
  matrix+=(--fixture "dark:$scene" --fixture "light:$scene")
done
"$control" submit --package "$package" --scene-catalog "$catalog" "${matrix[@]}" --output "$out/captures" > "$out/captures.log" 2>&1 || true
"$control" probe --package "$package" --scene-catalog "$catalog" --fixture dark:commander-open-proof --fixture light:commander-open-proof --plan ../yaac-capture-control/commander-open-proof.json --output "$out/commander" > "$out/commander.log" 2>&1 || true
"$control" probe --package "$package" --scene-catalog "$catalog" --fixture dark:d-inbox-edit-proof --fixture light:d-inbox-edit-proof --plan ../yaac-capture-control/inbox-edit-proof.json --output "$out/inbox" > "$out/inbox.log" 2>&1
