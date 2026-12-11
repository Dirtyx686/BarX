# Third-party notices / Drittanbieterhinweise

The BarX installer bundles DFRDisplayKm by Bingxing Wang (imbushuo), under the MIT license.
Der BarX-Installer enthält DFRDisplayKm von Bingxing Wang (imbushuo), unter der MIT-Lizenz.

- Upstream: https://github.com/imbushuo/DFRDisplayKm
- Driver distribution: https://github.com/Naozumi520/DFRDisplayKm (v0.1-alpha-Driver)
- License / Lizenz: [DFRDisplayKm MIT license](third-party/DFRDisplayKm-LICENSE.txt)

The driver license applies to the third-party driver only. This repository distributes the compiled BarX beta, guides and previews; it does not distribute the BarX application source code or grant a separate open-source license for it.
Die Treiberlizenz gilt nur für den Drittanbieter-Treiber. Dieses Repository stellt die fertige BarX-Beta, Anleitungen und Vorschaubilder bereit; es enthält keinen BarX-Anwendungsquellcode und erteilt dafür keine gesonderte Open-Source-Lizenz.

## Protocol and platform references / Protokoll- und Plattformreferenzen

- Media control uses the Windows [Global System Media Transport Controls API](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssession). MIDI uses Windows WinMM; screen brightness uses Windows WMI.
- Keyboard-backlight HID report facts were checked against the public [T2 backlight research](https://github.com/LOVEgithub12/touchbar/blob/main/tools/BacklightResearch/README.md) and its live-descriptor findings. BarX implements its own descriptor validation, native HID access and controls; it does not bundle that application's UI, assets or dependencies.
- Piano audio is generated locally by BarX, without third-party samples. Existing BarX branding is preserved.
- Mediensteuerung nutzt die Windows-SMTC-API, MIDI nutzt WinMM und Bildschirmhelligkeit Windows-WMI. Das Tastaturlicht verwendet dokumentierte HID-Protokollinformationen; BarX bringt eigene Prüfungen und Bedienung mit. Keine fremden Logos oder Oberflächenelemente wurden übernommen.
