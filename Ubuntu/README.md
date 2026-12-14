# BarX für Ubuntu 24.04

BarX unterstützt Ubuntu nativ mit einem GTK-Fenster für Einstellungen, einem Symbol in der oberen GNOME-Leiste und 31 Touch-Bar-Modulen aus dem C#-Original V4.5. Die C#-Klassen laufen mit Mono und libgdiplus. Die physische Touch Bar wird über Linux DRM und evdev angesprochen.

Geprüft auf einem Intel MacBookPro15,1 mit Ubuntu 24.04, GNOME 46 unter Wayland und einem T2-Kernel mit `appletbdrm`. Die Anzeige mit 2170 × 60 Pixeln, der Touch-Eingang und der automatische Start nach einem Neustart wurden auf diesem Gerät bestätigt. Andere Modelle und Desktop-Umgebungen benötigen eigene Hardwaretests.

## Installieren

Das gesamte Repository herunterladen oder klonen und im Repository-Ordner ausführen. Den Ordner anschließend an diesem Ort aufbewahren, da die Startsymbole auf ihn verweisen.

```bash
bash Ubuntu/install.sh
sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh
```

Das erste Skript installiert die Ubuntu-Abhängigkeiten, prüft die mitgelieferte Ubuntu-Engine 0.2.2, kompiliert die native DRM-Bibliothek und legt **BarX · Ubuntu** unter **Anwendungen anzeigen** an. Das zweite richtet den Displaydienst und die gezielten Gerätezugriffsrechte ein. Es benötigt einen Kernel, der `appletbdrm` bereitstellt. Ein aktives tiny-dfr wird während der BarX-Einrichtung deaktiviert.

Für die GNOME-Integration nach der Installation einmal ab- und anmelden und **BarX Desktop Bridge** in der Erweiterungsverwaltung aktivieren, falls GNOME sie noch als deaktiviert meldet.

## Starten und einstellen

**Anwendungen anzeigen → BarX · Ubuntu** öffnet BarX. Über das **BarX-Symbol oben → Einstellungen …** erreichst du das native Einstellungsfenster. Profil, Favoriten, Steuerleiste, Helligkeit, automatischer Moduswechsel, MIDI und Sprache werden von der laufenden BarX-Engine übernommen. **Mit Ubuntu starten** aktiviert den Benutzer-Autostart.

Esc lange drücken schaltet die Funktionstasten um. Die physische Fn-Taste zeigt F1–F12 vorübergehend. Die GNOME-Erweiterung bindet Zwischenablage, Benachrichtigungen, aktives Fenster und Kalender an. Präsentationen verwenden Impress/UNO, Audio verwendet PipeWire/PulseAudio und MIDI verwendet ALSA. Für Ambilight und die Farbpipette wird ein Bildschirm über das Desktop-Portal freigegeben. Online-Module verwenden ihre jeweiligen Dienste und gegebenenfalls einen eigenen API-Schlüssel.

Die Rendering- und Eingabeprüfung erfasst alle 31 Module. Die einzelnen Anwendungen, externen MIDI-Geräte und Onlinedienste benötigen eigene Integrationstests. Freie Selawik- und Fluent-Schriften sind enthalten. Ihre Lizenztexte stehen in `BarX/Linux/fonts/`.

## Diagnose und erneut bauen

```bash
journalctl -b -u barx-display.service
sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh --repair-touchbar
python3 Ubuntu/build.py
python3 Ubuntu/BarX/Linux/barx.py --smoke-test
python3 -m unittest discover -s Ubuntu/MacTools-Ubuntu/tests -v
```

Der Displaydienst wartet auf die T2-Geräte und wiederholt fehlgeschlagene Treiberverbindungen. BarX übernimmt eine später bereitgestellte Anzeige und nachträglich gewährte Eingaberechte automatisch.

Die Einstellungen liegen unter `~/.config/barx-native/`. Zum Entfernen der Display-Einrichtung zuerst BarX beenden und `sudo bash Ubuntu/MacTools-Ubuntu/setup-hardware.sh --uninstall` ausführen. Das persönliche Startsymbol liegt unter `~/.local/share/applications/barx-linux.desktop`, der optionale Autostart unter `~/.config/autostart/barx-linux.desktop` und die Erweiterung unter `~/.local/share/gnome-shell/extensions/barx@garagelab.local`.

[English](README.en.md)
