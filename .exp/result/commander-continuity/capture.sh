#!/bin/bash
set -eu
out=/tmp/wpf-commander-continuity-proof
commit=763b4211a0d36e93a47d9907514687f6ec835f2f
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control/control.py
catalog="$out/scenes.json"
deadline=$((SECONDS+240))
until rg -Fqx "Package $package" "$out/windows.log"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
sha256sum "$package/yaac.exe" "$package/wpf/Yaac.WpfPreview.dll" > "$out/package.sha256"
capture() {
  local name=$1
  shift
  local pairs=()
  for scene in "$@"; do pairs+=(--fixture "dark:$scene" --fixture "light:$scene"); done
  "$control" submit --package "$package" --scene-catalog "$catalog" "${pairs[@]}" --output "$out/$name" > "$out/$name.log" 2>&1
}
capture batch-1 64 64@hover 64@keyboard || true
capture batch-2 64@min 64@scrolled 65 || true
capture batch-3 65@empty 66 || true
capture batch-4 66@back-hover 66@disabled commander-type-enter-proof commander-pointer-back-proof || true
