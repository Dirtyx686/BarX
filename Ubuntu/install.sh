#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
if [[ $EUID -eq 0 ]]; then echo "Bitte aus dem normalen Benutzerkonto starten."; exit 1; fi
sudo apt-get update
sudo apt-get install -y --no-install-recommends python3 python3-gi python3-cairo python3-gi-cairo gir1.2-gtk-3.0 gir1.2-secret-1 gir1.2-ayatanaappindicator3-0.1 libasound2t64 libdrm2 pipewire-bin gstreamer1.0-pipewire gstreamer1.0-plugins-base acl brightnessctl libreoffice-impress python3-uno gcc libc6-dev mono-runtime libmono-system-windows-forms4.0-cil libmono-system-web-extensions4.0-cil libmono-microsoft-csharp4.0-cil libgdiplus libpulse0 gnome-terminal
/usr/bin/python3 build.py
/usr/bin/python3 install.py
