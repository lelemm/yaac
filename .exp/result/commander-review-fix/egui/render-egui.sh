#!/bin/bash
set -euo pipefail
bin=$1
out=$2
mkdir -p "$out"/{config,data,cache,runtime,frames}
chmod 700 "$out/runtime"
export XDG_CONFIG_HOME="$out/config" XDG_DATA_HOME="$out/data" XDG_CACHE_HOME="$out/cache" XDG_RUNTIME_DIR="$out/runtime"
export LP_NUM_THREADS=2
"$bin" --demo fleet --host windows --offscreen --zoom 1 --only 64,64@hover,64@keyboard,64@min,64@scrolled,65,65@empty,66,66@back-hover,66@disabled --screenshots "$out/frames"
