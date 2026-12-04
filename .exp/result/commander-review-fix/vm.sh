#!/bin/bash
set -eu
out=/tmp/wpf-commander-review-proof
commit=7f6a858c8bf3641421e2d49da3ad050c2d4e3342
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
capture batch-4 66@back-hover 66@disabled commander-reopen-proof || true
"$control" probe --package "$package" --scene-catalog "$catalog" --fixture dark:commander-open-proof --fixture light:commander-open-proof --plan "$out/opener.json" --output "$out/opener" > "$out/opener.log" 2>&1 || true
"$control" probe --package "$package" --scene-catalog "$catalog" --fixture dark:commander-reopen-proof --fixture light:commander-reopen-proof --plan "$out/reopen.json" --output "$out/reopen" > "$out/reopen.log" 2>&1
