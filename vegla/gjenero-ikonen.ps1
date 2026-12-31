# Rikrijon ikona.ico nga shigjeta e xhamit qe vizaton vete programi. Pas kesaj ndertojeni programin serish.
param([string]$Exe = "$PSScriptRoot\..\KursoriBute.exe")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
$program = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $Exe)))
$settings = [Activator]::CreateInstance($program.GetType('Settings'))
$sizes = 16, 24, 32, 48, 256
$images = foreach ($size in $sizes) {
    $picture = $program.GetType('Preview').GetMethod('Picture').Invoke($null, @($settings, [int]$size))
    $memory = New-Object IO.MemoryStream
    $picture.Save($memory, [Drawing.Imaging.ImageFormat]::Png)
    , $memory.ToArray()
}
$file = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $file
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $side = [byte]($sizes[$i] % 256)
    $w.Write($side); $w.Write($side); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$at)
    $at += $images[$i].Length
}
foreach ($image in $images) { $w.Write([byte[]]$image) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\ikona.ico'), $file.ToArray())
"ikona.ico: $($file.Length) byte"
