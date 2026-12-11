param([string]$ImageDirectory = '')
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath 'out\BarX.exe')) { throw 'Zuerst build.ps1 ausfuehren.' }
foreach ($testSource in Get-ChildItem -LiteralPath tests -Filter '*Tests.cs') {
    $testExe = Join-Path 'out' ($testSource.BaseName + '.exe')
    & (Join-Path $framework 'csc.exe') /nologo /target:exe "/out:$testExe" /r:out\BarX.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll $testSource.FullName
    if ($LASTEXITCODE -ne 0) { throw "Test-Build fehlgeschlagen: $($testSource.Name)" }
    & (Join-Path (Get-Location) $testExe) $ImageDirectory
    if ($LASTEXITCODE -ne 0) { throw "Regressionstest fehlgeschlagen: $($testSource.Name)" }
}
