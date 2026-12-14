# BarX for Ubuntu 24.04

BarX supports Ubuntu natively with a GTK settings window, an icon in the GNOME top panel and 31 Touch Bar modules from the original V4.5 C# project. The C# classes run with Mono and libgdiplus. Linux DRM and evdev provide access to the physical Touch Bar.

Verified on an Intel MacBookPro15,1 with Ubuntu 24.04, GNOME 46 on Wayland and a T2 kernel exposing `appletbdrm`. The 2170 × 60 display, touch input and automatic startup after reboot were confirmed on this device. Other models and desktop environments require their own hardware tests.

## Install

Download or clone the complete repository and run these commands from its root. Keep the folder in this location afterwards because the application shortcuts refer to it.

```bash
bash Ubuntu/install.sh
sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh
```

The first script installs Ubuntu dependencies, verifies the bundled Ubuntu 0.2.2 engine, builds the native DRM library, and adds **BarX · Ubuntu** to **Show Applications**. The second configures the display service and device access for your account. A kernel providing `appletbdrm` is required. An active tiny-dfr service is disabled during BarX setup.

For GNOME integration, log out and back in once after installation. Enable **BarX Desktop Bridge** in the extension manager if GNOME still lists it as disabled.

## Launch and configure

Launch **Show Applications → BarX · Ubuntu**. Choose **BarX top-panel icon → Einstellungen …** to open the native settings window. Profiles, favorites, control-strip actions, brightness, automatic mode changes, MIDI and language use the running BarX engine. **Mit Ubuntu starten** enables user-session autostart. The new GTK settings window currently uses German window and action labels. Original menu choices follow the selected engine language.

Long-press Esc to toggle function keys. The physical Fn key temporarily shows F1–F12. The GNOME extension integrates the clipboard, notifications, active window and calendar. Presentations use Impress/UNO, audio uses PipeWire/PulseAudio, and MIDI uses ALSA. Ambilight and the color picker request a screen through the desktop portal. Online modules use their respective services and may require your own API key.

Rendering and input checks cover all 31 modules. Individual applications, external MIDI devices and online services require separate integration tests. Selawik and Fluent fonts are included with license texts in `BarX/Linux/fonts/`.

## Diagnose and rebuild

```bash
journalctl -b -u barx-display.service
sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh --repair-touchbar
python3 Ubuntu/build.py
python3 Ubuntu/BarX/Linux/barx.py --smoke-test
python3 -m unittest discover -s Ubuntu/MacTools-Ubuntu/tests -v
```

The display service waits for the T2 devices and retries failed driver connections. BarX automatically connects when the display becomes available and when input permissions are granted later.

Settings are stored in `~/.config/barx-native/`. To remove the display setup, exit BarX and run `sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh --uninstall`. The user shortcut is `~/.local/share/applications/barx-linux.desktop`, optional autostart is `~/.config/autostart/barx-linux.desktop`, and the extension is `~/.local/share/gnome-shell/extensions/barx@garagelab.local`.

[Deutsch](README.md)
