#Requires -Version 5.1
#Requires -RunAsAdministrator
<#
  Vorabtest Smartcard-Schutz (BitLocker-Schutzelement „öffentlicher Schlüssel“) mit echter Smartcard/YubiKey.
  Braucht Administratorrechte und ein BitLocker-fähiges Windows (Pro, Enterprise, Education).

  Ablauf: Testcontainer mit Zugangscode erstellen → Zertifikat als Schutzelement hinzufügen → schließen →
  öffnen, Schutzelemente im gesperrten Zustand lesen → mit Smartcard-PIN entsperren → Zugangscode-Schutzelement
  entfernen → schließen → erneut nur mit Smartcard entsperren → aufräumen.

  PIN und Zugangscode werden nie ausgegeben oder in die Ergebnisdatei geschrieben.

  -FalschePin   probiert zusätzlich eine falsche PIN (verbraucht einen PIN-Versuch auf der Karte!)
  -Explorer     lässt den Container am Ende gesperrt angehängt, um das Entsperren im Explorer zu prüfen

  Beispiel:
    powershell -File tools\Test-Smartcard.ps1 -Thumbprint 0123ABCD... -Ergebnis $env:TEMP\smartcard.txt
#>
param(
    [Parameter(Mandatory)] [string]$Thumbprint,
    [string]$Ordner = (Join-Path $env:TEMP 'hsblc_smartcard'),
    [string]$Ergebnis = (Join-Path $env:TEMP 'hsblc_smartcard_ergebnis.txt'),
    [string]$Dll,
    [switch]$FalschePin,
    [switch]$Explorer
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
function Hex([uint32]$rc) { '0x{0:X8}' -f $rc }
# Windows-Text zu einem HRESULT (uint32 → int ohne Überlauf)
function Text([uint32]$rc) { (New-Object ComponentModel.Win32Exception([BitConverter]::ToInt32([BitConverter]::GetBytes($rc), 0))).Message }

# Schutzelement-Typen laut Win32_EncryptableVolume.GetKeyProtectorType
$typen = @{ 0 = 'Unbekannt'; 1 = 'TPM'; 2 = 'Externer Schlüssel'; 3 = 'Wiederherstellungskennwort'; 4 = 'TPM+PIN';
            5 = 'TPM+Startschlüssel'; 6 = 'TPM+PIN+Startschlüssel'; 7 = 'Öffentlicher Schlüssel (Zertifikat)';
            8 = 'Kennwort'; 9 = 'TPM-Zertifikat'; 10 = 'CryptoAPI Next Generation (SID)' }

function BlVolume([string]$DeviceId) {
    Get-CimInstance -Namespace root\CIMV2\Security\MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume |
        Where-Object { $_.DeviceID -eq $DeviceId }
}
function Schutzelemente($vol) {
    $r = Invoke-CimMethod -InputObject $vol -MethodName GetKeyProtectors
    if ($r.ReturnValue -ne 0) { Melde "GetKeyProtectors: $(Hex $r.ReturnValue)" -Fehler; return @() }
    foreach ($id in $r.VolumeKeyProtectorID) {
        $t = (Invoke-CimMethod -InputObject $vol -MethodName GetKeyProtectorType -Arguments @{ VolumeKeyProtectorID = $id }).KeyProtectorType
        [pscustomobject]@{ Id = $id; Typ = [int]$t; Name = $typen[[int]$t] }
    }
}
function MitSmartcard($vol, [string]$Pin) {
    (Invoke-CimMethod -InputObject $vol -MethodName UnlockWithCertificateThumbprint `
        -Arguments @{ CertThumbprint = $Thumbprint; Pin = $Pin }).ReturnValue
}
function Gesperrt($vol) { (Invoke-CimMethod -InputObject $vol -MethodName GetLockStatus).LockStatus -eq 1 }

$pfad = Join-Path $Ordner 'Test-Smartcard.vhdx'
$pinPlain = $null
try {
    $Thumbprint = ($Thumbprint -replace '[^0-9A-Fa-f]', '').ToUpperInvariant()
    if (-not $Dll) { $Dll = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\src\HSBitLockerContainer.Core\bin\Debug\HSBitLockerContainer.Core.dll' }
    Add-Type -Path ([IO.Path]::GetFullPath($Dll))
    [HubeSoft.Design.Sprache]::Setzen('de')
    $bl = [HubeSoft.BitLockerContainer.BitLocker]
    Melde "Windows: $($bl::ProductName) ($($bl::EditionId)), kann verschlüsseln: $($bl::CanEncrypt)"

    # --- 1. Zertifikat untersuchen
    $cert = Get-Item "Cert:\CurrentUser\My\$Thumbprint" -ErrorAction SilentlyContinue
    if (-not $cert) { throw "Zertifikat $Thumbprint nicht in CurrentUser\My (Karte gesteckt? Zertifikatsverteilung läuft?)" }
    Melde "Zertifikat: $($cert.Subject), gültig bis $($cert.NotAfter.ToString('yyyy-MM-dd')), privater Schlüssel: $($cert.HasPrivateKey)"
    Melde "Schlüssel: $($cert.PublicKey.Oid.FriendlyName), Aussteller: $($cert.Issuer)"
    $eku = $cert.Extensions | Where-Object { $_.Oid.Value -eq '2.5.29.37' }
    Melde "EKU: $(if ($eku) { ($eku.EnhancedKeyUsages | ForEach-Object { "$($_.FriendlyName) $($_.Value)" }) -join ', ' } else { '(keine)' })"
    $ku = $cert.Extensions | Where-Object { $_.Oid.Value -eq '2.5.29.15' }
    Melde "Schlüsselverwendung: $(if ($ku) { $ku.KeyUsages } else { '(keine)' })"
    $anbieter = (certutil -user -store My $Thumbprint 2>&1 | Select-String 'Anbieter|Provider' | Select-Object -First 1)
    Melde "Anbieter: $(if ($anbieter) { $anbieter.Line.Trim() } else { '(nicht ermittelt)' })"

    $pinSicher = Read-Host 'Smartcard-PIN' -AsSecureString
    $pinPlain = [Runtime.InteropServices.Marshal]::PtrToStringUni([Runtime.InteropServices.Marshal]::SecureStringToBSTR($pinSicher))

    # --- 2. Container mit Zugangscode erstellen
    New-Item -ItemType Directory -Force $Ordner | Out-Null
    if (Test-Path $pfad) { Remove-Item $pfad -Force }
    $o = New-Object HubeSoft.BitLockerContainer.ContainerOptions
    $o.Path = $pfad; $o.SizeGb = 1; $o.FixedSize = $false
    $o.Passphrase = [HubeSoft.BitLockerContainer.Passwords]::Generate(); $o.PassphraseGenerated = $true
    $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Erstellen), $pfad
    $r = [HubeSoft.BitLockerContainer.ContainerService]::Create($o, $null, [Threading.CancellationToken]::None, $log)
    Melde "Erstellt: Laufwerk $($r.Drive), verschlüsselt: $($r.Encrypted)"
    $vol = Get-CimInstance -Namespace root\CIMV2\Security\MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume |
        Where-Object { $_.DriveLetter -eq $r.Drive }
    $deviceId = $vol.DeviceID
    Set-Content -Path "$($r.Drive)\probe.txt" -Value 'HubeSoft-Smartcard' -Encoding ASCII

    # --- 3. Zertifikat als Schutzelement
    $p = Invoke-CimMethod -InputObject $vol -MethodName ProtectKeyWithCertificateThumbprint `
        -Arguments @{ FriendlyName = 'HS-BitLockerContainer Test'; CertThumbprint = $Thumbprint }
    Pruefe ($p.ReturnValue -eq 0) "ProtectKeyWithCertificateThumbprint: $(Hex $p.ReturnValue)"
    if ($p.ReturnValue -ne 0) {
        Melde "Windows-Text: $(Text $p.ReturnValue)"
        throw 'Zertifikat wird von BitLocker nicht angenommen – weitere Schritte entfallen.'
    }
    Melde "Schutzelemente: $((Schutzelemente $vol | ForEach-Object Name) -join ', ')"

    # --- 4. Schließen und gesperrt öffnen
    $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Schliessen), $pfad
    Pruefe ([HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log) -eq 'Geschlossen') 'geschlossen'
    $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Oeffnen), $pfad
    $state = [HubeSoft.BitLockerContainer.ContainerService]::Attach($pfad, $log)
    Pruefe $state.Locked 'nach dem Anhängen gesperrt'
    $vol = BlVolume $state.Volume.VolumePath
    $liste = @(Schutzelemente $vol)
    Pruefe ($liste.Count -gt 0) "Schutzelemente im gesperrten Zustand lesbar: $(($liste | ForEach-Object Name) -join ', ')"

    # --- 5. Entsperren mit Smartcard
    if ($FalschePin) {
        $rc = MitSmartcard $vol '00000000'
        Pruefe ($rc -ne 0) "falsche PIN abgelehnt: $(Hex $rc) – $(Text $rc)"
    }
    $start = Get-Date
    $rc = MitSmartcard $vol $pinPlain
    Pruefe ($rc -eq 0) "Entsperren mit Smartcard-PIN: $(Hex $rc) in $([int]((Get-Date) - $start).TotalSeconds) s"
    if ($rc -ne 0) {
        Melde "Windows-Text: $(Text $rc)"
        throw 'Entsperren mit Smartcard gescheitert – weitere Schritte entfallen.'
    }
    $drive = [HubeSoft.BitLockerContainer.ContainerService]::Finish($state, $log)
    Pruefe ((Get-Content "$drive\probe.txt" -Raw).Trim() -eq 'HubeSoft-Smartcard') "Inhalt lesbar ($drive)"

    # --- 6. Zugangscode-Schutzelement entfernen
    $vol = BlVolume $deviceId
    foreach ($k in (Schutzelemente $vol | Where-Object Typ -eq 8)) {
        $d = Invoke-CimMethod -InputObject $vol -MethodName DeleteKeyProtector -Arguments @{ VolumeKeyProtectorID = $k.Id }
        Pruefe ($d.ReturnValue -eq 0) "Kennwort-Schutzelement entfernt: $(Hex $d.ReturnValue)"
    }
    Melde "Schutzelemente jetzt: $((Schutzelemente $vol | ForEach-Object Name) -join ', ')"

    # --- 7. Nur mit Smartcard erneut öffnen
    $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Schliessen), $pfad
    Pruefe ([HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log) -eq 'Geschlossen') 'geschlossen'
    $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Oeffnen), $pfad
    $state = [HubeSoft.BitLockerContainer.ContainerService]::Attach($pfad, $log)
    $vol = BlVolume $state.Volume.VolumePath
    $rcCode = (Invoke-CimMethod -InputObject $vol -MethodName UnlockWithPassphrase -Arguments @{ PassPhrase = $o.Passphrase }).ReturnValue
    Pruefe ($rcCode -ne 0) "alter Zugangscode funktioniert nicht mehr: $(Hex $rcCode)"

    if ($Explorer) {
        # neu anhängen, diesmal mit Laufwerksbuchstaben, damit der Explorer das gesperrte Laufwerk anzeigt
        [void][HubeSoft.BitLockerContainer.VirtualDisk]::Detach($pfad)
        $disk = [HubeSoft.BitLockerContainer.VirtualDisk]::Attach($pfad, $false)
        $v = [HubeSoft.BitLockerContainer.DiskSetup]::FindDataVolume($disk)
        Melde "Container gesperrt angehängt als $($v.Drive) – jetzt im Explorer per Doppelklick mit Smartcard entsperren, danach Enter drücken."
        [void](Read-Host 'Enter, wenn der Explorer-Test erledigt ist')
        Pruefe (-not (Gesperrt (BlVolume $v.VolumePath))) 'im Explorer entsperrt'
    } else {
        $rc = MitSmartcard $vol $pinPlain
        Pruefe ($rc -eq 0) "nur mit Smartcard entsperrt: $(Hex $rc)"
    }
    if ($r.RecoveryKey) { Pruefe ($null -ne [HubeSoft.BitLockerContainer.Passwords]::NormalizeRecoveryKey($r.RecoveryKey)) 'Wiederherstellungsschlüssel bleibt als Rückfall vorhanden' }
}
catch {
    Melde "Abbruch: $($_.Exception.Message)" -Fehler
}
finally {
    try {
        if ([HubeSoft.BitLockerContainer.VirtualDisk]::IsAttached($pfad)) {
            $log = New-Object HubeSoft.BitLockerContainer.OperationLog ([HubeSoft.BitLockerContainer.Operation]::Schliessen), $pfad
            [void][HubeSoft.BitLockerContainer.ContainerService]::Close($pfad, $true, $log)
        }
        if (Test-Path $pfad) { Remove-Item $pfad -Force; Melde 'Testcontainer gelöscht' }
    } catch { Melde "Aufräumen: $($_.Exception.Message)" -Fehler }
    $pinPlain = $null
    Melde "Ende: $fehler Fehler."
    [IO.File]::WriteAllLines($Ergebnis, $zeilen, (New-Object Text.UTF8Encoding($true)))
    Write-Host "Ergebnis: $Ergebnis"
}
if ($fehler) { exit 1 }
