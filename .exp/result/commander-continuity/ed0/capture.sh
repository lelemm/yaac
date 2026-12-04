#!/bin/bash
set -eu
out=/tmp/wpf-commander-continuity-final
commit=ed0beb59e518d7e6cf2bcba066768d4c81bba770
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
capture final-retake 64@keyboard 66 commander-type-enter-proof commander-pointer-back-proof
