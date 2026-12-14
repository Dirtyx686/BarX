# BarX für Windows und Ubuntu

**Garage Lab AI** · **Deutsch** · [English](README.md)

![BarX-Übersicht — erzeugtes Demo-Mockup](docs/images/cover-en.png)

BarX macht die Touch Bar eines Intel-MacBook Pro zum Piano, zur Präsentationssteuerung oder zur Zwischenablage, aus der du per Tipp einfügst. Sechs Profile ordnen die 31 Modi. Unter Windows gehören dazu ein MIDI-Ribbon-Synth, DJ-Steuerungen und eine Medienleiste neben dem aktiven Modus.

| Ausgabe | Download | Anleitung |
| --- | --- | --- |
| Windows / Boot Camp · Beta V4.6 (0.9.4.6) | [Windows-Installer](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.6-beta/BarX-Beta-V4.6-Setup.exe) | [Windows-Anleitung](ANLEITUNG.md) |
| Ubuntu 24.04 nativ · 0.2.2 | [Repository als ZIP laden](https://github.com/Dirtyx686/BarX/archive/refs/tags/v0.9.4.6-beta.zip) | [Ubuntu einrichten](Ubuntu/README.md) |

## Windows V4.6 · Piano und MIDI

![BarX V4.6 mit Reglern für Oktaven und Tastenbreite](docs/images/v46-piano-en.png)

- **Tastatur anpassen.** Mit **Oktaven** stellst du 1 bis 10 sichtbare Oktaven ein. **Tastenbreite** verändert den Ausschnitt in Schritten von einer weißen Taste. Tippe auf die linke oder rechte Reglerhälfte oder ziehe den Finger darüber. Die Pfeile verschieben den Ausschnitt um eine Oktave. BarX speichert die Einstellung für den nächsten Start.
- **Noten zur DAW senden.** Die automatische Auswahl bevorzugt **BarX Out** und überspringt **BarX In**. Beim Öffnen zeigt das MIDI-Menü die verfügbaren Anschlüsse und den Verbindungsstatus. V4.6 behebt den Verlust von Noten nach dem Wiederverbinden eines Ausgangs. [Piano und MIDI einrichten](ANLEITUNG.md#piano-synth-und-midi)

![MIDI-Menü von BarX V4.6](docs/images/v46-midi-en.png)

Für ein Instrument in Ableton Live legst du unter Windows ein virtuelles MIDI-Kabel wie **BarX Out** an. Wähle es in BarX als Ausgang und aktiviere für diesen Eingang in Live **Track**. Wähle den Eingang auf einer MIDI-Spur mit Instrument. Stelle den Monitor auf **In** oder wähle **Auto** und schalte die Spur scharf. [MIDI-Einstellungen in Ableton Live](https://help.ableton.com/hc/en-us/articles/209774205-Live-s-MIDI-Settings)

Der Windows-Build wurde mit simulierten WinMM-Anschlüssen auf Notenpaare, Portauswahl und Wiederverbindung geprüft. Ein Praxistest mit Ableton Live unter Windows steht aus. [Zweisprachige Versionshinweise](docs/releases/v4.6.md) · [Versionsarchiv](https://github.com/Dirtyx686/BarX/releases)

## Windows-Beta / Haftungsausschluss

**BETA-SOFTWARE. Nutzung auf eigene Gefahr. Keine Gewährleistung. Garage Lab AI übernimmt keine Haftung für Schäden durch Installation oder Nutzung.**

Unter Windows auf T2-MacBooks benötigt der mitgelieferte Treiber den Windows-Testmodus und deaktiviertes Secure Boot. Die Installation verändert Treiberzuweisungen und Starteinstellungen. Manche Spiele mit Anti-Cheat starten im Testmodus nicht. Läuft BarX nicht, kann die Touch Bar einschließlich Escape schwarz bleiben. Bitte vor der Installation die Anleitung lesen.

Starte den Windows-Installer und wähle **Alles einrichten**. Folge der Checkliste und wähle dein Profil. Über das BarX-Symbol im Infobereich öffnest du Vorschau, Einstellungen und Treiberoptionen. Die Windows-Anleitung erklärt auch die Fehlersuche und den Wechsel zurück zum Originaltreiber. [Windows-Anleitung](ANLEITUNG.md)

## Ubuntu 24.04 · 0.2.2

Die Ubuntu-Ausgabe enthält 31 Originalmodule, GTK-Einstellungen und ein Symbol in der GNOME-Leiste. Installiere sie aus dem Ordner **Ubuntu** des Repositorys. Öffne **BarX · Ubuntu** in der Anwendungsübersicht. Über **Einstellungen …** im Symbolmenü der oberen Leiste konfigurierst du BarX. Display mit 2170 × 60 Pixeln, Touch-Eingabe und Start nach einem Neustart wurden auf einem MacBookPro15,1 mit GNOME 46, Wayland und T2-Kernel geprüft. [Ubuntu-Anleitung](Ubuntu/README.md)

## Weitere Modi und Bedienelemente

Diese beiden Touch-Bar-Ansichten hat BarX mit Beispieldaten gerendert. Neben Piano und Visualizer ist jeweils die Mediensteuerung geöffnet.

![Piano und Medien – echte App-Renderansicht mit Beispieldaten](docs/images/v45-piano-media-en.png)

![Visualizer und Medien – echte App-Renderansicht mit Beispieldaten](docs/images/v45-visualizer-media-en.png)

Das Titelbild und die folgenden sechs Illustrationen sind erzeugte Demo-Mockups.

![Farbpipette](docs/images/color-picker-en.png)

![Touch-Bar-Haustier](docs/images/pet-en.png)

![Präsentationssteuerung](docs/images/presentation-en.png)

![24 Sprachen](docs/images/v4-languages-en.png)

![Verschlüsselter API-Schlüssel](docs/images/v4-api-key-en.png)

![KI-Ergebnisaktionen](docs/images/ai-text-en.png)

## Projektinformationen

Die Windows-Oberfläche unterstützt alle 24 EU-Amtssprachen. Neue Bedienelemente erscheinen teilweise auf Englisch. Der optionale KI-Textmodus verarbeitet markierten Text bei Anthropic und verwendet deinen eigenen API-Schlüssel. [KI-Text einrichten und Datenschutzhinweise](ANLEITUNG.md#ki-text-einrichten-claude)

Der mitgelieferte Treiber DFRDisplayKm stammt von Bingxing Wang (imbushuo) aus der Naozumi520-Distribution. Seine MIT-Lizenz gilt für den Treiber. [Drittanbieterhinweise](THIRD_PARTY_NOTICES.md) · [Treiberlizenz](third-party/DFRDisplayKm-LICENSE.txt)

Nenne bei Fehlermeldungen Mac-Modellkennung, Betriebssystem, BarX-Version und die Schritte zum Nachstellen. Entferne API-Schlüssel und private Zwischenablageinhalte aus Protokollen oder Bildern. [Fehler melden](https://github.com/Dirtyx686/BarX/issues) · [Roadmap](ROADMAP.md)
