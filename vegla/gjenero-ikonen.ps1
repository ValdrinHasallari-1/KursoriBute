# Rikrijon ikona.ico nga ikona qe vizaton vete programi. Pas kesaj ndertojeni programin serish.
param([string]$Exe = "$PSScriptRoot\..\KursoriBute.exe")
$ErrorActionPreference = 'Stop'
$program = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $Exe)))
$bytes = $program.GetType('Preview').GetMethod('IconFile').Invoke($null, @())
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\ikona.ico'), $bytes)
"ikona.ico: $($bytes.Length) byte"
