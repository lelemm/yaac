#!/bin/bash
set -eu
out=/tmp/wpf-refactor-base-proof
commit=78903c21d024f65c0e198d5b73f0805f668aab88
package="$PWD/dist/wpf-capture/$commit"
control=../yaac-capture-control
deadline=$((SECONDS+240))
until rg -Fqx "Package $package" "$out/windows.log"; do
  if (( SECONDS >= deadline )); then exit 1; fi
  sleep 2
done
(
  cd "$package"
  sha256sum yaac.exe wpf/Yaac.WpfPreview.dll wpf/Yaac.WpfPreview.exe fixture-scenes.json
) > "$out/package.sha256"
"$control/control.py" submit --package "$package" --theme dark --theme light --output "$out/startup" > "$out/startup.log" 2>&1
"$control/control.py" submit --package "$package" --scene-catalog "$out/scenes.json" \
  --fixture 'dark:64@keyboard' --fixture 'light:64@keyboard' \
  --fixture dark:d-inbox-inputs --fixture light:d-inbox-inputs \
  --fixture 'dark:settings-hubs@rename' --fixture 'light:settings-hubs@rename' \
  --output "$out/captures" > "$out/captures.log" 2>&1
