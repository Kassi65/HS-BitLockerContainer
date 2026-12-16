#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
  Integrationstest mit echten virtuellen Festplatten (braucht Administratorrechte, Windows PowerShell 5.1):
  Erstellen (dynamisch/NTFS und fest/exFAT), Datei schreiben, Schließen, Öffnen (falscher und richtiger Code,
  Wiederherstellungsschlüssel), Schließen, Abbruch beim Anlegen, Aufräumen.
  Unter Windows Home wird BitLocker übersprungen (dort kann Windows nicht selbst verschlüsseln);
  -BitLockerVersuchen probiert es trotzdem und zeigt die Fehlermeldung.

  Beispiele:
    powershell -File tools\Test-Integration.ps1
    powershell -File tools\Test-Integration.ps1 -Ordner \\nas\freigabe\test -Ergebnis C:\Temp\test.txt
#>
param(
    [string]$Ordner = (Join-Path $env:TEMP 'hsblc_integration'),
    [string]$Ergebnis,
    [string]$Dll = (Join-Path $PSScriptRoot '..\src\HSBitLockerContainer.Core\bin\Debug\HSBitLockerContainer.Core.dll'),
    [switch]$BitLockerVersuchen
)
$ErrorActionPreference = 'Stop'
$zeilen = New-Object System.Collections.Generic.List[string]
$fehler = 0
function Melde([string]$Text, [switch]$Fehler) {
    if ($Fehler) { $script:fehler++; $Text = "FEHLER: $Text" }
    $zeile = "$(Get-Date -Format 'HH:mm:ss')  $Text"
    $script:zeilen.Add($zeile)
    Write-Host $zeile -ForegroundColor $(if ($Fehler) { 'Red' } else { 'Gray' })
}
function Pruefe([bool]$Bedingung, [string]$Text) { if ($Bedingung) { Melde "ok   $Text" } else { Melde $Text -Fehler } }

try {
    Add-Type -Path ([IO.Path]::GetFullPath($Dll))
    [HubeSoft.Design.Sprache]::Setzen('de')
    New-Item -ItemType Directory -Force $Ordner | Out-Null
    $edition = [HubeSoft.BitLockerContainer.BitLocker]::EditionId
    $kann = [HubeSoft.BitLockerContainer.BitLocker]::CanEncrypt
    Melde "Windows: $([HubeSoft.BitLockerContainer.BitLocker]::ProductName) ($edition), BitLocker-WMI erreichbar: $([HubeSoft.BitLockerContainer.BitLocker]::IsAvailable()), kann verschlüsseln: $kann"
    $mitBitLocker = $kann -or $BitLockerVersuchen
    $none = [Threading.CancellationToken]::None

    $faelle = @(
        @{ Name = 'Dynamisch-NTFS'; Fest = $false; Fs = 'Ntfs'; Gb = 2 },
        @{ Name = 'Fest-exFAT';     Fest = $true;  Fs = 'ExFat'; Gb = 1 }
    )
    foreach ($fall in $faelle) {
        $pfad = Join-Path $Ordner "Test-$($fall.Name).vhdx"
        if (Test-Path $pfad) { Remove-Item $pfad -Force }
        Melde "--- $($fall.Name): $pfad"
        $o = New-Object HubeSoft.BitLockerContainer.ContainerOptions
        $o.Path = $pfad; $o.SizeGb = $fall.Gb; $o.FixedSize = $fall.Fest
        $o.FileSystem = [HubeSoft.BitLockerContainer.ContainerFileSystem]$fall.Fs
        $o.Passphrase = [HubeSoft.BitLockerContainer.Passwords]::Generate(); $o.PassphraseGenerated = $true
        $o.SkipEncryption = -not $mitBitLocker

        $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Erstellen), $pfad
        $start = Get-Date
        try {
            $r = [HubeSoft.BitLockerContainer.ContainerService]::Create($o, $null, $none, $log)
        }
        catch {
            Melde "Erstellen: $($_.Exception.InnerException.Message)" -Fehler
            Melde "Protokoll: $([HubeSoft.BitLockerContainer.ContainerLog]::Write($log))"
            Pruefe (-not (Test-Path $pfad)) 'angefangene Datei nach Fehler entfernt'
            continue
        }
        Melde "Erstellt in $([int]((Get-Date) - $start).TotalSeconds) s, Laufwerk $($r.Drive), verschlüsselt: $($r.Encrypted), Schlüsselkennung: $($r.RecoveryKeyId)"
        $logDatei = [HubeSoft.BitLockerContainer.ContainerLog]::Write($log)
        $logText = Get-Content $logDatei -Raw
        Pruefe (-not $logText.Contains($o.Passphrase)) 'Protokoll enthält den Zugangscode nicht'
        if ($r.RecoveryKey) { Pruefe (-not $logText.Contains($r.RecoveryKey)) 'Protokoll enthält den Wiederherstellungsschlüssel nicht' }
        if ($r.RecoveryKey) { Pruefe ($null -ne [HubeSoft.BitLockerContainer.Passwords]::NormalizeRecoveryKey($r.RecoveryKey)) 'Wiederherstellungsschlüssel hat gültiges Format' }

        $vol = Get-Volume -DriveLetter $r.Drive.TrimEnd(':')
        Pruefe ($vol.FileSystemType -eq $o.FileSystemName -or $vol.FileSystem -eq $o.FileSystemName) "Dateisystem $($o.FileSystemName) (gefunden: $($vol.FileSystemType))"
        Set-Content -Path "$($r.Drive)\probe.txt" -Value 'HubeSoft-Test' -Encoding ASCII
        $st = [HubeSoft.BitLockerContainer.ContainerService]::GetStatus($pfad)
        Pruefe ($st.State -eq 'Geoeffnet' -and $st.Drive -eq $r.Drive) "Zustand nach Erstellen: $($st.State) $($st.Drive)"
        if ($fall.Fest) { Pruefe ((Get-Item $pfad).Length -ge 1GB) "feste Größe belegt den Platz ($((Get-Item $pfad).Length) Bytes)" }

        $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Schliessen), $pfad
        $c = [HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $false, $log)
        Pruefe ($c -eq 'Geschlossen') "Schließen: $c"
        $st = [HubeSoft.BitLockerContainer.ContainerService]::GetStatus($pfad)
        Pruefe ($st.State -eq 'Geschlossen') "Zustand nach Schließen: $($st.State)"

        $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Oeffnen), $pfad
        $state = [HubeSoft.BitLockerContainer.ContainerService]::Attach($pfad, $log)
        Melde "Angehängt: geschützt=$($state.Protected), gesperrt=$($state.Locked)"
        if ($r.Encrypted) {
            Pruefe $state.Locked 'nach dem Öffnen gesperrt'
            Pruefe (-not [HubeSoft.BitLockerContainer.ContainerService]::Unlock($state, 'falscher-Code-123', $false, $log)) 'falscher Code wird abgelehnt'
            if ($fall.Fest) {
                Pruefe ([HubeSoft.BitLockerContainer.ContainerService]::Unlock($state, $r.RecoveryKey, $true, $log)) 'Wiederherstellungsschlüssel entsperrt'
            } else {
                Pruefe ([HubeSoft.BitLockerContainer.ContainerService]::Unlock($state, $o.Passphrase, $false, $log)) 'Zugangscode entsperrt'
            }
        }
        $drive = [HubeSoft.BitLockerContainer.ContainerService]::Finish($state, $log)
        Pruefe ((Get-Content "$drive\probe.txt" -Raw).Trim() -eq 'HubeSoft-Test') "Inhalt nach erneutem Öffnen vorhanden ($drive)"
        [void][HubeSoft.BitLockerContainer.ContainerLog]::Write($log)

        $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Schliessen), $pfad
        # Datei offen halten: ohne Erzwingen darf ein BitLocker-Container nicht geschlossen werden
        $offen = [IO.File]::Open("$drive\probe.txt", 'Open', 'Read', 'Read')
        try {
            $c = [HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $false, $log)
            if ($r.Encrypted) { Pruefe ($c -eq 'InBenutzung') "Schließen mit offener Datei ohne Erzwingen: $c" } else { Melde "Schließen mit offener Datei (ohne BitLocker): $c" }
            if ($c -eq 'InBenutzung') { $c = [HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log) }
        }
        finally { $offen.Dispose() }
        if ([HubeSoft.BitLockerContainer.VirtualDisk]::IsAttached($pfad)) { $c = [HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log) }
        Pruefe (-not [HubeSoft.BitLockerContainer.VirtualDisk]::IsAttached($pfad)) "am Ende abgehängt ($c)"
        Remove-Item $pfad -Force
    }

    # Abbruch beim Anlegen einer großen Datei fester Größe
    $pfad = Join-Path $Ordner 'Test-Abbruch.vhdx'
    $frei = [HubeSoft.BitLockerContainer.PathRules]::FreeBytes($Ordner)
    if ($frei -gt 40GB) {
        Melde "--- Abbruch: $pfad"
        $o = New-Object HubeSoft.BitLockerContainer.ContainerOptions
        $o.Path = $pfad; $o.SizeGb = 30; $o.FixedSize = $true; $o.Passphrase = 'abbruch-test-123'; $o.SkipEncryption = $true
        $cts = New-Object Threading.CancellationTokenSource 1500
        $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Erstellen), $pfad
        try {
            [void][HubeSoft.BitLockerContainer.ContainerService]::Create($o, $null, $cts.Token, $log)
            Melde 'Anlegen war schneller als der Abbruch (kein Fehler)'
            [void][HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log); Remove-Item $pfad -Force
        }
        catch {
            Pruefe ($_.Exception.InnerException -is [OperationCanceledException]) "Abbruch gemeldet: $($_.Exception.InnerException.GetType().Name)"
        }
        Pruefe (-not (Test-Path $pfad)) 'abgebrochene Datei entfernt'
        Melde "Protokoll: $([HubeSoft.BitLockerContainer.ContainerLog]::Write($log))"
    }
    else { Melde 'Abbruchtest übersprungen (weniger als 40 GB frei)' }
}
catch {
    Melde "Unerwartet: $($_.Exception.ToString())" -Fehler
}
finally {
    Melde "Ende: $fehler Fehler."
    if ($Ergebnis) { [IO.File]::WriteAllLines($Ergebnis, $zeilen, (New-Object Text.UTF8Encoding($true))) }
}
if ($fehler) { exit 1 }
