#!/bin/bash
set -euo pipefail
binary=$1
out=$2
mkdir -p "$out"/{config,data,cache,runtime,frames}
chmod 700 "$out/runtime"
export XDG_CONFIG_HOME="$out/config" XDG_DATA_HOME="$out/data" XDG_CACHE_HOME="$out/cache" XDG_RUNTIME_DIR="$out/runtime"
"$binary" --demo --offscreen --host windows --screenshots "$out/frames" --only 100,100@e-min,100@e-pane,100@keyboard,100@group,101,102,03,narrow-720x600-chat,narrow-960x600-browser,01
"$binary" --demo --offscreen --host windows --screenshots "$out/frames" --only feedback-1280-spawn-from-claude,feedback-1280-spawn-from-codex,feedback-1280-spawn-unresolved,feedback-1280-compaction
