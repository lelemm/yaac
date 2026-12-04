#!/bin/bash
set -eu
out=/tmp/wpf-commander-continuity-final
commit=ed0beb59e518d7e6cf2bcba066768d4c81bba770
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control
deadline=$((SECONDS+420))
until rg -Fqx "Package $package" "$out/windows.log"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
(
  cd "$control"
  sha256sum control.py worker.ps1 fixture-pair.ps1 native-probe.ps1 commander-type-enter-proof.json commander-pointer-back-proof.json
) > "$out/native-harness.sha256"
for scene in commander-type-enter-proof commander-pointer-back-proof; do
  "$control/control.py" probe --package "$package" --scene-catalog "$out/scenes.json" --fixture "dark:$scene" --fixture "light:$scene" --plan "$control/$scene.json" --output "$out/$scene" > "$out/$scene.log" 2>&1 || true
done
