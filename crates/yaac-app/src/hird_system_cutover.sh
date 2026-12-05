# Executed inside the hub's system manager namespace. Only application-owned unit names.
set -eu
dir=/etc/systemd/system
if [ "$1" = transaction ]; then
    # Keep this one privileged dispatcher alive after the old target connection closes.
    # Reuse it to retire either service after the health probe.
    shift
    mode=start
else
    mode=$1
    shift
fi
while :; do
case "$mode" in
inspect)
    test "$(systemctl show -p KillMode --value yaac-hub.service)" = process
    test "$(systemctl show -p Restart --value yaac-hub.service)" = on-failure
    test "$(systemctl show -p FragmentPath --value yaac-hub.service)" = "$dir/yaac-hub.service"
    test ! -e "$dir/hird-hub.service"
    test ! -e "$dir/hird-hub-rollback.service"
    if systemctl is-enabled --quiet yaac-hub.service; then echo enabled; else echo disabled; fi
    exit 0
    ;;
start)
    umask 022
    created_hub=false
    created_rollback=false
    cleanup_partial() {
        if "$created_hub"; then
            systemctl disable --now hird-hub.service || :
            rm -f "$dir/hird-hub.service"
        fi
        if "$created_rollback"; then rm -f "$dir/hird-hub-rollback.service"; fi
        systemctl daemon-reload
    }
    trap cleanup_partial EXIT
    # noclobber atomically refuses a concurrent installation.
    (set -C; printf '%s\n' "$1" > "$dir/hird-hub.service")
    created_hub=true
    (set -C; printf '%s\n' "$2" > "$dir/hird-hub-rollback.service")
    created_rollback=true
    systemctl daemon-reload
    if [ "$3" = on ]; then systemctl enable hird-hub.service; fi
    systemctl start hird-hub.service
    trap - EXIT
    echo HIRD_STARTED
    IFS= read -r mode || exit 1
    case "$mode" in finish|rollback) continue ;; *) exit 2 ;; esac
    ;;
finish|rollback)
    case "$mode" in finish) app=yaac;; rollback) app=hird;; esac
    unit="$app-hub.service"
    if test -f "$dir/$unit"; then
        systemctl disable --now "$unit"
        if test -f "$dir/$app-hub-rollback.service"; then systemctl stop "$app-hub-rollback.service"; fi
        rm -f "$dir/$unit" "$dir/$app-hub-rollback.service" "$dir/$unit.d/60-$app-rollback.conf" "$dir/$unit.d/90-$app-keep-agents.conf"
        systemctl daemon-reload
    fi
    exit 0
    ;;
restore) systemctl start yaac-hub.service; exit $? ;;
*) exit 2 ;;
esac
done
