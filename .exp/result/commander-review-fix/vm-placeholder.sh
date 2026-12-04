#!/bin/bash
set -eu
out=/tmp/wpf-commander-review-proof
commit=2672616d382645fe47a5b7d40fe5abf088aa1b85
package="$PWD/dist/wpf-capture/$commit"
deadline=$((SECONDS+300))
until rg -Fqx "Package $package" "$out/windows-placeholder.log" && test -f "$out/reopen/receipt.json"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
sha256sum "$package/yaac.exe" "$package/wpf/Yaac.WpfPreview.dll" > "$out/package-placeholder.sha256"
../yaac-capture-control/control.py probe --package "$package" --scene-catalog "$out/scenes.json" --fixture dark:commander-reopen-proof --fixture light:commander-reopen-proof --plan "$out/reopen-placeholder.json" --output "$out/reopen-placeholder" > "$out/reopen-placeholder.log" 2>&1
