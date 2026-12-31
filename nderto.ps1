# Nderton KursoriBute.exe me kompajlerin qe vjen me Windows-in. S'shkarkon asgje.
param([string]$Dalja = "$PSScriptRoot\KursoriBute.exe")
$ErrorActionPreference = 'Stop'
$icon = @(if (Test-Path "$PSScriptRoot\ikona.ico") { "/win32icon:$PSScriptRoot\ikona.ico" })
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:x64 /warn:4 `
    "/win32manifest:$PSScriptRoot\app.manifest" $icon "/out:$Dalja" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Accessibility.dll (Get-ChildItem $PSScriptRoot -Filter *.cs).FullName
if ($LASTEXITCODE -ne 0) { throw "Ndertimi deshtoi ($LASTEXITCODE)" }
Get-Item $Dalja | Select-Object FullName, Length
