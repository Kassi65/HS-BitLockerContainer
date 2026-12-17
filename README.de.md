[English](README.md) · **Deutsch** · [Español](README.es.md) · [Français](README.fr.md)

# HS-BitLockerContainer

Verschlüsselte BitLocker-Container auf beliebigen Laufwerken erstellen, öffnen und schließen – kostenlos und quelloffen.

<p>
  <img src="docs/screenshot-de-hell.png" alt="HS-BitLockerContainer in heller Darstellung" width="49%">
  <img src="docs/screenshot-de-dunkel.png" alt="HS-BitLockerContainer in dunkler Darstellung" width="49%">
</p>

Ein Container ist eine einzelne `.vhdx`-Datei auf einer SSD, einem USB-Stick oder einem Netzlaufwerk. Mit BitLocker verschlüsselt wird nur der Inhalt dieser Datei, nicht das ganze Laufwerk. Geöffnet erscheint der Container als eigenes Laufwerk im Explorer.

## Funktionen

- Container in wenigen Schritten erstellen: Speicherort, Größe, dynamisch oder feste Größe, NTFS oder exFAT, Verschlüsselung XTS-AES 256/128 oder AES-CBC 256/128
- Zugangscode wird erzeugt (empfohlen) oder selbst gewählt
- Zeigt Zugangscode und 48-stelligen BitLocker-Wiederherstellungsschlüssel – kopieren, als Textdatei speichern oder drucken; warnt, wenn der Schlüssel im Container oder auf demselben Laufwerk gespeichert werden soll
- Öffnet Container mit Zugangscode oder Wiederherstellungsschlüssel, schließt (sperrt und hängt ab) mit einem Klick
- Optional Smartcard oder YubiKey mit PIN (Zwei-Faktor-Schutz über BitLocker): „Smartcard oder Zugangscode“ oder „nur Smartcard“; Hinweis vor dem Ablauf des Zertifikats, Erneuern in einem Schritt
- Laufwerksbuchstabe je Container wählbar oder automatisch; das Programm merkt ihn sich, zeigt ihn in der Liste und schlägt den nächsten freien vor, wenn er belegt ist
- Container auf lokalen Laufwerken, USB-Sticks und Netzlaufwerken (mit Hinweis auf Einschränkungen im Netz)
- Protokoll jedes Vorgangs – ohne Geheimnisse, nur mit der Schlüssel-ID
- Oberfläche und Installationsprogramm in Deutsch, Englisch, Spanisch und Französisch
- Helle und dunkle Darstellung (folgt standardmäßig Windows), Windows-Kontrastdesigns
- Barrierearm: Mindestkontrast nach WCAG 2.1 AA, Schrift folgt der Windows-Textgröße, vollständig per Tastatur bedienbar, Statusmeldungen für Screenreader
- 64-Bit-Programm, keine Laufzeit-Installation nötig

## Vergleich mit TrueCrypt und VeraCrypt

HS-BitLockerContainer ist durchaus mit TrueCrypt und VeraCrypt vergleichbar. (TrueCrypt wird seit 2014 nicht mehr weiterentwickelt, VeraCrypt ist sein Nachfolger.)

Die Grundidee ist nahezu identisch: Du erstellst eine verschlüsselte Containerdatei, öffnest sie mit einem Passwort und verwendest sie anschließend wie ein normales Laufwerk.

Der wesentliche Unterschied liegt in der technischen Umsetzung:

- TrueCrypt/VeraCrypt verwenden eine eigene Verschlüsselungstechnologie.
- HS-BitLockerContainer verwendet Microsoft BitLocker und virtuelle Windows-Festplatten im VHDX-Format.

### Funktionsvergleich

| Eigenschaft | HS-BitLockerContainer | VeraCrypt |
|---|---|---|
| Verschlüsselte Containerdateien | ✅ VHDX | ✅ Eigene Container |
| Einbindung als Laufwerk | ✅ Ja | ✅ Ja |
| Passwortschutz | ✅ Ja | ✅ Ja |
| AES-256-Verschlüsselung | ✅ Ja | ✅ Ja |
| Automatische Verschlüsselung beim Schreiben | ✅ Durch BitLocker | ✅ Ja |
| Dynamisch wachsende Container | ✅ Ja | ✅ Nur auf NTFS |
| USB-Sticks | ✅ Ja | ✅ Ja |
| Netzwerklaufwerke | ✅ Ja ¹ | ✅ Ja ² |
| Windows 10/11 | ✅ Ja | ✅ Ab Version 1809 bzw. 11 |
| Linux/macOS | ❌ Nein (Programm nur für Windows) | ✅ Ja |
| Windows Home | ❌ Erstellen nicht möglich ³ | ✅ Ja |
| Versteckte Container | ❌ Nein | ✅ Ja |
| Smartcard / YubiKey | ✅ PIV-Zertifikat mit PIN (über BitLocker) | ✅ Schlüsseldatei auf dem Token (PKCS #11) |
| Eigene Verschlüsselungstreiber | ❌ Nein | ✅ Ja |
| Wiederherstellungsschlüssel | ✅ Ja | ❌ Nein, Sicherung des Volume-Headers |
| Open Source | Programm ja (MIT), BitLocker nein | ✅ Ja |
| Administratorrechte | Bei jedem Start | Zur Installation; Öffnen danach auch ohne |

¹ Manche Netzspeicher (z. B. FRITZ!Box-NAS) unterstützen nur Container mit fester Größe. Ein Container darf nicht auf zwei PCs gleichzeitig geöffnet werden.

² Eine gemeinsam genutzte Containerdatei darf von mehreren Systemen nur schreibgeschützt eingebunden werden.

³ Das Öffnen ist unter Windows Home vorgesehen, aber nicht getestet.

Stand Dezember 2026, VeraCrypt 1.26.31. Quellen: [VeraCrypt-Dokumentation](https://veracrypt.io/en/Documentation.html), [BitLocker-Dokumentation von Microsoft](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/), Quelltext von HS-BitLockerContainer.

### Interessanter technischer Ansatz

HS-BitLockerContainer implementiert keinen eigenen Verschlüsselungsalgorithmus. Stattdessen kombiniert das Programm:

- virtuelle Festplatten (VHDX)
- das Windows-Dateisystem NTFS oder exFAT
- Microsoft BitLocker
- eine grafische Benutzeroberfläche zur Verwaltung

Die eigentliche Verschlüsselung übernimmt Windows.

Die Anwendung muss die Kryptografie dadurch nicht selbst implementieren. Dafür hängt sie von BitLocker ab, dessen Quelltext nicht offenliegt.

Allerdings bedeutet das nicht automatisch, dass die Anwendung sicher ist. Fehler bei der Initialisierung, Passwortverwaltung oder beim Schließen eines Containers können ebenfalls sicherheitsrelevant sein.

### Sicherheit im Vergleich

Beide Lösungen können grundsätzlich eine starke Verschlüsselung bieten.

**Vorteile von HS-BitLockerContainer:**

- Nutzt die in Windows enthaltene BitLocker-Verschlüsselung (XTS-AES oder AES-CBC, 128 oder 256 Bit).
- Kein zusätzlicher Verschlüsselungstreiber.
- 48-stelliger Wiederherstellungsschlüssel, falls der Zugangscode verloren geht.
- Optional Smartcard oder YubiKey mit PIN als zweiter Faktor, ohne zusätzliche Software außer Windows.
- Erzeugt auf Wunsch einen zufälligen Zugangscode (20 Zeichen).

**Nachteile von HS-BitLockerContainer:**

- Erstellen nur mit Windows Pro, Enterprise oder Education; nicht für Linux und macOS.
- Die Verschlüsselung selbst (BitLocker) ist nicht quelloffen.
- Keine versteckten Container und keine Schlüsseldateien; die Datei ist als virtuelle Festplatte erkennbar.
- Anfangs wird nur der belegte Speicher verschlüsselt: Auch bei fester Größe lässt sich von außen erkennen, welche Bereiche noch nie beschrieben wurden.
- Selbst gewählte Zugangscodes werden nur auf die Länge (mindestens 8 Zeichen) geprüft.
- Junges Projekt ohne unabhängige Sicherheitsprüfung; Programm und Setup sind nicht digital signiert.

**Vorteile von VeraCrypt:**

- Quelloffene Verschlüsselung.
- Mehrere Verschlüsselungsalgorithmen und einstellbare Schlüsselableitung (PBKDF2 oder Argon2id).
- Schlüsseldateien und versteckte Volumes.
- Läuft unter Windows (auch Home), Linux, macOS, FreeBSD und OpenBSD.
- Unabhängig geprüft (Quarkslab, 2016).

**Nachteile von VeraCrypt:**

- Benötigt einen eigenen Treiber, dessen Installation Administratorrechte verlangt.
- Kein Wiederherstellungsschlüssel wie bei BitLocker.
- Dynamische Container sind laut Dokumentation deutlich langsamer und weniger sicher.
- Mehr Einstellmöglichkeiten und damit mehr Einarbeitung.
- Die genannte Sicherheitsprüfung ist zehn Jahre alt und betraf eine ältere Version.

Welche Lösung besser passt, hängt vom Einsatz ab: HS-BitLockerContainer für einfache Container unter Windows Pro, VeraCrypt, wenn Plattformunabhängigkeit, quelloffene Verschlüsselung oder versteckte Volumes wichtig sind.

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

## Smartcard (YubiKey)

Statt oder zusätzlich zum Zugangscode lässt sich ein Container mit einer Smartcard und ihrer PIN schützen, z. B. mit einem YubiKey mit PIV-Funktion. Das nutzt den Zertifikatsschutz von BitLocker selbst; auch der Explorer kann den Container dann entsperren, sobald die Karte steckt.

Einrichten (YubiKey, einmalig) mit dem YubiKey Manager (`ykman`):

```powershell
ykman piv keys generate --algorithm RSA2048 9a pub.pem
ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
```

Achtung: Das belegt Slot 9A und überschreibt, was dort liegt. Danach den YubiKey kurz abziehen und wieder einstecken.

Verwenden:

- Neuer Container › Schutz: „Smartcard oder Zugangscode“ oder „nur Smartcard“.
- Geöffneter Container: Extras › Schutz ändern … setzt, ersetzt oder entfernt Zugangscode und Smartcard.

Gut zu wissen:

- Ein Container ist nur so sicher wie sein schwächster Zugang. Solange ein Zugangscode besteht, schützt die Smartcard vor allem gegen abgeschaute oder mitgeschnittene Codes, nicht gegen Angriffe auf die Datei. Echten Zwei-Faktor-Schutz bietet „nur Smartcard“.
- Der Wiederherstellungsschlüssel öffnet immer; ohne Karte ist er der einzige Zugang.
- Windows erlaubt für BitLocker standardmäßig keine selbstsignierten Zertifikate. Das Programm setzt deshalb auf dem PC die Richtlinie `SelfSignedCertificates` unter `HKLM\SOFTWARE\Policies\Microsoft\FVE`. Ob andere PCs sie zum Entsperren ebenfalls brauchen, ist noch nicht geprüft.
- Nach mehreren falschen PINs sperrt sich die Karte; entsperren lässt sie sich mit der PUK (`ykman piv access unblock-pin`).
- Zertifikat erneuern: 30 Tage vor dem Ablauf weist das Programm darauf hin. Neues Zertifikat in einem freien Slot (z. B. 9D) erzeugen, Container öffnen, Extras › Schutz ändern, Smartcard „ersetzen“. Erst danach das alte Zertifikat auf der Karte überschreiben. Ob ein abgelaufenes Zertifikat noch entsperrt, ist nicht geprüft.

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

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Programmdateien und Setup werden von GitHub Actions aus diesem Repository gebaut ([release.yml](.github/workflows/release.yml)) und über SignPath signiert; jede Signierung wird von Hand freigegeben.

Datenschutz: Das Programm überträgt keine Daten an andere Systeme im Netzwerk, außer der Benutzer oder die Person, die es installiert oder bedient, verlangt das ausdrücklich. (Original: „This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.“)

## Lizenz

HS-BitLockerContainer ist kostenlos und steht unter der [MIT-Lizenz](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
