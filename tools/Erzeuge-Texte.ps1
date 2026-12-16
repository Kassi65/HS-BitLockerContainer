#Requires -Version 5.1
<#
  Erzeugt Texte.resx, Texte.de.resx, Texte.es.resx und Texte.fr.resx aus der Texttabelle
  src\HSBitLockerContainer.Core\Texte.txt. Die Tabelle ist die Quelle – die .resx nicht von Hand ändern.

  Aufbau der Tabelle: je Text ein Block aus fünf Zeilen
    @Schluessel
    englisch
    deutsch
    spanisch
    französisch
  Leerzeilen zwischen Blöcken sind erlaubt, ¶ steht für einen Zeilenumbruch.
  Beispiel:  .\tools\Erzeuge-Texte.ps1      danach  .\tools\Pruefe-Sprachen.ps1
#>
param(
    [string]$Quelle = (Join-Path $PSScriptRoot '..\src\HSBitLockerContainer.Core\Texte.txt'),
    [string]$Ziel = (Join-Path $PSScriptRoot '..\src\HSBitLockerContainer.Core')
)
$ErrorActionPreference = 'Stop'
$umbruch = [string][char]0x00B6   # ¶ – als Zeichencode, damit die Kodierung des Skripts keine Rolle spielt
$zeilen = [IO.File]::ReadAllLines([IO.Path]::GetFullPath($Quelle), [Text.Encoding]::UTF8)
$eintraege = New-Object System.Collections.Generic.List[object]
for ($i = 0; $i -lt $zeilen.Count; $i++) {
    if ($zeilen[$i] -notmatch '^@(\w+)$') { if ($zeilen[$i].Trim()) { throw "Zeile $($i+1) unerwartet: $($zeilen[$i])" }; continue }
    $name = $Matches[1]
    $werte = $zeilen[($i + 1)..($i + 4)]
    if ($werte | Where-Object { -not $_ -or $_.StartsWith('@') }) { throw "Eintrag $name unvollständig" }
    $eintraege.Add([pscustomobject]@{ Name = $name; Werte = $werte })
    $i += 4
}
$doppelt = $eintraege | Group-Object Name | Where-Object Count -gt 1
if ($doppelt) { throw "Doppelt: $($doppelt.Name -join ', ')" }

$kopf = @'
<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
'@
$sprachen = @('', '.de', '.es', '.fr')
for ($s = 0; $s -lt 4; $s++) {
    $sb = New-Object Text.StringBuilder
    [void]$sb.Append($kopf.Replace("`r`n", "`n"))
    [void]$sb.Append("`n")
    foreach ($e in $eintraege) {
        $wert = [Security.SecurityElement]::Escape($e.Werte[$s].Replace($umbruch, "`n"))
        [void]$sb.Append("  <data name=`"$($e.Name)`" xml:space=`"preserve`"><value>$wert</value></data>`n")
    }
    [void]$sb.Append("</root>`n")
    $datei = [IO.Path]::GetFullPath((Join-Path $Ziel "Texte$($sprachen[$s]).resx"))
    [IO.File]::WriteAllText($datei, $sb.ToString().Replace("`n", "`r`n"), (New-Object Text.UTF8Encoding($true)))
}
Write-Host "$($eintraege.Count) Texte in 4 Sprachen geschrieben."
