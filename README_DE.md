# BarX — Beta V4.5
**Garage Lab AI · Touch Bar unter Windows / Boot Camp und Ubuntu · Windows 0.9.4.5 · Ubuntu 0.2.2**

**Deutsch** · [English](README.md) · [Beta V4.5 herunterladen](https://github.com/Dirtyx686/BarX/releases/tag/v0.9.4.5-beta)

![BarX-Übersicht — erzeugtes Demo-Mockup](docs/images/cover.png)

BarX macht die Touch Bar eines Intel-MacBook Pro unter Windows oder Ubuntu zum konfigurierbaren Bildschirm mit Touch: **31 Modi in sechs Profilen** für Studium, Business, Office, kreative Arbeit und Fun. Die Oberfläche unterstützt alle 24 Amtssprachen der EU; Anleitungen und Vorschauen gibt es auf Deutsch und Englisch.

## Ubuntu 24.04

Die native Ubuntu-Version enthält die 31 Originalmodule, ein GTK-Einstellungsfenster und die GNOME-Anbindung. Das Startsymbol erscheint unter **Anwendungen anzeigen**. **BarX-Symbol oben → Einstellungen …** öffnet die Optionen. Der Displaydienst verbindet die Touch Bar auch nach einem Neustart.

Geprüft auf MacBookPro15,1 mit GNOME 46 / Wayland und T2-Kernel. Installations- und Hardwarevoraussetzungen stehen in der [Ubuntu-Anleitung](Ubuntu/README.md). [English Ubuntu guide](Ubuntu/README.en.md).

## Windows-Beta / Haftungsausschluss

**BETA-SOFTWARE. Nutzung auf eigene Gefahr. Keine Gewährleistung. Garage Lab AI übernimmt keine Haftung für Schäden durch Installation oder Nutzung.**

Unter Windows auf T2-MacBooks benötigt der mitgelieferte Treiber den Windows-Testmodus und deaktiviertes Secure Boot. Die Installation verändert Treiberzuweisungen und Starteinstellungen. Manche Spiele mit Anti-Cheat starten im Testmodus nicht. Läuft BarX nicht, kann die Touch Bar einschließlich Escape schwarz bleiben. Bitte vor der Installation die Anleitung lesen.

## Funktionen

- Farbpipette: Farbe unter dem Mauszeiger, HEX/RGB/HSL und HEX per Tipp kopieren.
- Präsentationssteuerung und Sprechernotizen; Meeting-Steuerung und Mikrofonpegel.
- Zwischenablage, Textbausteine, Zeichen, Zeichenzähler und Scrollen.
- Fokus-Timer, Karteikarten, Abgaben, Tages-Zeitstrahl und Projekt-Zeiterfassung.
- Feuerwerk, Haustier, Piano, MIDI-Ribbon-Synth, Ambilight und Musik-Visualizer.
- Wetter, Kurs-Ticker, Soundboard und kleine Spiele.
- Optionale Claude-Textaktionen mit eigenem Anthropic-API-Schlüssel. Markierter Text wird an Anthropic gesendet; Ergebnisse werden erst nach einer Aktion eingefügt oder kopiert. API-Nutzung kann Kosten verursachen. Der Schlüssel wird mit Windows DPAPI verschlüsselt gespeichert.


## KI-Text einrichten (Claude)

Der Modus **KI-Text** ist in **Marketing & Kreativ**, **Studium**, **Business**, **Office** und **Alles** verfügbar. Er benötigt einen eigenen Anthropic-API-Schlüssel; die API-Nutzung kann Kosten verursachen.

1. In der [Claude Console](https://console.anthropic.com/) einen API-Schlüssel erstellen.
2. Rechtsklick auf das BarX-Symbol → **KI-Schlüssel (API-Key) eingeben …**, Schlüssel eintragen und **Speichern** wählen. BarX verschlüsselt ihn mit Windows DPAPI für dein Windows-Konto auf diesem PC.
3. Text in einer Anwendung markieren, **KI-Text** öffnen und eine Aktion wie Kürzen, Korrigieren oder Übersetzen wählen.
4. Ergebnis prüfen und **Einfügen**, **Kopieren** oder **Verwerfen** wählen. Nach einem Fensterwechsel vor dem Einfügen das Ziel prüfen.

**Datenschutz:** Markierter Text wird zur Verarbeitung an Anthropic gesendet. Der Schlüssel steht verschlüsselt als `dpapi:…` in `%AppData%\BarX\settings.json`. Vorhandene Klartext-Schlüssel werden beim Start umgewandelt und aus Sicherungen sowie älteren Einstellungskopien entfernt. Einstellungen und Sicherungen nicht weitergeben. Nach einem PC- oder Kontowechsel den Schlüssel erneut eingeben. Ohne Schlüssel bleiben die übrigen 30 Modi verfügbar. Eine KI-Aktion öffnet den Schlüsseldialog; beim Abbrechen wird keine Anfrage an Anthropic gesendet.

## Neu in Beta V4.5: Community-Update für alle unterstützten Modelle

- **Aufklappbare Steuerleiste:** Rechts bleiben bis zu drei frei wählbare Schnellaktionen plus Aufklappknopf sichtbar. Bildschirm, Tastaturlicht, Lautstärke und Medien lassen sich neben dem aktuellen Modus bedienen. Die Leiste ist optional.
- **Weniger Suchen:** Die Modusauswahl zeigt zunächst Favoriten. **Alle Modi** öffnet die vollständige Auswahl; Favoriten lassen sich im Tray-Menü ändern.
- **Piano:** Zwei Oktaven mit weißen und schwarzen Tasten, Oktavwechsel, Sustain und eigenem lokal erzeugtem Klang. Damit stehen **31 Modi** zur Verfügung.
- **MIDI für Piano, Synth und DJ:** MIDI-Ausgang und -Eingang sind im Tray-Menü wählbar. Piano und Synth senden beziehungsweise empfangen Noten; DJ sendet Pads/Steuerwerte und empfängt Sampler-Noten, Crossfader und Filter. Eingehende Daten werden nicht zurückgesendet. Virtuelle MIDI-Ports ermöglichen die Verbindung zu DAWs wie Ableton Live oder FL Studio; siehe Anleitung.
- **Bildschirm und Tastatur dimmen:** Die erweiterte Steuerleiste bietet getrennte Minus-/Plus-Tasten. Bildschirmhelligkeit benötigt einen Windows-Helligkeitsanbieter; Tastaturlicht benötigt die passende Apple-T2-HID-Schnittstelle. Nicht unterstützte Geräte erhalten eine Meldung.
- **Medien bleiben erreichbar:** Zurück, Play/Pause, Weiter, ±10 Sekunden und eine Suchleiste mit Zeitangabe laufen neben Piano, Visualizer oder anderen Modi. Titel und Zeitleiste kommen aus Windows-Mediensitzungen. Suchen funktioniert nur, wenn der Player es freigibt.
- **Bisherige Funktionen enthalten:** Esc ausblenden, Fn-Zugriff, 2008-/2170-Pixel-Ausgabe und Display-Protokoll bleiben enthalten. Eigenes BarX-Branding und App-Icon bleiben erhalten.

**Teststand:** Windows-Build, 123 Community-Prüfungen sowie die bisherigen Display- und Esc-Regressionen bestanden (insgesamt 250.852 Prüfungen). Treiberressourcen und eigenes Icon wurden verglichen; Ansichten aller 31 Modi wurden gerendert. Ein Nutzer mit MacBookPro16,4 meldete nach dem vorherigen Update wieder ein funktionierendes Touch-Bar-Bild. Neue DAW-Verbindungen, physische Helligkeitsänderungen und Mediensteuerung in einzelnen Playern sind noch nicht umfassend auf Hardware getestet. T1/WinUSB bleibt experimentell. Neue Bedientexte sind DE/EN verfügbar; weitere Sprachen verwenden teilweise Englisch als Rückfall.

## Vorschau

![Piano und Medien – echte App-Renderansicht mit Beispieldaten](docs/images/v45-piano-media.png)
![Visualizer und Medien – echte App-Renderansicht mit Beispieldaten](docs/images/v45-visualizer-media.png)

Die V4.5-Leisten oben sind echte App-Renderansichten mit Beispieldaten. Die älteren Bilder darunter sind **erzeugte Demo-Mockups**. Keine dieser Ansichten ist ein Foto eines Hardwaretests.

![Farbpipette](docs/images/color-picker.png)
![Touch-Bar-Haustier](docs/images/pet.png)
![Präsentationssteuerung](docs/images/presentation.png)
![24 Sprachen](docs/images/v4-languages.png)
![Verschlüsselter API-Schlüssel](docs/images/v4-api-key.png)
![KI-Ergebnisaktionen](docs/images/ai-text.png)

## Teststand

Ein früherer Entwicklertest meldete BarX auf einem **MacBookPro15,1**. Bei Vorbereitung von Beta V3 lief der Praxistest bereits ungefähr **zwei Stunden**. Das ist ein vom Entwickler gemeldeter Funktionstest und keine vollständige Prüfung jedes Modus.

Die vorige Beta V4 wurde unter Windows neu gebaut. Die eingebetteten Treiber-Prüfsummen, alle 22 zusätzlichen Sprachpakete (je 386 Einträge) und ein DPAPI-Ver- und Entschlüsselungstest wurden erfolgreich geprüft. Hardwareinstallation und Standby-/Aufwachverhalten wurden für dieses Update nicht erneut getestet.

T1-Macs (2016/2017) und deren Einrichtung über WinUSB sind **ungetestet**. Geräteerkennung allein bestätigt keine Kompatibilität. Der Benachrichtigungs-Ticker ist experimentell.

## Installation

1. [BarX-Beta-V4.5-Setup.exe](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.5-beta/BarX-Beta-V4.5-Setup.exe) herunterladen.
2. Starten, **Alles einrichten** wählen und die nötige Administrator-Abfrage bestätigen.
3. Checkliste befolgen und bei Aufforderung neu starten. Bei T2 die Hinweise zu Secure Boot und Testmodus beachten.
4. Profil wählen. Das Symbol im Infobereich bietet Vorschau, Einstellungen, Sprache und Treiberoptionen.

Beim Testen eine alternative Escape-Eingabe bereithalten. Escape lange drücken öffnet die F-Tasten. Die Anleitung erklärt die Rückkehr zum Originaltreiber.

[Deutsche Anleitung](ANLEITUNG.md) · [English guide](GUIDE_EN.md) · [Roadmap](ROADMAP.md)

## Aus bisherigen Versionen enthalten

- Alle 24 EU-Oberflächensprachen und DPAPI-geschützte API-Schlüssel.
- Wiederholen bei Setup-Fehlern, atomare Einstellungssicherungen, ausdrückliche KI-Ergebnisaktionen und Zeiterfassung unabhängig von der Bildrate.
- DJ, Esc ausblenden, Fn-Zugriff, modellabhängige DFR-Ausgabe und Display-Protokoll bleiben enthalten.

## Bereitstellung und Danksagung

Dieses Repository enthält die fertige BarX-Beta, deutsche und englische Anleitungen und Demo-Vorschauen. Der BarX-Anwendungsquellcode wird nicht mitgeliefert. Für BarX wird keine gesonderte Open-Source-Lizenz erteilt.

Der Installer enthält den **Touch-Bar-Treiber DFRDisplayKm von Bingxing Wang (imbushuo)** aus der Naozumi520-Distribution. Siehe [Drittanbieterhinweise](THIRD_PARTY_NOTICES.md) und [MIT-Lizenz des Treibers](third-party/DFRDisplayKm-LICENSE.txt). Diese Lizenz gilt nur für den Treiber.

## Rückmeldungen

Bitte Mac-Modellkennung, Windows-Version, BarX-Version, Schritte zum Nachstellen sowie erwartetes und tatsächliches Verhalten in einem [Issue](https://github.com/Dirtyx686/BarX/issues) angeben. API-Schlüssel und private Zwischenablageinhalte aus Protokollen und Bildern entfernen.
