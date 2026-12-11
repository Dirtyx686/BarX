#!/usr/bin/env bash

barx_access_rules() {
    local uid=$1
    [[ $uid =~ ^[0-9]+$ && $uid -ge 1000 ]] || return 1
    cat <<EOF
# BarX access for UID $uid. %N includes the device node's subdirectory.
ACTION!="add|change", GOTO="barx_access_end"
SUBSYSTEM=="misc", KERNEL=="uinput", RUN+="/usr/bin/setfacl -m u:$uid:rw %N"
# Only BarX manages this seat. The later logind uaccess rule otherwise resets its ACL.
SUBSYSTEM=="drm", KERNEL=="card[0-9]*", DRIVERS=="appletbdrm", TAG-="master-of-seat", TAG-="uaccess", ENV{ID_SEAT}="seat-touchbar"
SUBSYSTEM=="drm", KERNEL=="card[0-9]*", ENV{DEVTYPE}=="drm_minor", DRIVERS=="appletbdrm", RUN+="/usr/bin/setfacl -m u:$uid:rw %N"
SUBSYSTEM=="input", KERNEL=="event*", ATTRS{name}=="Apple Inc. Touch Bar Display Touchpad", ENV{ID_SEAT}="seat-touchbar", RUN+="/usr/bin/setfacl -m u:$uid:r %N"
SUBSYSTEM=="input", KERNEL=="event*", ATTRS{name}=="Apple Inc. Apple Internal Keyboard / Trackpad", ENV{ID_INPUT_KEYBOARD}=="1", RUN+="/usr/bin/setfacl -m u:$uid:r %N"
SUBSYSTEM=="backlight", KERNEL=="appletb_backlight", RUN+="/bin/chown $uid /sys%p/brightness"
SUBSYSTEM=="leds", KERNEL==":white:kbd_backlight", RUN+="/bin/chown $uid /sys%p/brightness"
LABEL="barx_access_end"
EOF
}

barx_refresh_access() {
    local device card event name
    local -a devices=()
    for device in /sys/class/misc/uinput /sys/class/backlight/appletb_backlight /sys/class/leds/:white:kbd_backlight; do
        [[ -e $device ]] && devices+=("$device")
    done
    for card in /sys/class/drm/card[0-9]*; do
        [[ -f $card/dev && -L $card/device/driver ]] || continue
        if [[ $(readlink -f "$card/device/driver") == */appletbdrm ]]; then
            devices+=("$card")
        fi
    done
    for event in /sys/class/input/event*; do
        [[ -r $event/device/name ]] || continue
        read -r name < "$event/device/name" || continue
        case $name in
            'Apple Inc. Touch Bar Display Touchpad') devices+=("$event") ;;
            'Apple Inc. Apple Internal Keyboard / Trackpad')
                if [[ $(udevadm info --query=property --property=ID_INPUT_KEYBOARD --value "$event") == 1 ]]; then
                    devices+=("$event")
                fi
                ;;
        esac
    done
    if (( ${#devices[@]} )); then
        udevadm trigger --action=change --settle "${devices[@]}"
    fi
}
