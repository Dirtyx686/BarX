#!/usr/bin/env bash
set -euo pipefail
task_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
source "$task_dir/barx-access.sh"
if [[ $EUID -ne 0 ]]; then echo "Bitte mit sudo ausführen."; exit 1; fi
if [[ ${1:-} == --uninstall ]]; then
    systemctl disable --now barx-display.service
    rm -f /etc/systemd/system/barx-display.service /etc/udev/rules.d/72-barx-access.rules /etc/udev/rules.d/99-barx-touchbar.rules /usr/local/lib/barx-linux/barx-display-setup
    systemctl daemon-reload
    udevadm control --reload-rules
    task_uid=$(cat /var/lib/mac-tools/uid 2>/dev/null || true)
    if [[ $task_uid =~ ^[0-9]+$ ]]; then
        for node in /dev/uinput; do
            [[ -e $node ]] && setfacl -x "u:$task_uid" "$node" 2>/dev/null || true
        done
        for card in /sys/class/drm/card[0-9]*; do
            [[ -f $card/dev && -L $card/device/driver ]] || continue
            if [[ $(readlink -f "$card/device/driver") == */appletbdrm ]]; then
                setfacl -x "u:$task_uid" "/dev/dri/$(basename "$card")" 2>/dev/null || true
            fi
        done
        for event in /sys/class/input/event*; do
            [[ -r $event/device/name ]] || continue
            name=$(cat "$event/device/name")
            if [[ $name == 'Apple Inc. Touch Bar Display Touchpad' || $name == 'Apple Inc. Apple Internal Keyboard / Trackpad' ]]; then
                setfacl -x "u:$task_uid" "/dev/input/$(basename "$event")" 2>/dev/null || true
            fi
        done
    fi
    for value in /sys/class/backlight/appletb_backlight/brightness /sys/class/leds/:white:kbd_backlight/brightness; do
        if [[ -f $value ]]; then chown root "$value"; fi
    done
    for dev in /sys/bus/usb/devices/*; do
        [[ -f $dev/idVendor && -f $dev/idProduct ]] || continue
        if [[ $(cat "$dev/idVendor") == 05ac && $(cat "$dev/idProduct") == 8302 ]]; then
            echo 0 > "$dev/bConfigurationValue"
            echo 1 > "$dev/bConfigurationValue"
        fi
    done
    if [[ -f /var/lib/mac-tools/tiny-dfr-enabled ]]; then systemctl enable --now tiny-dfr.service; fi
    exit
fi
task_user=${SUDO_USER:-}
if [[ -z $task_user || $task_user == root ]]; then
    echo "Aus dem normalen Benutzerkonto mit sudo starten (Benutzerzugriff wird gezielt eingerichtet)."
    exit 1
fi
task_uid=$(id -u "$task_user")
[[ $task_uid =~ ^[0-9]+$ && $task_uid -ge 1000 ]] || exit 1
setup_barx_display() {
    install -d -m 755 /usr/local/lib/barx-linux
    install -m 644 "$task_dir/barx-display-setup" /usr/local/lib/barx-linux/barx-display-setup
    install -m 644 "$task_dir/barx-display.service" /etc/systemd/system/barx-display.service
    barx_access_rules "$task_uid" > /etc/udev/rules.d/72-barx-access.rules
    cat > /etc/udev/rules.d/99-barx-touchbar.rules <<'RULE'
ACTION=="add", SUBSYSTEM=="usb", ENV{DEVTYPE}=="usb_device", ATTR{idVendor}=="05ac", ATTR{idProduct}=="8302", TAG+="systemd", ENV{SYSTEMD_WANTS}+="barx-display.service"
RULE
    udevadm control --reload-rules
    systemctl daemon-reload
    systemctl enable barx-display.service
    if ! systemctl restart barx-display.service; then
        journalctl -b -u barx-display.service -n 16 --no-pager
        return 1
    fi
    barx_refresh_access
}
modinfo appletbdrm >/dev/null
mkdir -p /var/lib/mac-tools
echo "$task_uid" > /var/lib/mac-tools/uid
if systemctl is-enabled --quiet tiny-dfr.service 2>/dev/null; then
    touch /var/lib/mac-tools/tiny-dfr-enabled
    systemctl disable --now tiny-dfr.service
fi
setup_barx_display
echo "BarX Touch Bar verbunden. Automatischer Start ist eingerichtet."
