#!/usr/bin/env bash
set -euo pipefail
base="$PWD/target/settings-next"
folder="$base/$2"
mkdir -p "$folder" "$base/profile-$2"/{config,data,state,runtime,cache}
profile="$base/profile-$2"
chmod 700 "$profile/runtime"
export XDG_CONFIG_HOME="$profile/config" XDG_DATA_HOME="$profile/data" XDG_STATE_HOME="$profile/state" XDG_RUNTIME_DIR="$profile/runtime" XDG_CACHE_HOME="$profile/cache"
export YAAC_CONFIG_DIR="$profile/config" YAAC_DATA_DIR="$profile/data" YAAC_RUNTIME_DIR="$profile/runtime"
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json LP_NUM_THREADS=2
scenes=$(cut -f2 "$base/scenes.tsv" | paste -sd,)
"$1" --demo fleet --host windows --offscreen --zoom 1 --screenshots "$folder" --only "$scenes"
