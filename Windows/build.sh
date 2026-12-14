#!/usr/bin/env bash
# BarX bauen (Linux/macOS mit Mono-mcs). Ergebnis: out/BarX.exe
# Voraussetzungen:
#   - mono-mcs (Mono C#-Compiler, C# 6)
#   - Referenz-Assemblies von .NET Framework 4.8 aus Windows in ./refs
#     (C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\*.dll
#      oder C:\Windows\Microsoft.NET\Framework64\v4.0.30319\*.dll).
#     Wichtig: NICHT gegen Monos eigene 4.8-API bauen – sonst fehlen unter Windows Methoden
#     (MissingMethodException, z. B. String.TrimEnd()).
#   - Treiberdateien in ./driver (werden eingebettet und vorher per SHA256SUMS geprüft)
set -euo pipefail
cd "$(dirname "$0")"
REFS="${REFS:-refs}"
OUT="${OUT:-out}"

echo "== Treiberdateien prüfen"
for f in DFRDisplayKm.inf DFRDisplayKm.sys dfrdisplaykm.cat; do
  [ -s "driver/$f" ] || { echo "FEHLT: driver/$f – Treiber von https://github.com/Naozumi520/DFRDisplayKm (Release v0.1-alpha-Driver) hier ablegen"; exit 1; }
done
(cd driver && sha256sum -c SHA256SUMS) || { echo "Prüfsumme der Treiberdateien stimmt nicht – Abbruch"; exit 1; }

echo "== Sprachpakete prüfen"
n=$(ls lang/lang.*.txt 2>/dev/null | wc -l); [ "$n" -ge 22 ] || { echo "Sprachpakete fehlen in ./lang ($n von 22)"; exit 1; }
echo "  $n Sprachpakete"

echo "== Referenzen prüfen"
NEED="mscorlib System System.Core System.Management System.Drawing System.Windows.Forms System.Web.Extensions Microsoft.CSharp Accessibility"
for r in $NEED; do [ -f "$REFS/$r.dll" ] || { echo "FEHLT: $REFS/$r.dll (Windows-Referenz-Assemblies, siehe oben)"; exit 1; }; done

mkdir -p "$OUT"
echo "== Kompilieren"
mcs -target:winexe -platform:anycpu -optimize+ -unsafe -nostdlib -noconfig -langversion:6 \
  -lib:"$REFS" -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Management.dll -r:System.Drawing.dll \
  -r:System.Windows.Forms.dll -r:System.Web.Extensions.dll -r:Microsoft.CSharp.dll -r:Accessibility.dll \
  -win32icon:src/BarX.ico \
  -resource:driver/DFRDisplayKm.inf,drv.DFRDisplayKm.inf \
  -resource:driver/DFRDisplayKm.sys,drv.DFRDisplayKm.sys \
  -resource:driver/dfrdisplaykm.cat,drv.dfrdisplaykm.cat \
  $(for f in lang/lang.*.txt; do printf -- '-resource:%s,%s ' "$f" "$(basename "$f")"; done) \
  -out:"$OUT/BarX.exe" $(find src -name '*.cs' | sort)

echo "== Eingebettete Treiber prüfen"
for f in DFRDisplayKm.inf DFRDisplayKm.sys dfrdisplaykm.cat; do
  grep -qa "drv.$f" "$OUT/BarX.exe" || { echo "Ressource drv.$f fehlt in der exe"; exit 1; }
done
# Bytegenauer Vergleich: jede Treiberdatei muss vollständig in der exe stecken
python3 - "$OUT/BarX.exe" <<'PY'
import sys
exe=open(sys.argv[1],'rb').read()
for f in ['DFRDisplayKm.inf','DFRDisplayKm.sys','dfrdisplaykm.cat']:
    d=open('driver/'+f,'rb').read()
    assert d in exe, 'Inhalt von '+f+' nicht in der exe'
print('Treiber vollständig eingebettet')
PY
sha256sum "$OUT/BarX.exe"
echo "Fertig: $OUT/BarX.exe  (Setup = dieselbe Datei, z. B. als BarX-Beta-V4.6-Setup.exe weitergeben)"
