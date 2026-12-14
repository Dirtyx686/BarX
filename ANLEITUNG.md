# BarX Beta V4.6 für Windows / Boot Camp

Diese Anleitung beschreibt die Windows-Einrichtung auf Intel-MacBook-Pro-Modellen mit Touch Bar. Für die native Ubuntu-Ausgabe 0.2.2 folge der [Ubuntu-Anleitung](Ubuntu/README.md).

V4.6 ergänzt zwei Piano-Regler für den Oktavumfang und die Tastenbreite. Die Windows-Version korrigiert die MIDI-Auswahl und sendet nach dem Wiederverbinden eines Kabels wieder vollständige Notenpaare. [Zweisprachige Versionshinweise](docs/releases/v4.6.md)

## Steuerleiste, Favoriten, Musik und Helligkeit bedienen

### Steuerleiste und Favoriten

Rechts öffnet **‹** die Steuerleiste; **›** klappt sie zu. **Medien/System** wechselt die erweiterte Ansicht. Der gewählte Modus bleibt links bedienbar. Rechtsklick auf das Tray-Symbol → **Steuerleiste**: Leiste ein-/ausblenden und bis zu drei Schnellaktionen wählen. Zum Ersetzen zuerst eine Aktion abwählen. Der Aufklappknopf bleibt zusätzlich verfügbar.

**Modus** öffnet Favoriten; **Alle Modi/Favoriten** wechselt die Auswahl. Rechtsklick → **Favoriten** legt fest, was zuerst erscheint. Die Profilauswahl begrenzt weiterhin die angezeigten Modi. Piano und Synth sind unter **Fun**, **Marketing & Kreativ** und **Alles** erreichbar.

### Piano, Synth und MIDI

Öffne **Modus → Piano**. Anfangs siehst du zwei Oktaven ab C3. Die schwarzen Tasten spielst du oben, die weißen darunter. Gleite zum Tonwechsel, spiele Akkorde mit mehreren Fingern oder tippe auf **Sustain**, um Noten zu halten.

| Bedienelement | Geste und Wirkung |
| --- | --- |
| **Oktaven** | Tippe auf die linke oder rechte Hälfte oder ziehe waagerecht. Der sichtbare Umfang lässt sich in ganzen Oktaven von 1 bis 10 einstellen. |
| **Tastenbreite** | Tippe oder ziehe nach rechts für breitere, nach links für schmalere Tasten. Pro Schritt verändert sich die sichtbare Anzahl um eine weiße Taste, von 7 bis 70 weißen Tasten. |
| **‹ / ›** | Verschiebe den Ausschnitt um eine Oktave nach unten oder oben, bis zur Grenze des MIDI-Notenbereichs. |

BarX speichert Breite und Position nach dem Einstellen. Hältst du eine Taste und änderst mit einem zweiten Finger den Ausschnitt, behält die gehaltene Note ihre Tonhöhe, bis du mit dem spielenden Finger gleitest oder loslässt. Der Ribbon-Synth hat seine eigenen Bedienelemente. Piano und Synth können ihren lokalen Klang unabhängig von der MIDI-Verbindung spielen.

![Piano beim Spielen mit einstellbarem Umfang und Tastenbreite](docs/images/v46-piano-en.png)

#### Piano mit Ableton Live verbinden

1. Starte einen Anbieter für virtuelle MIDI-Kabel, der zu deiner Windows-Version passt, zum Beispiel loopMIDI. Lege einen Port namens **BarX Out** an und lass den Anbieter während des Spielens laufen. [loopMIDI](https://www.tobias-erichsen.de/software/loopmidi.html)
2. Öffne per Rechtsklick auf das BarX-Symbol **MIDI / Instrumente → MIDI-Ausgang → BarX Out**. Der Status zeigt den geöffneten Ausgang. **Automatisch** bevorzugt einen als Ausgang benannten BarX-Port. Bei mehreren gleichrangigen Zielen fordert BarX zur Auswahl auf. Öffne dieses Menü erneut, nachdem du einen Port erstellt oder wieder angeschlossen hast.
3. Öffne in Live **Einstellungen → Link, Tempo & MIDI** und aktiviere für den Eingang **BarX Out** die Option **Track**. Lade ein Instrument auf eine MIDI-Spur und wähle unter **MIDI von** den Eingang **BarX Out**. Wähle alle Kanäle oder den in BarX eingestellten Kanal (Standard 1). Stelle den Monitor auf **In** oder wähle **Auto** und schalte die Spur scharf. Spiele eine Taste und beobachte die MIDI-Eingangsanzeige in Live. [MIDI-Einstellungen in Ableton Live](https://help.ableton.com/hc/en-us/articles/209774205-Live-s-MIDI-Settings)
4. Soll nur das Instrument aus Live zu hören sein, schalte in BarX **Lokalen Instrumentklang abspielen** aus. Unter **Für DAWs: virtuelle MIDI-Ports einrichten** findest du die Kurzanleitung auch im Tray. Für FL Studio oder eine andere DAW aktivierst du dasselbe Kabel dort als MIDI-Eingang und weist es einem Instrument zu.

![WinMM-MIDI-Menü mit Ausgangsauswahl und Verbindungsstatus](docs/images/v46-midi-en.png)

Zeigt der Status **Kein MIDI-Ausgang**, prüfe den Anbieter und wähle das gewünschte Kabel. Eine WinMM-Meldung benennt den Anschluss, den Windows nicht öffnen oder beschreiben konnte. BarX versucht die Verbindung automatisch erneut. Durch erneute Auswahl des Ports kannst du sie sofort aufbauen. **Alle Noten aus (Panic)** beendet klingende Noten.

Für MIDI in die Gegenrichtung legst du ein zweites Kabel namens **BarX In** an. Wähle es in der DAW als Ausgang und in BarX als **MIDI-Eingang**. Standardmäßig ist der Eingang aus. Piano und Synth empfangen auf dem gewählten Kanal und senden empfangene Nachrichten nicht zurück. DJ verwendet Kanal 1–4 für Deck A–D und Kanal 1 für den Crossfader. Die voreingestellte Anschlagstärke beträgt 100. Über `MidiVelocity` in den Einstellungen sind Werte von 1 bis 127 möglich.

DJ verwendet seine vorhandenen Tastaturzuordnungen. Eine Vorgabe aus `dj-tasten.txt` gilt unter **Automatisch** im DJ-Modus. Eine ausdrückliche Auswahl im MIDI-Menü hat Vorrang. Sampler-Noten und Controller-Nummern für die DAW-Zuweisung stehen in dieser Datei.

### Medien und Helligkeit

In der erweiterten **Medien**-Ansicht: Zurück/Play/Weiter, ±10s und die Position im Titel antippen oder ziehen. Ohne Windows-Mediensitzung verwenden Transporttasten normale Medientasten; es gibt dann keine Suchleiste. Bietet ein Player kein Suchen an, wird das angezeigt. Im Visualizer sind **Stil** und **Medien** getrennte Schaltflächen; Medien öffnet dieselbe Steuerleiste.

In **System** regeln **Bild −/+** den Bildschirm, **Tasten −/+** die Tastaturbeleuchtung und **Ton −/+ / Stumm** die Lautstärke. Helligkeit ändert sich in 10-Prozent-Schritten. Bildschirmsteuerung setzt die Windows-WMI-Helligkeitsschnittstelle des internen Panels voraus; externe Monitore ohne diesen Anbieter werden nicht gesteuert. Tastaturlicht verwendet ausschließlich die erkannte Apple-T2-Backlight-HID-Schnittstelle mit passendem Berichtslayout. Ein fremder SMC-Treiber wird dafür nicht installiert. Andere Geräte können diese Funktion nicht unterstützen. Beim Start wird keine Helligkeit geschrieben; Änderungen erfolgen erst per Tipp. Der ursprüngliche Tastaturlicht-Powerstatus kann nicht zuverlässig gelesen werden, daher kann der erste Tipp das Licht einschalten.

BarX macht die Touch Bar deines Intel-MacBook Pro mit Touch Bar unter Windows zu einem eigenen kleinen Bildschirm mit Touch – mit 31 Modi für Studium, Business, Office, Marketing und Fun.

## Escape, Displaygröße und Diagnose

- **Esc ausblenden:** Rechtsklick → **Esc-Taste ausblenden**. Die Auswahl wird gespeichert; Modusknopf und Inhalt rücken nach links. Standardmäßig bleibt Esc sichtbar.
- **F-Tasten bleiben erreichbar:** Fn halten oder bei ausgeblendeter Esc-Taste **Modus lange drücken**; erneut lange drücken schließt die F-Tasten.
- **Display-Protokoll:** Rechtsklick → **Touch-Bar-Protokoll öffnen** öffnet `%AppData%\BarX\display.log`. Es enthält Modell, Windows-Build, erkannte Treiber und Übertragungsfehler. Ein geöffneter Treiber wird zunächst als Prüfung angezeigt; gesendete Bilder erhalten einen eigenen Status.
- **Auflösung auswählbar:** Rechtsklick → **Touch-Bar-Auflösung (DFR)** → Automatisch, 2008 × 60 oder 2170 × 60. Eine manuelle Änderung gilt nach dem Beenden und erneuten Starten von BarX.
- **Zusätzliche Korrektur für 16-Zoll-Modelle:** Die DFR-Ausgabe erkennt `MacBookPro16,1` und `MacBookPro16,4` und verwendet **2008 × 60** statt pauschal 2170 × 60 Pixel. Das vollständige Bild wird horizontal angepasst; die rechten Bedienelemente bleiben erhalten. Die Größenabweichung ist im [DFR-Host für das 16-Zoll-Modell](https://github.com/Naozumi520/mbp16-DFRContentHost) dokumentiert.

Bleibt die Leiste schwarz, gib im Fehlerbericht die installierte BarX-Version, den Status im Vorschaufenster und `display.log` an.

## BarX erkennt dein Gerät
| Gerät | Was eingerichtet wird |
|---|---|
| MacBook Pro mit Touch Bar, **T2** (2018–2020) | Touch-Bar-Treiber + Windows-Testmodus (getestet) |
| MacBook Pro mit Touch Bar, **T1** (2016/17) | zuerst **ohne Testmodus** (Windows-Standardtreiber WinUSB); klappt das nicht, automatisch Treiber + Testmodus (experimentell) |
| **Ohne Touch Bar** | nur die App – kein Treiber, kein Testmodus; die Leiste erscheint im Vorschaufenster |

Außerdem: **esc lange drücken** zeigt F1–F12; Menüpunkt **„Touch-Bar-Treiber neu zuweisen …“**, falls die Leiste schwarz bleibt.

## Sprachen und KI-Schlüssel
- **Alle 24 Amtssprachen der EU:** Bulgarisch, Dänisch, Deutsch, Englisch, Estnisch, Finnisch, Französisch, Griechisch, Irisch, Italienisch, Kroatisch, Lettisch, Litauisch, Maltesisch, Niederländisch, Polnisch, Portugiesisch, Rumänisch, Schwedisch, Slowakisch, Slowenisch, Spanisch, Tschechisch, Ungarisch. BarX startet in der Sprache von Windows (sonst Englisch); umschalten über Rechtsklick → **Sprache / Language**.
- **KI-Schlüssel verschlüsselt:** Der Anthropic-API-Schlüssel wird mit Windows DPAPI verschlüsselt gespeichert – nur dein Windows-Konto kann ihn lesen. Eingabe über Rechtsklick → **KI-Schlüssel (API-Key) eingeben …**. Ein früher von Hand eingetragener Klartext-Schlüssel wird beim Start automatisch umgewandelt und auch aus `settings.json.bak` und älteren Kopien entfernt.

## Setup-Fehler und Einstellungssicherungen
- **Klare Fehlermeldungen beim Einrichten:** Klappt ein Schritt nicht (Testmodus, Treiber, Zuweisung), meldet BarX den Grund und bietet **„Erneut versuchen“** an – statt fälschlich „Fertig“ zu zeigen. Details: `C:\ProgramData\BarX\installation.log` und `letzter-fehler.txt`.
- **KI-Text:** Das Ergebnis wird nicht mehr automatisch eingefügt, sondern bereitgehalten – **Einfügen**, **Kopieren** oder **Verwerfen** tippen. Ist inzwischen ein anderes Fenster aktiv, wird der Knopf orange.
- **Einstellungen sicher:** Vorige Version bleibt als `settings.json.bak`. Ist `settings.json` fehlerhaft, lädt BarX die Sicherung (oder Standardwerte) und überschreibt deine Datei **nicht** – eine Meldung zeigt die Fehlerstelle.
- **Zeiterfassung genau:** misst mit der Systemuhr; Standby und Pausen über 10 Minuten werden nicht mitgezählt.
- **Deutsch & Englisch:** BarX startet in der Sprache von Windows; umschalten über Rechtsklick → **Sprache / Language** (englische Anleitung: `GUIDE_EN.md`).

## Installation – ein Klick

1. [BarX-Beta-V4.6-Setup.exe](https://github.com/Dirtyx686/BarX/releases/download/v0.9.4.6-beta/BarX-Beta-V4.6-Setup.exe) doppelklicken. (Eine eventuell laufende alte BarX wird automatisch beendet.)
2. Im Fenster **„Touch Bar einrichten“** auf **„Alles einrichten“** klicken und die Administrator-Abfrage bestätigen. BarX
   - installiert sich nach `%LocalAppData%\Programs\BarX` (Startmenü, Desktop-Verknüpfung, startet mit Windows),
   - schaltet bei Bedarf den Windows-Testmodus ein,
   - installiert den **eingebauten Touch-Bar-Treiber** (DFRDisplayKm) und weist ihn der Touch Bar zu.
3. **„Jetzt neu starten“** – danach zeigt die Touch Bar BarX. Bleibt sie schwarz: ein zweites Mal neu starten (bekannter T2-Kaltstart-Effekt).
4. Beim ersten Start wählst du dein **Profil** (Studium, Business, Office, Marketing, Fun, Alles).

Die Checkliste im Fenster zeigt jederzeit, was fertig ist. Wieder aufrufen: Rechtsklick aufs BarX-Symbol → **Touch Bar einrichten …**

**Einzige Handarbeit – nur falls die Checkliste „Secure Boot“ rot zeigt:** Mac neu starten, **Cmd+R** halten → Dienstprogramme → Startsicherheitsdienstprogramm → „Keine Sicherheit“. (Steht unten rechts auf dem Desktop „Testmodus“, ist das bereits erledigt.)

**Leiste bleibt schwarz?** Rechtsklick aufs Symbol → **Touch-Bar-Treiber neu zuweisen …** → neu starten.

**Zurück zum Original:** Rechtsklick aufs Symbol → **Treiber entfernen** → neu starten. Testmodus ausschalten (optional): Eingabeaufforderung als Admin → `bcdedit /set testsigning off`.

Protokoll der Treiber-Installation: `C:\ProgramData\BarX\installation.log`

### Gut zu wissen
- Im Windows-**Testmodus** starten manche Spiele mit Anti-Cheat (z. B. Valorant, Fortnite) nicht.
- Wenn BarX **nicht läuft**, bleibt die Touch Bar schwarz – auch **Esc** fehlt dann. BarX startet deshalb automatisch mit Windows.
- **Fn halten** zeigt F1–F12 sowie Lautstärke und Play/Pause. Alternativ: **esc lange drücken**.
- Touch links/rechts vertauscht? Menü → „Touch spiegeln“.
- Ohne Treiber zeigt das **Vorschaufenster** die Leiste auf dem Bildschirm (Maus = Finger).

## Bedienung

| Element | Funktion |
|---|---|
| **esc** (ganz links) | Escape-Taste – immer da |
| **Modus**-Knopf | Modus wählen (wischen zum Blättern), erste Kachel = Profil wechseln |
| Tippen | Knopf auslösen |
| Lange drücken | Zweitfunktion (anheften, zurücksetzen, löschen …) |
| Grüner Punkt am Modus-Knopf | Modus wurde automatisch gewählt (Präsentation / Meeting) |

## Profile
- **Studium:** Fokus, Mitschrift, Karteikarten, Abgaben, Zitieren, Präsentation, Zeichenzähler, Scrollen, Tag, KI, Pausen-Spiele, Haustier
- **Business:** Meeting, Präsentation, Tag, Zeiterfassung, Textbausteine, Zwischenablage, Ruhe-Ampel, Kurse, KI, Benachrichtigungen, Abstimmung, System
- **Office:** Zwischenablage, Textbausteine, Zeichen, Scrollen, Meeting, Tag, Ruhe-Ampel, Fokus, KI, Benachrichtigungen, System
- **Marketing & Kreativ:** Zeichen & Emojis, Zeichenzähler, Farbpipette, Zwischenablage, Textbausteine, KI, Präsentation, Abstimmung, Soundboard, Kurse, Benachrichtigungen
- **Fun:** Feuerwerk, Haustier, Synth, Ambilight, Visualizer, Wetter, Pausen-Spiele, Soundboard
- **Alles:** alle 31 Modi

## Die Modi
- **Präsentation** – startet automatisch bei PowerPoint-Bildschirmpräsentation: Folien-Vorschau zum Antippen, ◀ ▶, Fortschritt, Bildschirm schwarz, Redezeit-Timer (tippen = Zielzeit, lange = Reset). **Notizen** = Teleprompter mit deinen Sprechernotizen. ◀ ▶ funktionieren auch in Browser/PDF.
- **Meeting** – startet automatisch, sobald eine App dein Mikro nutzt (Teams, Zoom, Discord, Browser …): Mikro stumm/an für alle Apps, Pegel, Warnung „Du redest, bist aber stumm“, **Redeanteil**, Warnung nach 3 Min Dauerreden, Countdown bis zum Meetingende (tippen = +15 Min).
- **Zwischenablage** – die letzten 10 Texte, Links, Bilder. Tippen = einfügen, lange = anheften.
- **Fokus** – Pomodoro als brennende Zündschnur, Haustier „Bit“ (freut sich übers Schreiben, wird traurig bei YouTube/Instagram & Co.), Tages-Wortziel (tippen = Ziel ändern), Feuerwerk beim Erreichen.
- **Feuerwerk** – jede Taste zündet Funken genau darüber. Leertaste = Welle, Enter = Rakete, Touch = Feuerwerk, schnelles Tippen = Combo.
- **Haustier** – Tamagotchi: wächst mit XP (Wörter, Pomodoros, Karteikarten, Streicheln) und bekommt Schleife, Sonnenbrille, Krone, Aura. Streicheln, schubsen, füttern (beim Tippen fallen Krümel).
- **Piano** – einstellbare Tastatur für lokale Klänge und MIDI-Instrumente, mit Sustain und Oktavnavigation.
- **Synth** – Ribbon-Instrument, mehrere Finger = Akkorde; Skala/Gleiten, 4 Klangfarben, Echo.
- **Ambilight** – Leiste übernimmt die Farben vom unteren Bildschirmrand (tippen = Sättigung).
- **Visualizer** – Spektrum der gerade laufenden Musik + Titel aus Spotify/YouTube (tippen = Stil).
- **Wetter** – animierter Regen/Schnee/Sonne/Gewitter + 12-Stunden-Vorschau (Ort: `City`).
- **Pausen-Spiele** – Reaktionstest, Runner, Fang den Punkt. Im Profil Studium nur in der Pomodoro-Pause.
- **Soundboard** – Applaus, Trommelwirbel, Tusch, Ta-da, Fail, Gong … (alles selbst erzeugt).
- **Zeichen & Emojis** – € → ✓ „“ – • © ™ 🚀 🔥 👍 … direkt einfügen.
- **System** – CPU, RAM als Lauflicht, CPU-Verlauf, Akku, Uhr.
- **Scrollen** – Finger über die Leiste wischen = scrollen mit Schwung; Anfang/Ende, Bild↓, ↕/↔.
- **Tag** – Zeitstrahl mit Terminen und Jetzt-Markierung. Liest Outlook (Desktop) automatisch, sonst `DayEvents`.
- **Benachrichtigungen** – Windows-Toasts laufen als Lauftext, inkl. Handy-Nachrichten über „Smartphone-Link“; neue Meldungen kurz in jedem Modus. (Experimentell.)
- **Mitschrift** – Marker wie „[00:42:10 ⭐ Wichtig]“ per Tipp in deine Notizen; mit „Vorlesung starten“ enthalten sie die Aufnahmezeit.
- **Karteikarten** – Frage tippen → Antwort → Gewusst / Nochmal. Karten in `karteikarten.txt` (Frage ; Antwort).
- **Abgaben** – Countdown-Balken zu deinen Deadlines (`Deadlines`).
- **Zitieren / Textbausteine** – Tippen = einfügen; **+** = markierten Text als neuen Baustein speichern; lange = löschen.
- **Zeichenzähler** – live beim Tippen oder für markierten Text, mit Limits für X, Instagram, LinkedIn, Meta-Description, SEO-Titel, SMS.
- **Farbpipette** – Farbe unter dem Mauszeiger, tippen = HEX kopieren; Finger ziehen = Bildschirmzeile abtasten.
- **Zeiterfassung** – Projekt antippen = Zeit läuft (lange = zurücksetzen); Projekte in `Projects`.
- **Kurse** – Krypto (CoinGecko) und Aktien (Yahoo) als Laufband (`Crypto`, `Stocks`).
- **Abstimmung** – Stimmen zählen per Tipp (lange = −1).
- **Ruhe-Ampel** – grün/gelb/rot für Leute neben dir; automatisch rot im Call, gelb im Fokus.
- **KI-Text** – Text markieren → Kürzen, Freundlicher, Formeller, Korrigieren, Übersetzen, Stichpunkte, Hashtags, Social Post. Das Ergebnis wird bereitgehalten: **Einfügen**, **Kopieren** oder **Verwerfen** tippen. Braucht einen API-Key von console.anthropic.com – eingeben über Rechtsklick → **KI-Schlüssel (API-Key) eingeben …** (wird verschlüsselt gespeichert).

## Einstellungen
Rechtsklick aufs Symbol → **Einstellungen bearbeiten** öffnet `%AppData%\BarX\settings.json` im Editor. Nach dem Speichern → **Einstellungen neu laden**. Dort stehen u. a. Textbausteine, Zitate, Symbole, Marker, Termine, Deadlines, Projekte, Kurse, Ort, Ablenkungs-Seiten, Pomodoro-Längen, `Language` (Sprachcode wie `"de"`, `"fr"`, `"pl"` oder leer = Windows-Sprache) und der KI-Schlüssel – dieser nur verschlüsselt (`"dpapi:…"`); am bequemsten über das Menü eingeben.

Fehlerprotokoll: `%AppData%\BarX\fehler.log`.


## Bekannte Einschränkungen
- Auf **T2-Macs** ist der freie Touch-Bar-Treiber nicht von Microsoft signiert → **Windows-Testmodus** ist nötig (Wasserzeichen unten rechts; manche Spiele mit Anti-Cheat starten nicht). Ein Weg über den Microsoft-Standardtreiber WinUSB wurde getestet, funktioniert auf T2-Macs unter Boot Camp aber nicht. Ohne Testmodus geht es nur mit einer offiziellen Microsoft-Signatur des Treibers.
- Bunte Emojis werden auf der Leiste einfarbig angezeigt (eingefügt werden sie bunt).
- Nach einem Kaltstart bleibt die Leiste selten schwarz → einmal neu starten.
- Benachrichtigungs-Ticker ist experimentell.
- T1-Unterstützung (2016/17) ist ungetestet.
- Die Übersetzungen außer Deutsch und Englisch sind neu und noch nicht von Muttersprachlern geprüft – Rückmeldungen willkommen. Einzelne seltene Texte erscheinen dort noch auf Englisch.
- Vorstellungsbilder und Anleitungen gibt es auf Deutsch und Englisch.
- Der verschlüsselte KI-Schlüssel gilt nur für dein Windows-Konto auf diesem PC; nach einem Umzug einfach neu eingeben.

## KI-Text einrichten (Claude)

Der Modus **KI-Text** ist in **Marketing & Kreativ**, **Studium**, **Business**, **Office** und **Alles** verfügbar. Er benötigt einen eigenen Anthropic-API-Schlüssel; die API-Nutzung kann Kosten verursachen.

1. In der [Claude Console](https://console.anthropic.com/) einen API-Schlüssel erstellen.
2. Rechtsklick auf das BarX-Symbol → **KI-Schlüssel (API-Key) eingeben …**, Schlüssel eintragen und **Speichern** wählen. BarX verschlüsselt ihn mit Windows DPAPI für dein Windows-Konto auf diesem PC.
3. Text in einer Anwendung markieren, **KI-Text** öffnen und eine Aktion wie Kürzen, Korrigieren oder Übersetzen wählen.
4. Ergebnis prüfen und **Einfügen**, **Kopieren** oder **Verwerfen** wählen. Nach einem Fensterwechsel vor dem Einfügen das Ziel prüfen.

**Datenschutz:** Markierter Text wird zur Verarbeitung an Anthropic gesendet. Der Schlüssel steht verschlüsselt als `dpapi:…` in `%AppData%\BarX\settings.json`. Vorhandene Klartext-Schlüssel werden beim Start umgewandelt und aus Sicherungen sowie älteren Einstellungskopien entfernt. Einstellungen und Sicherungen nicht weitergeben. Nach einem PC- oder Kontowechsel den Schlüssel erneut eingeben. Ohne Schlüssel bleiben die übrigen 28 Modi verfügbar. Eine KI-Aktion öffnet den Schlüsseldialog; beim Abbrechen wird keine Anfrage an Anthropic gesendet.
