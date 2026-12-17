#Requires -Version 5.1
<#
  Erzeugt das Programmsymbol (app.ico, 16–256 px, PNG-komprimiert) im HubeSoft-Stil:
  abgerundetes Quadrat mit blauem Verlauf, weißes Vorhängeschloss mit orangefarbenem Schlüsselloch.
  Zusätzlich entsteht dasselbe Motiv als Projekt-Logo (PNG, 512 px, z. B. für SourceForge).
  Beispiel:  .\tools\New-AppIcon.ps1
#>
param(
    [string]$Ziel = (Join-Path $PSScriptRoot '..\src\HSBitLockerContainer\app.ico'),
    [string]$Logo = (Join-Path $PSScriptRoot '..\docs\logo-512.png'),
    [int]$LogoGroesse = 512
)
Add-Type -AssemblyName System.Drawing
$groessen = 16, 24, 32, 48, 64, 128, 256

# HubeSoft-Farben (wie HS-Backup und HS-HEIC2JPG)
$verlaufStart = [System.Drawing.Color]::FromArgb(38, 166, 214)
$verlaufEnde  = [System.Drawing.Color]::FromArgb(25, 82, 170)
$hell         = [System.Drawing.Color]::FromArgb(245, 250, 255)
$akzent       = [System.Drawing.Color]::FromArgb(255, 122, 48)

function New-RundRechteck([float]$x, [float]$y, [float]$b, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $b - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $b - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    $p
}

function New-SymbolPng([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Hintergrund: abgerundetes Quadrat mit Verlauf
    $rand = [Math]::Max(1, $s * 0.04)
    $bg = New-RundRechteck $rand $rand ($s - 2 * $rand) ($s - 2 * $rand) ($s * 0.18)
    $verlauf = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF(0, 0)), (New-Object System.Drawing.PointF($s, $s)), $verlaufStart, $verlaufEnde)
    $g.FillPath($verlauf, $bg)

    # --- Motiv: Vorhängeschloss (Container) mit orangefarbenem Schlüsselloch ---
    $buegelBreite = [float][Math]::Max(1.5, $s * 0.085)
    $stift = New-Object System.Drawing.Pen($hell, $buegelBreite)
    # Bügel als ein Pfad (getrennt gezeichnet entstehen bei großen Größen sichtbare Nähte)
    $buegel = New-Object System.Drawing.Drawing2D.GraphicsPath
    $buegel.AddLine([float]($s * 0.32), [float]($s * 0.47), [float]($s * 0.32), [float]($s * 0.35))
    $buegel.AddArc([float]($s * 0.32), [float]($s * 0.17), [float]($s * 0.36), [float]($s * 0.36), 180, 180)
    $buegel.AddLine([float]($s * 0.68), [float]($s * 0.35), [float]($s * 0.68), [float]($s * 0.47))
    $g.DrawPath($stift, $buegel)
    $koerper = New-RundRechteck ($s * 0.22) ($s * 0.44) ($s * 0.56) ($s * 0.38) ([Math]::Max(1, $s * 0.07))
    $g.FillPath((New-Object System.Drawing.SolidBrush($hell)), $koerper)
    $pinsel = New-Object System.Drawing.SolidBrush($akzent)
    $loch = [float]($s * 0.13)
    $g.FillEllipse($pinsel, [float]($s * 0.5 - $loch / 2), [float]($s * 0.53), $loch, $loch)
    if ($s -ge 24) {
        $g.FillRectangle($pinsel, [float]($s * 0.5 - $s * 0.03), [float]($s * 0.60), [float]($s * 0.06), [float]($s * 0.12))
    }
    # --- Ende Motiv ---

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}

$pngs = foreach ($s in $groessen) { , (New-SymbolPng $s) }

# ICO-Datei zusammensetzen: Header, Verzeichnis, PNG-Daten
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($out)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$groessen.Count)
$offset = 6 + 16 * $groessen.Count
for ($i = 0; $i -lt $groessen.Count; $i++) {
    $s = $groessen[$i]; $daten = $pngs[$i]
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256))   # 256 wird als 0 kodiert
    $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$daten.Length); $w.Write([uint32]$offset)
    $offset += $daten.Length
}
foreach ($daten in $pngs) { $w.Write($daten) }
$w.Flush()
$pfad = [System.IO.Path]::GetFullPath($Ziel)
[System.IO.File]::WriteAllBytes($pfad, $out.ToArray())
Write-Host "Symbol geschrieben: $pfad"

$logoPfad = [System.IO.Path]::GetFullPath($Logo)
[System.IO.File]::WriteAllBytes($logoPfad, (New-SymbolPng $LogoGroesse))
Write-Host "Logo geschrieben: $logoPfad"
