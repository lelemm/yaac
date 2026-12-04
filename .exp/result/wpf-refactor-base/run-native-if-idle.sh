#!/bin/bash
set -eu
out=/tmp/wpf-refactor-base-proof
commit=78903c21d024f65c0e198d5b73f0805f668aab88
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control
deadline=$((SECONDS+240))
until test -f "$out/captures/receipt.json"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
for scene in commander-type-enter-proof commander-open-proof; do
  if lslocks -n -o PATH | rg -q 'aw-windows-reference-libvirt-capture\.lock'; then
    printf '%s skipped because the shared VM queue was occupied\n' "$scene" >> "$out/native-slot.txt"
    continue
  fi
  if [[ $scene == commander-open-proof ]]; then
    plan="$out/archive/commander-opener-plan.json"
  else
    plan="$out/archive/commander-type-enter-proof.json"
  fi
  "$control/control.py" probe --package "$package" --scene-catalog "$out/scenes.json" \
    --fixture "dark:$scene" --fixture "light:$scene" --plan "$plan" \
    --output "$out/$scene" > "$out/$scene.log" 2>&1
done
