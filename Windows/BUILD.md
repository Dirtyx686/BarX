# BarX bauen

Aus diesem lokalen Quellcode entsteht mit einem Befehl wieder der komplette Installer
(eine einzige `BarX.exe`, in der der Touch-Bar-Treiber steckt).

## Ordnerstruktur

```
BarX/
├─ src/            Quellcode (C#, .NET Framework 4.8, keine NuGet-Pakete)
│  ├─ App/ Core/ Modes/
│  └─ BarX.ico
├─ driver/         Touch-Bar-Treiber, wird in die exe eingebettet
│  ├─ DFRDisplayKm.inf / .sys / dfrdisplaykm.cat
│  └─ SHA256SUMS   erwartete Prüfsummen – der Build bricht ab, wenn etwas nicht stimmt
├─ lang/           Sprachpakete lang.xx.txt für 22 Sprachen (Deutsch und Englisch stecken im Code)
├─ tools/          eu/xx.txt (Übersetzungsquellen) + eugen.py (erzeugt lang/ und prüft Platzhalter)
├─ build.ps1       Build unter Windows
└─ build.sh        Build unter Linux/macOS (Mono)
```

Der Treiber stammt aus DFRDisplayKm (MIT-Lizenz, imbushuo; Fork Naozumi520, Release `v0.1-alpha-Driver`).
Fehlen die Dateien in `driver/`, dort ablegen – der Build prüft sie gegen `SHA256SUMS`.

## Windows (empfohlen)

Nichts installieren nötig – der C#-Compiler ist Teil von Windows (.NET Framework 4.8):

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

## Linux / macOS

```
sudo apt install mono-mcs        # oder: brew install mono
./build.sh
```

`build.sh` braucht die **Windows-Referenz-Assemblies** in `refs/` (aus
`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\` kopieren: mscorlib, System, System.Core, System.Management,
System.Drawing, System.Windows.Forms, System.Web.Extensions, Microsoft.CSharp, Accessibility).
Gegen Monos eigene Bibliotheken zu bauen ergibt eine exe, die unter Windows mit
`MissingMethodException` abstürzt.

## Was der Build prüft

1. Alle drei Treiberdateien vorhanden und Prüfsumme korrekt.
2. Alle 22 Sprachpakete in `lang/` vorhanden.
3. Kompilieren mit `/unsafe`, Icon, den Treiberdateien als Ressourcen `drv.<Datei>` und den Sprachpaketen `lang.xx.txt`.
4. Danach: jede Treiberdatei steckt bytegenau in der exe.

Übersetzungen ändern: `tools/eu/xx.txt` bearbeiten (Zeilen `Nummer|Text`, Nummern siehe `tools/eu_keys.json`), dann `python3 tools/eugen.py` – erzeugt `lang/` neu und meldet fehlende Zeilen oder falsche Platzhalter.

## Ergebnis weitergeben

`out/BarX.exe` ist Programm und Setup zugleich. Für Releases umbenennen:
`BarX-Beta-V4.6-Setup.exe`. Läuft eine exe, deren Name „Fotos“ enthält, erzeugt sie die
Vorstellungsbilder statt die App zu starten (`BarX-Fotos-V4.exe` → nur V4-Änderungen, jeweils Deutsch + Englisch im Unterordner EN).

## Display-Ausgabe und Esc-Option prüfen

Nach dem Windows-Build:

```
powershell -NoProfile -ExecutionPolicy Bypass -File tests\run.ps1
```

Prüft die Modellerkennung, 2008/2170-Pixel-Header, RGB-Konvertierung samt rechtem Bildrand, ungültige Puffer, alte und neue Einstellungen, Layout, Touch-Ziele, Modusknopf und F-Tasten. Der Test startet keine Geräteverbindung und schreibt keine Benutzereinstellungen.

## Piano, MIDI und weitere Module prüfen

Piano, Synth und DJ verwenden den gemeinsamen WinMM-MIDI-Anschluss. SMTC wird über die in Windows vorhandenen WinRT-Metadaten angebunden; ein Windows-SDK oder NuGet-Paket ist nicht nötig. `System.Management.dll` aus .NET Framework wird für die Bildschirmhelligkeit benötigt.

`CommunityTests.cs` prüft MIDI-Notenpaare und Kanalzuordnung, Piano-Hit-Tests und Audio-Freigabe, Helligkeitsberichte und Deskriptor-Ablehnung, Seek-Grenzen, alte Einstellungen, Steuerleisten-Touch-Routing und Renderansichten aller 31 Modi. Die Tests starten keine App-Installation, keine MIDI-Ports und keine Helligkeitsänderung. Mit `-ImageDirectory <Pfad>` werden App-Renderansichten mit Beispieldaten gespeichert. Hardware- und DAW-Tests bleiben separat erforderlich.

Der WinMM-Regressionstest spielt mit zwei simulierten Fingern Noten auf der Windows-EXE. Er prüft die MIDI-Bytes, die Auswahl zwischen Ein- und Ausgang sowie die Wiederverbindung nach einem Schreibfehler. Unter Ubuntu mit Mono, WinForms, libgdiplus und einem C-Compiler ausführen:

```bash
bash tests/winmm/run.sh out/BarX.exe
```
