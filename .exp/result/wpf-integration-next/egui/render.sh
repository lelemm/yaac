#!/bin/bash
set -euo pipefail
bin=$1
out=$2
mkdir -p "$out"/{config,data,cache,runtime,frames}
chmod 700 "$out/runtime"
export XDG_CONFIG_HOME="$out/config" XDG_DATA_HOME="$out/data" XDG_CACHE_HOME="$out/cache" XDG_RUNTIME_DIR="$out/runtime"
export LP_NUM_THREADS=2
"$bin" --demo fleet --host windows --screenshots "$out/frames" --only 100,100@group,d-inbox-inputs,d-inbox-many28@min,64@keyboard,34,22,pane-wide-files --offscreen --zoom 1
