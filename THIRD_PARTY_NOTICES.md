# Third-party notices / Drittanbieterhinweise

The BarX installer bundles DFRDisplayKm by Bingxing Wang (imbushuo), under the MIT license.
Der BarX-Installer enthält DFRDisplayKm von Bingxing Wang (imbushuo), unter der MIT-Lizenz.

- Upstream: https://github.com/imbushuo/DFRDisplayKm
- Driver distribution: https://github.com/Naozumi520/DFRDisplayKm (v0.1-alpha-Driver)
- License / Lizenz: [DFRDisplayKm MIT license](third-party/DFRDisplayKm-LICENSE.txt)

The MIT license above covers DFRDisplayKm. The Windows V4.6 release includes the BarX installer and the BarX application source archive. The project grants no separate open-source license for the BarX application.

Die oben genannte MIT-Lizenz gilt für DFRDisplayKm. Die Windows-Version V4.6 enthält den BarX-Installer und das Quellarchiv der BarX-Anwendung. Das Projekt erteilt für die BarX-Anwendung keine gesonderte Open-Source-Lizenz.

## Protocol and platform references / Protokoll- und Plattformreferenzen

- Media control uses the Windows [Global System Media Transport Controls API](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssession). MIDI uses Windows WinMM; screen brightness uses Windows WMI.
- Keyboard-backlight HID report facts were checked against the public [T2 backlight research](https://github.com/LOVEgithub12/touchbar/blob/main/tools/BacklightResearch/README.md) and its live-descriptor findings. BarX implements its own descriptor validation, native HID access and controls; it does not bundle that application's UI, assets or dependencies.
- Piano audio is generated locally by BarX, without third-party samples. Existing BarX branding is preserved.
- Mediensteuerung nutzt die Windows-SMTC-API, MIDI nutzt WinMM und Bildschirmhelligkeit Windows-WMI. Das Tastaturlicht verwendet dokumentierte HID-Protokollinformationen; BarX bringt eigene Prüfungen und Bedienung mit. Keine fremden Logos oder Oberflächenelemente wurden übernommen.
