# Builds ViewerTick.exe with the C# compiler that comes with Windows. -Tests also builds tests\tests.exe
param([switch]$Tests)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$src = $PSScriptRoot; $root = Split-Path $src; $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
# Icon: the pixel eye
$eye = '..WWWWW..', '.W.....W.', 'W..RRR..W', 'W..RRR..W', 'W..RRR..W', '.W.....W.', '..WWWWW..'
$bmp = New-Object Drawing.Bitmap 256, 256; $g = [Drawing.Graphics]::FromImage($bmp); $g.Clear([Drawing.Color]::FromArgb(12, 13, 16))
$ink = @{ 'W' = New-Object Drawing.SolidBrush ([Drawing.Color]::White); 'R' = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 32, 32)) }
for ($y = 0; $y -lt 7; $y++) { for ($x = 0; $x -lt 9; $x++) { $c = [string]$eye[$y][$x]; if ($c -ne '.') { $g.FillRectangle($ink[$c], 16 + $x * 25, 41 + $y * 25, 24, 24) } } }
New-Item -ItemType Directory -Force "$root\build" | Out-Null; $bmp.Save("$root\build\icon.png")
$m = New-Object IO.MemoryStream; $bmp.Save($m, [Drawing.Imaging.ImageFormat]::Png); $p = $m.ToArray()
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o
foreach ($v in 0, 1, 1) { $w.Write([uint16]$v) }; $w.Write([uint32]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$p.Length); $w.Write([uint32]22); $w.Write($p)
[IO.File]::WriteAllBytes("$root\build\icon.ico", $o.ToArray())
$refs = '/r:System.Net.Http.dll', '/r:System.Web.Extensions.dll', '/r:System.Security.dll'
& "$fw\csc.exe" /nologo /codepage:65001 /optimize /target:winexe "/win32icon:$root\build\icon.ico" "/win32manifest:$src\app.manifest" "/resource:$src\overlay.html,overlay.html" "/resource:$src\shared\look.js,look.js" /r:System.Windows.Forms.dll /r:System.Drawing.dll $refs "/out:$root\ViewerTick.exe" "$src\App.cs" "$src\Core.cs" "$src\Server.cs"
if ($LASTEXITCODE) { throw 'ViewerTick.exe was not built' }
if ($Tests) { & "$fw\csc.exe" /nologo /codepage:65001 $refs "/out:$root\tests\tests.exe" "$root\tests\Tests.cs" "$src\Core.cs"; if ($LASTEXITCODE) { throw 'tests.exe was not built' } }
