#!/usr/bin/env bash
set -euo pipefail
out="$PWD/target/settings-review"
export CARGO_TARGET_DIR="$PWD/../target-shared"
export CARGO_PROFILE_DEV_DEBUG=0 CARGO_PROFILE_TEST_DEBUG=0 CARGO_BUILD_JOBS=2
flock --close "$PWD/../build.lock" bash -euc '
    "$HOME/.cargo/bin/cargo" build --locked -p yaac-app --bin yaac
    install -m 755 "$CARGO_TARGET_DIR/debug/yaac" "$1/yaac-egui"
' build "$out"
export LP_NUM_THREADS=2 WGPU_BACKEND=vulkan
export VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json
for mode in candidate pinned; do
    profile="$out/egui-profile-$mode"
    dir="$out/egui-$mode"
    mkdir -p "$dir" "$profile"/{config,data,runtime,cache,yaac,homedir}
    chmod 700 "$profile/runtime"
    exe="$out/yaac-egui"
    if [[ "$mode" == pinned ]]; then
        exe="$PWD/../egui-reference-210f355b/target/snapshot/yaac-egui"
        (cd "$(dirname "$exe")" && sha256sum -c SHA256SUMS)
    fi
    env HOME="$profile/homedir" XDG_CONFIG_HOME="$profile/config" XDG_DATA_HOME="$profile/data" \
        XDG_RUNTIME_DIR="$profile/runtime" XDG_CACHE_HOME="$profile/cache" YAAC_HOME="$profile/yaac" \
        "$exe" --demo fleet --host windows --offscreen --zoom 1 --screenshots "$dir" --only 22k,narrow-360x480-settings-targets --renderer vulkan
done
