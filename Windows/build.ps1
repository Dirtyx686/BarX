# BarX unter Windows bauen – ohne Visual Studio, nur mit dem in Windows enthaltenen C#-Compiler (.NET Framework 4.8).
# Aufruf:  powershell -ExecutionPolicy Bypass -File build.ps1
# Ergebnis: out\BarX.exe (enthält den Touch-Bar-Treiber; als BarX-Beta-V4.6-Setup.exe weitergeben)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fw  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe nicht gefunden ($csc) – .NET Framework 4.8 installieren" }

Write-Host '== Treiberdateien prüfen'
$files = 'DFRDisplayKm.inf','DFRDisplayKm.sys','dfrdisplaykm.cat'
$sums = @{}
Get-Content 'driver\SHA256SUMS' | ForEach-Object { $p = $_ -split '\s+'; if ($p.Count -ge 2) { $sums[$p[1]] = $p[0].ToLower() } }
foreach ($f in $files) {
  $p = Join-Path 'driver' $f
  if (-not (Test-Path $p)) { throw "FEHLT: $p – Treiber (DFRDisplayKm, Release v0.1-alpha-Driver) hier ablegen" }
  $h = (Get-FileHash $p -Algorithm SHA256).Hash.ToLower()
  if ($h -ne $sums[$f]) { throw "Prüfsumme falsch: $f ($h)" }
  Write-Host "  $f OK"
}

New-Item -ItemType Directory -Force out | Out-Null
$src = Get-ChildItem src -Recurse -Filter *.cs | Sort-Object FullName | ForEach-Object { $_.FullName }
$refs = 'System.dll','System.Core.dll','System.Management.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','Microsoft.CSharp.dll','Accessibility.dll' | ForEach-Object { "/r:" + (Join-Path $fw $_) }
$res = $files | ForEach-Object { "/resource:driver\$_,drv.$_" }
$langs = Get-ChildItem lang -Filter 'lang.*.txt'
if ($langs.Count -lt 22) { throw "Sprachpakete fehlen in .\lang ($($langs.Count) von 22)" }
$res += $langs | ForEach-Object { "/resource:lang\$($_.Name),$($_.Name)" }
Write-Host '== Kompilieren'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /unsafe /win32icon:src\BarX.ico /out:out\BarX.exe @refs @res @src
if ($LASTEXITCODE -ne 0) { throw "Kompilieren fehlgeschlagen ($LASTEXITCODE)" }

Write-Host '== Eingebettete Treiber prüfen'
$asm = [System.Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path out\BarX.exe)))
foreach ($f in $files) {
  $s = $asm.GetManifestResourceStream("drv.$f"); if (-not $s) { throw "Ressource drv.$f fehlt" }
  $ms = New-Object IO.MemoryStream; $s.CopyTo($ms)
  $sha = [Security.Cryptography.SHA256]::Create(); $h = ($sha.ComputeHash($ms.ToArray()) | ForEach-Object { $_.ToString('x2') }) -join ''
  if ($h -ne $sums[$f]) { throw "Eingebettete Datei $f weicht ab" }
}
Write-Host 'Treiber vollständig eingebettet'
(Get-FileHash out\BarX.exe -Algorithm SHA256).Hash
