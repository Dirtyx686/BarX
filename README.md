# BarX for Windows and Ubuntu

**Garage Lab AI** · **English** · [Deutsch](README_DE.md)

![BarX overview — generated demonstration mockup](docs/images/cover-en.png)

BarX turns the Touch Bar of an Intel MacBook Pro into a piano, a presentation controller or a clipboard you can tap to paste. Choose from 31 modes in six profiles. The Windows edition also includes a MIDI ribbon synth, DJ controls and a media strip that stays beside the active mode.

| Edition | Download | Guide |
| --- | --- | --- |
| Windows / Boot Camp · Beta V4.6 (0.9.4.6) | [Windows installer](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.6-beta/BarX-Beta-V4.6-Setup.exe) | [Windows guide](GUIDE_EN.md) |
| Native Ubuntu 24.04 · 0.2.2 | [Download repository ZIP](https://github.com/Dirtyx686/BarX/archive/refs/tags/v0.9.4.6-beta.zip) | [Ubuntu setup](Ubuntu/README.en.md) |

## Windows V4.6 · Piano and MIDI

![BarX V4.6 piano with octave and key-width dials](docs/images/v46-piano-en.png)

- **Choose how much of the keyboard you see.** The **Octaves** dial sets a span of 1–10 octaves. **Key width** adjusts the layout one white key at a time. Tap either half of a dial or drag across it. The arrows shift the keyboard by an octave. BarX saves the layout for your next session.
- **Route notes to a DAW.** Automatic routing prefers a port named **BarX Out** and skips **BarX In**. Open the MIDI menu to see the current ports and connection status. V4.6 fixes lost notes after reconnecting an output. [Piano and MIDI setup](GUIDE_EN.md#piano-synth-and-midi)

![BarX V4.6 MIDI routing menu](docs/images/v46-midi-en.png)

To play an Ableton Live instrument, create a Windows virtual cable such as **BarX Out**, select it in BarX as the MIDI output, then enable **Track** for that input in Live. On a MIDI track with an instrument, select this input. Choose **Monitor In**, or choose **Auto** and arm the track. [Ableton’s MIDI settings](https://help.ableton.com/hc/en-us/articles/209774205-Live-s-MIDI-Settings)

The Windows build was checked with simulated WinMM ports for note-on/off, port selection and reconnection. A live test with Ableton on Windows is still pending. [Bilingual release notes](docs/releases/v4.6.md) · [Release archive](https://github.com/Dirtyx686/BarX/releases)

## Windows beta / disclaimer

**BETA SOFTWARE. Use at your own risk. Provided without warranty. Garage Lab AI accepts no liability for damage resulting from installation or use.**

Under Windows on T2 MacBooks the bundled driver requires Windows test-signing mode and Secure Boot disabled. Installation changes driver assignments and boot settings. Some anti-cheat games may not run in test-signing mode. When BarX is not running, the Touch Bar can remain black, including its Escape key. Read the guide before installing.

Run the Windows installer and choose **Set up everything**. Follow the checklist and choose your profile. Right-click the BarX tray icon to open the preview, settings or driver options. The Windows guide includes setup, troubleshooting and instructions for restoring the original driver. [Windows guide](GUIDE_EN.md)

## Ubuntu 24.04 · 0.2.2

The Ubuntu edition includes 31 original modules, GTK settings and a GNOME top-panel icon. Install it from the repository’s **Ubuntu** directory. Open **BarX · Ubuntu** in Show Applications, then use **Einstellungen …** in the top-panel menu. The 2170 × 60 display, touch input and startup after reboot were verified on a MacBookPro15,1 with GNOME 46, Wayland and a T2 kernel. [Ubuntu guide](Ubuntu/README.en.md)

## More modes and controls

BarX rendered these two Touch Bar views with sample data. Piano and Visualizer are shown alongside the media controls.

![Piano and media — actual application render with sample data](docs/images/v45-piano-media-en.png)

![Visualizer and media — actual application render with sample data](docs/images/v45-visualizer-media-en.png)

The cover and the six illustrations below are generated demo mockups.

![Color picker](docs/images/color-picker-en.png)

![Touch Bar pet](docs/images/pet-en.png)

![Presentation controls](docs/images/presentation-en.png)

![24 languages](docs/images/v4-languages-en.png)

![Encrypted API key](docs/images/v4-api-key-en.png)

![AI result actions](docs/images/ai-text-en.png)

## Project information

The Windows interface supports all 24 official EU languages. Some new controls use English fallback text. Optional AI Text actions use your own Anthropic key and send the selected text to Anthropic. [AI Text setup and privacy](GUIDE_EN.md#set-up-ai-text-claude)

The bundled DFRDisplayKm driver is by Bingxing Wang (imbushuo), distributed by Naozumi520. Its MIT license applies to the driver. [Third-party notices](THIRD_PARTY_NOTICES.md) · [Driver license](third-party/DFRDisplayKm-LICENSE.txt)

For issue reports include your Mac model identifier, OS and BarX versions, and the steps to reproduce the problem. Remove API keys and private clipboard contents from screenshots or logs. [Report an issue](https://github.com/Dirtyx686/BarX/issues) · [Roadmap](ROADMAP.md)
