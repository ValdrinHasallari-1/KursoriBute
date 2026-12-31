# Rikrijon NjohjaTeDhenat.cs nga kursoret qe sjellin Windows-i, shfletuesit, Office dhe WinForms ne kete kompjuter.
# Perdorimi: ndertoni programin, xhironi kete skript, pastaj ndertojeni serish.
# -Kontrollo s'shkruan asgje: vetem tregon se cfare njeh programi tani.
param([string]$Exe = "$PSScriptRoot\..\KursoriBute.exe", [switch]$Kontrollo)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class Files {
  delegate bool Each(IntPtr module, IntPtr type, IntPtr name, IntPtr data);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string file, IntPtr zero, uint flags);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool EnumResourceNamesW(IntPtr module, IntPtr type, Each each, IntPtr data);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImageW(IntPtr module, IntPtr name, uint type, int w, int h, uint flags);
  public static Dictionary<int, IntPtr> Cursors(string file) {
    var found = new Dictionary<int, IntPtr>(); IntPtr module = LoadLibraryEx(file, IntPtr.Zero, 0x22);
    if (module != IntPtr.Zero) EnumResourceNamesW(module, (IntPtr)12, (m, t, n, d) => { if ((long)n < 65536) { IntPtr c = LoadImageW(m, n, 2, 32, 32, 0); if (c != IntPtr.Zero) found[(int)n] = c; } return true; }, IntPtr.Zero);
    return found; }
}
'@
function Newest($pattern) { Get-ChildItem $pattern -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1 -ExpandProperty FullName }
# numrat e djathte jane indekset te Shape.All
$arrow, $hand, $nwse, $nesw, $we, $ns, $all, $cross, $no, $columns, $rows, $grab, $grabbing, $in, $out, $cell = 0, 2, 3, 4, 5, 6, 7, 8, 9, 14, 15, 16, 17, 18, 19, 20
$sources = @(
    @{ Name = 'Windows'; File = Newest "$env:WINDIR\WinSxS\amd64_microsoft.windows.common-controls_6595b64144ccf1df_6.0*\comctl32.dll"; Map = @{ 106 = $columns; 107 = $columns; 135 = $rows; 108 = $hand } }
    @{ Name = 'Explorer'; File = "$env:WINDIR\System32\explorerframe.dll"; Map = @{ 512 = $columns } }
    @{ Name = 'OLE'; File = "$env:WINDIR\System32\ole32.dll"; Map = @{ 1 = $no } }
    @{ Name = 'Edge'; File = Newest "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\*\msedge.dll"; Map = @{ 60761 = $cell; 60762 = $columns; 60764 = $grab; 60766 = $cross; 60765 = $grabbing; 60778 = $rows; 60780 = $in; 60781 = $out } }
    @{ Name = 'Chrome'; File = Newest "$env:ProgramFiles\Google\Chrome\Application\*\chrome.dll"; Map = @{ 50111 = $cell; 50112 = $columns; 50114 = $grab; 50115 = $grabbing; 50127 = $rows; 50129 = $in; 50130 = $out } }
    @{ Name = 'Excel'; File = "$env:ProgramFiles\Microsoft Office\Root\Office16\EXCEL.EXE"; Map = @{ 257 = $cell; 258 = $columns; 260 = $rows; 261 = $columns; 262 = $rows; 263 = $all; 265 = $cross; 266 = $cross; 278 = $cell; 268 = $hand; 270 = $cross; 271 = $no; 276 = $rows; 277 = $columns; 280 = $nwse; 281 = $nesw; 282 = $we; 283 = $ns } }
)
$cursors = @()
foreach ($s in $sources) {
    if (-not $s.File -or -not (Test-Path $s.File)) { "$($s.Name): s'u gjet, u kapercye"; continue }
    foreach ($c in ([Files]::Cursors($s.File)).GetEnumerator()) { $cursors += [pscustomobject]@{ Name = "$($s.Name) $($c.Key)"; Handle = $c.Value; Kind = $s.Map[$c.Key] } }
}
$forms = @{ hand = $hand; hsplit = $rows; vsplit = $columns }
$keep = foreach ($n in [Windows.Forms.Cursors].Assembly.GetManifestResourceNames() -match '\.cur$') {
    $short = $n -replace '^System\.Windows\.Forms\.|\.cur$', ''
    $c = New-Object Windows.Forms.Cursor ([Windows.Forms.Cursors]), "$short.cur"; $c
    $cursors += [pscustomobject]@{ Name = "WinForms $short"; Handle = $c.Handle; Kind = $forms[$short] }
}
$type = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $Exe))).GetType('Recognizer')
if ($Kontrollo) {
    $wrong = 0
    foreach ($c in $cursors) {
        $is = $type.GetMethod('Find').Invoke($null, @([IntPtr]$c.Handle)); $should = if ($null -eq $c.Kind) { -1 } else { $c.Kind }
        if ($is -ne $should) { $wrong++; "  $($c.Name): del $is, pritej $should" }
    }
    "$($cursors.Count) kursore, $wrong jo sic pritej"
    return
}
$lines = $cursors | Where-Object { $null -ne $_.Kind } | ForEach-Object { $type.GetMethod('Describe').Invoke($null, @([IntPtr]$_.Handle, [int]$_.Kind)) } | Sort-Object -Unique
$text = "// I krijuar nga vegla/gjenero-njohjen.ps1: figura, raporti gjeresi/lartesi x 100, sa e mbushur dhe sa e erret eshte cdo pjese.`r`npublic static partial class Recognizer`r`n{`r`n    /// <summary>Metode e jo fushe: radha e fushave mes dy skedareve s'eshte e percaktuar.</summary>`r`n    static string[] Data()`r`n    {`r`n        return new[]`r`n        {`r`n" + (($lines | ForEach-Object { "            `"$_`"" }) -join ",`r`n") + "`r`n        };`r`n    }`r`n}`r`n"
[IO.File]::WriteAllText((Join-Path $PSScriptRoot '..\NjohjaTeDhenat.cs'), $text)
"$(@($lines).Count) shembuj"
