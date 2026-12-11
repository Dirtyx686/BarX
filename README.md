# BarX — Beta V4.5
**Garage Lab AI · Touch Bar for Windows / Boot Camp and Ubuntu · Windows 0.9.4.5 · Ubuntu 0.2.2**

[Deutsch](README_DE.md) · **English** · [Download Beta V4.5](https://github.com/Dirtyx686/BarX/releases/tag/v0.9.4.5-beta)

![BarX overview — generated demonstration mockup](docs/images/cover-en.png)

BarX turns the Touch Bar of an Intel MacBook Pro running Windows or Ubuntu into a configurable display with touch input: **31 modes across six profiles** for study, business, office, creative work and fun. The interface supports all 24 official EU languages; the guides and previews are available in German and English.

## Ubuntu 24.04

The native Ubuntu version includes all 31 original modules, a GTK settings window and GNOME integration. The launcher appears in **Show Applications**. **BarX top-panel icon → Einstellungen …** opens preferences. The display service reconnects the Touch Bar after reboot.

Verified on MacBookPro15,1 with GNOME 46 / Wayland and a T2 kernel. See the [Ubuntu guide](Ubuntu/README.en.md) for installation and hardware requirements. [Deutsche Ubuntu-Anleitung](Ubuntu/README.md).

## Windows beta / disclaimer

**BETA SOFTWARE. Use at your own risk. Provided without warranty. Garage Lab AI accepts no liability for damage resulting from installation or use.**

Under Windows on T2 MacBooks the bundled driver requires Windows test-signing mode and Secure Boot disabled. Installation changes driver assignments and boot settings. Some anti-cheat games may not run in test-signing mode. When BarX is not running, the Touch Bar can remain black, including its Escape key. Read the guide before installing.

## Features

- Color picker: live color under the mouse pointer, HEX/RGB/HSL display and tap to copy HEX.
- Presentation controls and speaker notes; meeting controls and microphone level.
- Clipboard history, text snippets, symbols, character counter and scrolling.
- Focus timer, flashcards, deadlines, day timeline and project time tracking.
- Fireworks, virtual pet, piano, MIDI ribbon synth, ambilight and music visualizer.
- Weather, market ticker, soundboard and small games.
- Optional Claude text actions with your own Anthropic API key. Selected text is sent to Anthropic; results wait for an explicit insert/copy action. API usage may incur charges. The key is stored encrypted with Windows DPAPI.


## Set up AI Text (Claude)

The **AI Text** mode is available in the **Marketing & Creative**, **Study**, **Business**, **Office** and **All** profiles. It requires your own Anthropic API key; API usage may incur charges.

1. Create an API key in the [Claude Console](https://console.anthropic.com/).
2. Right-click the BarX tray icon → **Enter AI key (API key) …**, enter the key and choose **Save**. BarX encrypts it with Windows DPAPI for the current Windows account on this PC.
3. Select text in an application, open **AI Text** and tap an action such as Shorten, Correct or Translate.
4. Review the result and choose **Paste**, **Copy** or **Discard**. If you switched windows, check the destination before pasting.

**Privacy:** Selected text is sent to Anthropic for processing. The key is stored encrypted as `dpapi:…` in `%AppData%\BarX\settings.json`. Existing plaintext keys are migrated at startup and removed from settings backups and older settings copies. Do not share settings or backups. After moving to another PC or Windows account, enter the key again. Without a key, the other 30 modes remain available. An AI action opens the key dialog; cancelling sends no request to Anthropic.

## New in Beta V4.5: community update for all supported models

- **Expandable control strip:** Up to three configurable quick actions and an expand button stay on the right. Access screen brightness, keyboard backlight, volume and media beside your current mode. The strip is optional.
- **Less crowded navigation:** The mode picker starts with favorites. **All modes** opens the full list; edit favorites from the tray menu.
- **Piano:** Two octaves with white and black keys, octave controls, sustain and an original locally generated sound. BarX now has **31 modes**.
- **MIDI for Piano, Synth and DJ:** Choose MIDI output and input in the tray menu. Piano and Synth send and receive notes; DJ sends pads/controllers and receives sampler notes, crossfader and filter values. Incoming data is never echoed back. Virtual MIDI ports can connect BarX to DAWs such as Ableton Live or FL Studio; see the guide.
- **Dim screen and keyboard:** Separate minus/plus controls in the expanded strip. Screen brightness requires a Windows brightness provider; keyboard backlight requires the matching Apple T2 HID interface. Unsupported devices display a message.
- **Persistent media controls:** Previous, play/pause, next, ±10 seconds and a seek bar with timestamps remain beside Piano, Visualizer or another mode. Titles and timelines use Windows media sessions. Seeking is available only when the player permits it.
- **Previous features included:** Hide Escape, Fn access, 2008/2170-pixel output and display logging remain included. Existing BarX branding and own app icon are preserved.

**Verification:** Windows build, 123 community checks and the previous display/Escape regression checks passed (250,852 checks in total). Embedded driver resources and the original icon were compared; all 31 modes were rendered. A MacBookPro16,4 user reported a working Touch Bar display after the previous update. New DAW routing, physical brightness changes and media control in individual players have not been comprehensively hardware-tested. T1/WinUSB remains experimental. New control text is available in DE/EN; other languages partly fall back to English.

## Preview

![Piano and media — actual application render with sample data](docs/images/v45-piano-media-en.png)
![Visualizer and media — actual application render with sample data](docs/images/v45-visualizer-media-en.png)

The V4.5 strips above are actual application renders with sample data. The older images below are **generated demo mockups**. None are photographs of a hardware test.

![Color picker](docs/images/color-picker-en.png)
![Touch Bar pet](docs/images/pet-en.png)
![Presentation controls](docs/images/presentation-en.png)
![24 languages](docs/images/v4-languages-en.png)
![Encrypted API key](docs/images/v4-api-key-en.png)
![AI result actions](docs/images/ai-text-en.png)

## Tested hardware and current status

A MacBookPro16,4 user subsequently reported successful installation and a working display after the V4.4 correction. The new V4.5 hardware features still need independent testing.

Earlier developer testing reported BarX running on **MacBookPro15,1**, with a live test already running for approximately **two hours** when Beta V3 was prepared. This is a developer-reported smoke test, not comprehensive validation of every feature.

The previous Beta V4 build was rebuilt on Windows; embedded driver hashes, all 22 additional language packs (386 entries each), and a DPAPI encryption/decryption self-test passed. Hardware installation and sleep/wake behavior were not retested for this update.

T1 (2016/2017) support and its WinUSB-first setup path remain **untested**. Do not interpret device detection as verified compatibility. The notification ticker is experimental.

## Install

1. Download [BarX-Beta-V4.5-Setup.exe](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.5-beta/BarX-Beta-V4.5-Setup.exe).
2. Start it and choose **Set up everything**; approve the administrator prompt when required.
3. Follow the setup checklist and restart when prompted. For T2 devices, follow the guide for Secure Boot and test-signing requirements.
4. Choose a profile. Right-click the tray icon for preview, settings, language and driver options.

Keep an alternative way to enter Escape available while testing. Long-press Escape to access function keys. See the guide for returning to the original driver.

[English guide](GUIDE_EN.md) · [German guide](ANLEITUNG.md) · [Roadmap](ROADMAP.md)

## Included from previous versions

- All 24 official EU interface languages and DPAPI-protected API keys.
- Setup retries, atomic settings backups, explicit AI result actions and time tracking independent of frame rate.
- DJ, Hide Escape, Fn access, model-aware DFR output and display logging remain included.

## Distribution and credits

This repository provides the compiled BarX beta, German and English guides and demo previews. The BarX application source code is not included. No separate open-source license is granted for BarX.

The installer bundles the **DFRDisplayKm Touch Bar driver by Bingxing Wang (imbushuo)**, using the Naozumi520 distribution. See [third-party notices](THIRD_PARTY_NOTICES.md) and the [driver MIT license](third-party/DFRDisplayKm-LICENSE.txt). That license applies to the driver only.

## Feedback

Please report your Mac model identifier, Windows version, BarX version, reproduction steps and expected/actual behavior in [Issues](https://github.com/Dirtyx686/BarX/issues). Remove API keys and private clipboard contents from logs and screenshots.
