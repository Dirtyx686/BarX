# BarX — Beta V4.4
**Garage Lab AI · Touch Bar unter Windows / Boot Camp · Version 0.9.4.4**

**Deutsch** · [English](README.md) · [Beta V4.4 herunterladen](https://github.com/Dirtyx686/BarX/releases/tag/v0.9.4.4-beta)

![BarX-Übersicht — erzeugtes Demo-Mockup](docs/images/cover.png)

BarX macht die Touch Bar eines Intel-MacBook Pro unter Windows zum konfigurierbaren Bildschirm mit Touch: **30 Modi in sechs Profilen** für Studium, Business, Office, kreative Arbeit und Fun. Die Oberfläche unterstützt alle 24 Amtssprachen der EU; Anleitungen und Vorschauen gibt es auf Deutsch und Englisch.

## Beta / Haftungsausschluss

**BETA-SOFTWARE. Nutzung auf eigene Gefahr. Keine Gewährleistung. Garage Lab AI übernimmt keine Haftung für Schäden durch Installation oder Nutzung.**

Auf T2-MacBooks benötigt der mitgelieferte Treiber den Windows-Testmodus und deaktiviertes Secure Boot. Die Installation verändert Treiberzuweisungen und Starteinstellungen. Manche Spiele mit Anti-Cheat starten im Testmodus nicht. Läuft BarX nicht, kann die Touch Bar einschließlich Escape schwarz bleiben. Bitte vor der Installation die Anleitung lesen.

## Funktionen

- Farbpipette: Farbe unter dem Mauszeiger, HEX/RGB/HSL und HEX per Tipp kopieren.
- Präsentationssteuerung und Sprechernotizen; Meeting-Steuerung und Mikrofonpegel.
- Zwischenablage, Textbausteine, Zeichen, Zeichenzähler und Scrollen.
- Fokus-Timer, Karteikarten, Abgaben, Tages-Zeitstrahl und Projekt-Zeiterfassung.
- Feuerwerk, Haustier, Ribbon-Synth, Ambilight und Musik-Visualizer.
- Wetter, Kurs-Ticker, Soundboard und kleine Spiele.
- Optionale Claude-Textaktionen mit eigenem Anthropic-API-Schlüssel. Markierter Text wird an Anthropic gesendet; Ergebnisse werden erst nach einer Aktion eingefügt oder kopiert. API-Nutzung kann Kosten verursachen. Der Schlüssel wird mit Windows DPAPI verschlüsselt gespeichert.


## KI-Text einrichten (Claude)

Der Modus **KI-Text** ist in **Marketing & Kreativ**, **Studium**, **Business**, **Office** und **Alles** verfügbar. Er benötigt einen eigenen Anthropic-API-Schlüssel; die API-Nutzung kann Kosten verursachen.

1. In der [Claude Console](https://console.anthropic.com/) einen API-Schlüssel erstellen.
2. Rechtsklick auf das BarX-Symbol → **KI-Schlüssel (API-Key) eingeben …**, Schlüssel eintragen und **Speichern** wählen. BarX verschlüsselt ihn mit Windows DPAPI für dein Windows-Konto auf diesem PC.
3. Text in einer Anwendung markieren, **KI-Text** öffnen und eine Aktion wie Kürzen, Korrigieren oder Übersetzen wählen.
4. Ergebnis prüfen und **Einfügen**, **Kopieren** oder **Verwerfen** wählen. Nach einem Fensterwechsel vor dem Einfügen das Ziel prüfen.

**Datenschutz:** Markierter Text wird zur Verarbeitung an Anthropic gesendet. Der Schlüssel steht verschlüsselt als `dpapi:…` in `%AppData%\BarX\settings.json`. Vorhandene Klartext-Schlüssel werden beim Start umgewandelt und aus Sicherungen sowie älteren Einstellungskopien entfernt. Einstellungen und Sicherungen nicht weitergeben. Nach einem PC- oder Kontowechsel den Schlüssel erneut eingeben. Ohne Schlüssel bleiben die übrigen 29 Modi verfügbar. Eine KI-Aktion öffnet den Schlüsseldialog; beim Abbrechen wird keine Anfrage an Anthropic gesendet.

## Neu in Beta V4.4: Update für alle unterstützten Modelle

**Dieses Update ist für alle von BarX unterstützten Modelle vorgesehen.** Die Esc-Option und die Diagnosefunktionen stehen modellübergreifend zur Verfügung. Zusätzlich enthält V4.4 eine gezielte Größenkorrektur für die unten genannten 16-Zoll-Modelle.

- **Esc ausblenden:** Rechtsklick → **Esc-Taste ausblenden**. Die Auswahl wird gespeichert; Modusknopf und Inhalt rücken nach links. Standardmäßig bleibt Esc sichtbar.
- **F-Tasten bleiben erreichbar:** Fn halten oder bei ausgeblendeter Esc-Taste **Modus lange drücken**; erneut lange drücken schließt die F-Tasten.
- **Display-Protokoll:** Rechtsklick → **Touch-Bar-Protokoll öffnen** öffnet `%AppData%\BarX\display.log`. Es enthält Modell, Windows-Build, erkannte Treiber und Übertragungsfehler. Ein geöffneter Treiber wird zunächst als Prüfung angezeigt; gesendete Bilder erhalten einen eigenen Status.
- **Auflösung auswählbar:** Rechtsklick → **Touch-Bar-Auflösung (DFR)** → Automatisch, 2008 × 60 oder 2170 × 60. Eine manuelle Änderung gilt nach dem Beenden und erneuten Starten von BarX.
- **Zusätzliche Korrektur für 16-Zoll-Modelle:** Die DFR-Ausgabe erkennt `MacBookPro16,1` und `MacBookPro16,4` und verwendet **2008 × 60** statt pauschal 2170 × 60 Pixel. Das vollständige Bild wird horizontal angepasst; die rechten Bedienelemente bleiben erhalten. Die Größenabweichung ist im [DFR-Host für das 16-Zoll-Modell](https://github.com/Naozumi520/mbp16-DFRContentHost) dokumentiert.

**Teststand:** Windows-Build, Treiber-Prüfsummen, beide Ausgabegrößen einschließlich vollständigem rechten Bildrand sowie Esc-/Touch-/Einstellungsregressionen wurden geprüft. Der Test am betroffenen MacBookPro16,4 mit Windows 11 steht aus. Die Größenkorrektur behebt einen belegten Kompatibilitätsfehler im Code; sie ist noch keine Bestätigung, dass der gemeldete schwarze Bildschirm damit behoben ist. T1 und der WinUSB-Pfad wurden durch diesen DFR-Fix nicht zusätzlich validiert.

Wenn die Leiste schwarz bleibt, bitte Version V4.4, den Status im Vorschaufenster und `display.log` melden. Keine Einstellungsdatei mit API-Schlüssel mitsenden.

## Vorschau

Die Bilder sind **erzeugte Demo-Mockups mit Beispieldaten**, keine Fotos eines Hardwaretests.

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

1. [BarX-Beta-V4.4-Setup.exe](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.4-beta/BarX-Beta-V4.4-Setup.exe) herunterladen.
2. Starten, **Alles einrichten** wählen und die nötige Administrator-Abfrage bestätigen.
3. Checkliste befolgen und bei Aufforderung neu starten. Bei T2 die Hinweise zu Secure Boot und Testmodus beachten.
4. Profil wählen. Das Symbol im Infobereich bietet Vorschau, Einstellungen, Sprache und Treiberoptionen.

Beim Testen eine alternative Escape-Eingabe bereithalten. Escape lange drücken öffnet die F-Tasten. Die Anleitung erklärt die Rückkehr zum Originaltreiber.

[Deutsche Anleitung](ANLEITUNG.md) · [English guide](GUIDE_EN.md) · [Roadmap](ROADMAP.md)

## Aus bisherigen Versionen enthalten

- Alle 24 EU-Oberflächensprachen und DPAPI-geschützte API-Schlüssel.
- Wiederholen bei Setup-Fehlern, atomare Einstellungssicherungen, ausdrückliche KI-Ergebnisaktionen und Zeiterfassung unabhängig von der Bildrate.
- Der aktuelle lokale DJ-Modus ist enthalten; damit stehen 30 Modi zur Verfügung.

## Bereitstellung und Danksagung

Dieses Repository enthält die fertige BarX-Beta, deutsche und englische Anleitungen und Demo-Vorschauen. Der BarX-Anwendungsquellcode wird nicht mitgeliefert. Für BarX wird keine gesonderte Open-Source-Lizenz erteilt.

Der Installer enthält den **Touch-Bar-Treiber DFRDisplayKm von Bingxing Wang (imbushuo)** aus der Naozumi520-Distribution. Siehe [Drittanbieterhinweise](THIRD_PARTY_NOTICES.md) und [MIT-Lizenz des Treibers](third-party/DFRDisplayKm-LICENSE.txt). Diese Lizenz gilt nur für den Treiber.

## Rückmeldungen

Bitte Mac-Modellkennung, Windows-Version, BarX-Version, Schritte zum Nachstellen sowie erwartetes und tatsächliches Verhalten in einem [Issue](https://github.com/Dirtyx686/BarX/issues) angeben. API-Schlüssel und private Zwischenablageinhalte aus Protokollen und Bildern entfernen.
