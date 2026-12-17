# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Überblick

HS-BitLockerContainer (Hersteller: HubeSoft, https://hubesoft.de; MIT-Lizenz) – Verschlüsselte BitLocker-Container auf beliebigen Laufwerken erstellen, öffnen und schließen.
Aufbau, Design und Auslieferung folgen dem HubeSoft-Design aus `D:\Claude\HS-CoopDesign` (Richtlinien: `DESIGN.md` dort) wie HS-Backup und HS-HEIC2JPG.

**Stand:** 1.2.0 (Smartcard-Schutz, z. B. YubiKey PIV; Abläufe per `tools\Test-Smartcard.ps1` mit echtem YubiKey geprüft, die Oberfläche bisher nur im Demo-Modus; 1.1.0 Laufwerksbuchstabe je Container; 1.0.0 erste reguläre Version; 0.9.0 war eine Vorabversion), entwickelt unter Windows 11 Home (dort kein BitLocker-Verschlüsseln, HRESULT 0x8031005A). Am 16.12.2026 unter **Windows 11 Pro** geprüft: `tools\Test-Integration.ps1` auf C:, D: und FRITZ!Box-NAS (feste Größe) fehlerfrei inkl. Verschlüsseln, Entsperren mit Code und Wiederherstellungsschlüssel; Oberfläche per UI Automation (Erstellen → Schlüssel → Schließen → falscher/richtiger Code → Schließen).
UI Automation sieht die Knöpfe und Felder nur als „Pane“ (Name = Beschriftung bzw. Inhalt); Felder in automatisierten Tests über die davorliegende Bezeichnung finden. MSAA (`Pruefe-Barrierefreiheit.ps1`) zeigt die richtigen Rollen.

- C# für **.NET Framework 4.8**, `PlatformTarget x64` (echtes 64-Bit-Programm, keine Laufzeit-Installation), SDK-Projektformat, `LangVersion latest`. Version, Hersteller, Copyright und Lizenz stehen nur in `src\Directory.Build.props`.
- `src\HSBitLockerContainer.Core\` – Logik ohne Oberfläche (auch von Tests und `Test-Integration.ps1` geladen):
  - `VirtualDisk.cs` – P/Invoke `virtdisk.dll` (VHDX anlegen mit Fortschritt/Abbruch, anhängen dauerhaft, abhängen, Datenträgernummer). Erstellen und Öffnen hängen mit `NO_DRIVE_LETTER` an: sonst vergibt Windows der rohen Partition kurz einen Buchstaben („Datenträger formatieren?“) bzw. meldet das gesperrte Laufwerk und nimmt dem Entsperren-Dialog den Vordergrund. Den Buchstaben setzt das Programm selbst nach dem Formatieren bzw. Entsperren.
  - `DiskSetup.cs` – WMI `root\Microsoft\Windows\Storage`: GPT, Partition, Formatieren, Laufwerksbuchstabe erst **nach** dem Formatieren (sonst fragt der Explorer „Datenträger formatieren?“). `AssignDriveLetter` nimmt einen Wunschbuchstaben (`AddAccessPath`), Rückfall auf automatische Vergabe.
  - `DriveLetters.cs` – belegte/freie Buchstaben D–Z (inkl. dauerhaft verbundener Netzlaufwerke aus `HKCU\Network`), nächster freier mit Umlauf, Listeneintrag `Pfad*E`.
  - `BitLocker.cs` – WMI `Win32_EncryptableVolume`: Schutz per Kennwort, Smartcard-Zertifikat (`ProtectKeyWithCertificateThumbprint`) + Wiederherstellungsschlüssel, Verschlüsseln (nur belegter Platz), Entsperren (Code, Schlüssel, Smartcard-PIN), Sperren, Schutzelemente lesen (auch gesperrt) und entfernen; Editionserkennung (`EditionID` beginnt mit `Core` = Home).
  - Smartcard: Selbstsignierte Zertifikate lehnt BitLocker ab (0x80310086), bis die nicht dokumentierte Richtlinie `HKLM\SOFTWARE\Policies\Microsoft\FVE\SelfSignedCertificates` = 1 gesetzt ist – das Programm setzt sie beim Hinzufügen. Falsche PIN = 0x80310094 (kostet einen PIN-Versuch). Entsperren sucht das Zertifikat über den Fingerabdruck im Speicher `CurrentUser\My` (Zertifikatsverteilung beim Einstecken); ein neues Zertifikat hat einen neuen Fingerabdruck. Ungeprüft: Entsperren auf anderen PCs ohne die Richtlinie, mit abgelaufenem Zertifikat.
  - `SmartCards.cs` – Smartcard-Zertifikate des Benutzers (Anbieter aus `CERT_KEY_PROV_INFO`, ohne PIN-Abfrage), Ablaufwarnung 30 Tage vorher.
  - `ContainerService.cs` – Abläufe Erstellen/Öffnen/Schließen mit Aufräumen bei Fehler/Abbruch; `PathRules.cs` – Pfad- und Schlüsseldatei-Prüfungen; `Passwords.cs`; `KeyDocument.cs`; `ContainerLog.cs` – Protokolle in `%LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle`, **nie** Code oder Schlüssel, nur Schlüssel-ID.
  - `AppInfo.cs`, `Texte.cs` + `Texte[.de|.es|.fr].resx` – alle Texte (Englisch = Rückfall); `Design\Sprache.cs` ist eingebunden (Link). **Quelle der Texte ist `Texte.txt`** (je Text `@Schlüssel` + Zeilen en/de/es/fr, `¶` = Zeilenumbruch); die .resx erzeugt `tools\Erzeuge-Texte.ps1`, nicht von Hand ändern.
  - FRITZ!Box-NAS (Samba): dynamische VHDX scheitern beim Initialisieren/Formatieren (Code 40004) → Meldung `Fehler_NetzDynamisch`, feste Größe funktioniert.
- `src\HSBitLockerContainer\` – WinForms-Oberfläche `HS-BitLockerContainer.exe`:
  - `app.manifest` verlangt **Administratorrechte** (`requireAdministrator`); im Debug-Build `app.debug.manifest` (`asInvoker`) und die Schalter `/demo`, `/demo:create|key|keycard|unlock|unlockcard|protection|letter`, `/nobitlocker` (nur Debug).
  - `Program.cs` – Start, Adminprüfung.
  - `ExplorerWindows.cs` – schließt vor dem Sperren Explorer-Fenster auf dem Container (sonst blockieren sie das Sperren ohne Erzwingen; das Programm öffnet nach dem Entsperren selbst eines).
  - `MainForm.cs` – komplette Oberfläche im Code (kein Designer), abgeleitet von `ThemedForm`: Menüzeile → `HeaderBanner` → Karte mit Containerliste bzw. `DropZone` → Infokarte → Aktionsleiste. Die vergebenen Tastenkürzel stehen als Kommentar oben in der Datei. Dialoge: `CreateDialog`, `KeyResultDialog`, `UnlockDialog`.
  - `Settings.cs` – `%APPDATA%\HubeSoft\HS-BitLockerContainer\einstellungen.ini` (Zeilen `Schlüssel=Wert`: `Darstellung`, `Sprache`, `Container`, `LetzterOrdner`). `Container=Pfad*E|Pfad2` – `*E` = gemerkter Laufwerksbuchstabe, ohne `*` automatisch.
  - `ProtectionDialog.cs` – Extras › Schutz ändern für geöffnete Container: Zugangscode beibehalten/neu erzeugen/selbst wählen/entfernen, Smartcard hinzufügen/ersetzen/entfernen; mindestens eines bleibt, Wiederherstellungsschlüssel bleibt gleich (`ContainerService.ChangeProtection`, erst Neues eintragen, dann Altes entfernen). Neuer Code → `KeyResultDialog` mit `Changed`. `SmartCardChoices` füllt die Zertifikatsauswahl (auch im `CreateDialog`).
  - `DriveLetterDialog.cs` – Buchstabe eines geschlossenen Containers ändern; `LetterChoices` füllt die Auswahl (auch im `CreateDialog`). Beim Öffnen fragt `MainForm.ChooseOpenLetter` nach, wenn der gemerkte Buchstabe belegt ist (nächster freier, gemerkter bleibt).
  - `Design\` – **gemeinsame Design-Dateien aus HS-CoopDesign** (`Theme.cs`, `UiControls.cs`, `ThemedForm.cs`, `Sprache.cs`, `SprachMenu.cs`, `DesignTexte*`, Namespace `HubeSoft.Design`). Nicht hier ändern, sondern in `D:\Claude\HS-CoopDesign\design\` und per `Design-Abgleich.ps1` übernehmen.
- `tests\HSBitLockerContainer.Tests\` – xUnit (Passwörter, Wiederherstellungsschlüssel, Pfadregeln, Protokoll ohne Geheimnisse). `tools\Test-Integration.ps1` – echte VHDX-Tests, nur als Administrator (`-Ordner`, `-BitLockerVersuchen`). `tools\Test-Smartcard.ps1 -Thumbprint <…> [-Explorer] [-FalschePin]` – Smartcard-Schutz mit echter Karte (Administrator, fragt die PIN ab).
- `installer\HS-BitLockerContainer.iss` – Inno Setup 6, **abweichend von der Vorlage `PrivilegesRequired=admin`** nach Programme (ein immer erhöht laufendes Programm darf nicht in einem vom Benutzer beschreibbaren Ordner liegen), x64, Hinweisseite zu Adminrechten/Edition. Die `AppId`-GUID nach der ersten Veröffentlichung nie ändern.
- `tools\New-AppIcon.ps1` – erzeugt `app.ico` (Vorhängeschloss); `tools\Screenshot.ps1` – Fensteraufnahme per `PrintWindow`; `tools\Pruefe-Barrierefreiheit.ps1` – MSAA-Angaben aller Steuerelemente.

## Bauen

```powershell
.\build.ps1                 # (Tests, falls tests\ vorhanden) + dist\HS-BitLockerContainer\, .zip, _Setup.exe
.\build.ps1 -OhneSetup      # ohne Inno Setup
dotnet build src\HSBitLockerContainer\HSBitLockerContainer.csproj
```

- `build.ps1` bricht ab, wenn eine der vier `ReadMe*.txt` die Version nicht in der Kopfzeile (`HS-BitLockerContainer x.y.z`) **und** in der Versionsliste nennt oder `tools\Pruefe-Sprachen.ps1` fehlende Texte findet.
- Installer testen ohne Spuren: `Setup.exe /VERYSILENT /CURRENTUSER /DIR=<Testordner>`, danach `<Testordner>\unins000.exe /VERYSILENT`.

## Konventionen (HubeSoft-Design)

- **Farben** nur aus der `Palette` (Hell, Dunkel, Windows-Kontrastdesign). `ThemedForm.ApplyTheme()` färbt Steuerelemente nach Typ; Sonderfälle in `OnApplyTheme(Palette)`. Hinweistexte als `HintLabel`, Listen als `ThemedListView`.
- **Maße** nur über `S()` (Pixel für 10 pt bei 96 dpi), Schrift = Systemschrift, mindestens 10 pt; Varianten über `FontOf(+n)`.
- **Barrierefreiheit:** Textfarben erfüllen WCAG 2.1 AA (neue Farben nachrechnen). Jedes Bedienelement hat ein eindeutiges Tastenkürzel. Eine Bezeichnung (`Label` mit `&`) liegt im **selben Container direkt vor** ihrem Eingabefeld (`SettingsRow`). Elemente ohne sprechenden Text brauchen `AccessibleName`. Wichtige Meldungen per `SetStatus(label, text, announce: true)`.
- Höchstens **ein Hauptknopf** (`PrepareButton(b, primary: true)`) je Fenster, rechts unten in der Aktionsleiste.
- Während eines Laufs ist die Bearbeitung gesperrt; Schließen bricht erst ab und schließt danach.
- **Screenshots** für `docs\` nur mit neutralen Demo-Inhalten (keine Benutzernamen, privaten Pfade).
- **Urheber/Lizenz:** Als Urheber wird ausschließlich HubeSoft genannt.
- **Dateikodierung:** `.ps1` und `.iss` als UTF-8 **mit BOM** (Windows PowerShell 5.1, Inno Setup), `ReadMe.txt`/`LICENSE.txt` mit CRLF. Bezeichner und Kommentare sind deutsch; UI-Texte gibt es in de, en, es, fr.
