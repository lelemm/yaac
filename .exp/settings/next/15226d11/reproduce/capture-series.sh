#!/usr/bin/env bash
set -euo pipefail
bash target/settings-next/capture.sh batch-1 17@target 13d@menu 22k
bash target/settings-next/capture.sh batch-2 settings-hubs@rename settings-appearance@limits settings-appearance@theme-menu
bash target/settings-next/capture.sh batch-3 pane-narrow-many-tabs@scroll-hover pane-wide-browser narrow-360x480-settings-targets
bash target/settings-next/capture.sh batch-4 term-panel-open term-panel-open@search 68@report
bash target/settings-next/capture.sh batch-5 settings-appearance@custom pane-wide-servers pane-wide-files
