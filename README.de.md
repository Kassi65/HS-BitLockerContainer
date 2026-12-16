[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

# HS-BitLockerContainer

Verschlüsselte BitLocker-Container auf beliebigen Laufwerken erstellen, öffnen und schließen – kostenlos und quelloffen.

<p>
  <img src="docs/screenshot-de-hell.png" alt="HS-BitLockerContainer in heller Darstellung" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="HS-BitLockerContainer in dunkler Darstellung" width="49%">
</p>

Ein Container ist eine einzelne `.vhdx`-Datei auf einer SSD, einem USB-Stick oder einem Netzlaufwerk. Mit BitLocker verschlüsselt wird nur der Inhalt dieser Datei, nicht das ganze Laufwerk. Geöffnet erscheint der Container als eigenes Laufwerk im Explorer.

> **Vorabversion 0.9.0:** Bisher nur unter Windows 11 Home getestet, wo BitLocker-Verschlüsselung nicht verfügbar ist. Erstellen, Anhängen, Formatieren und Schließen von Containern sind getestet; **Verschlüsseln und Entsperren mit BitLocker sind noch ungetestet.** Version 1.0.0 folgt nach dem Test unter Windows Pro. Wichtige Daten bitte zusätzlich sichern.

## Funktionen

- Container in wenigen Schritten erstellen: Speicherort, Größe, dynamisch oder feste Größe, NTFS oder exFAT, Verschlüsselung XTS-AES 256/128 oder AES-CBC 256/128
- Zugangscode wird erzeugt (empfohlen) oder selbst gewählt
- Zeigt Zugangscode und 48-stelligen BitLocker-Wiederherstellungsschlüssel – kopieren, als Textdatei speichern oder drucken; warnt, wenn der Schlüssel im Container oder auf demselben Laufwerk gespeichert werden soll
- Öffnet Container mit Zugangscode oder Wiederherstellungsschlüssel, schließt (sperrt und hängt ab) mit einem Klick
- Container auf lokalen Laufwerken, USB-Sticks und Netzlaufwerken (mit Hinweis auf Einschränkungen im Netz)
- Protokoll jedes Vorgangs – ohne Geheimnisse, nur mit der Schlüssel-ID
- Oberfläche und Installationsprogramm in Deutsch, Englisch, Spanisch und Französisch
- Helle und dunkle Darstellung (folgt standardmäßig Windows), Windows-Kontrastdesigns
- Barrierearm: Mindestkontrast nach WCAG 2.1 AA, Schrift folgt der Windows-Textgröße, vollständig per Tastatur bedienbar, Statusmeldungen für Screenreader
- 64-Bit-Programm, keine Laufzeit-Installation nötig

## Voraussetzungen

- Windows 10 oder 11 (64 Bit). Das benötigte .NET Framework 4.8 ist Teil von Windows.
- **Administratorrechte:** Das Anhängen virtueller Datenträger und BitLocker benötigen sie; Windows fragt bei jedem Start nach.
- **Zum Erstellen verschlüsselter Container ist Windows Pro, Enterprise oder Education nötig.** Windows Home bietet für solche Laufwerke kein BitLocker; das Programm zeigt dort einen Hinweis.

## Download und Installation

| Datei | Beschreibung |
|---|---|
| `HS-BitLockerContainer_Setup.exe` | Installationsprogramm (empfohlen). Installiert für alle Benutzer nach *Programme* (mit Administratorrechten, weil das Programm selbst mit Adminrechten läuft); entfernen über *Einstellungen › Apps*. |
| `HS-BitLockerContainer.zip` | Portable Version: entpacken und `HS-BitLockerContainer.exe` starten. Den Ordner am besten dort ablegen, wo nur Administratoren schreiben dürfen. |

> **Hinweis zu SmartScreen:** Programm und Setup sind nicht digital signiert. Windows meldet beim ersten Start eventuell „Der Computer wurde durch Windows geschützt“. Dann *Weitere Informationen › Trotzdem ausführen* wählen.

## Netzlaufwerke

Container auf Netzlaufwerken funktionieren, manche Netzspeicher (z. B. FRITZ!Box-NAS) unterstützen aber nur Container mit **fester Größe**. Solange der Container geöffnet ist, muss die Netzverbindung bestehen bleiben.

## Protokoll

Jeder Vorgang wird in `%LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle` protokolliert (die letzten 200 bleiben erhalten). Protokolle enthalten nie Zugangscode oder Wiederherstellungsschlüssel.

## Selbst bauen

Benötigt: ein aktuelles [.NET SDK](https://dotnet.microsoft.com/download) und für das Setup [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                       # Tests, Programm, ZIP und Setup → dist\
dotnet build src\HSBitLockerContainer.Core
.\tools\Test-Integration.ps1      # Als Administrator: legt Test-Container an, öffnet und schließt sie
```

## Lizenz

HS-BitLockerContainer ist kostenlos und steht unter der [MIT-Lizenz](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
