HS-BitLockerContainer 1.2.0
===========================
HubeSoft – MIT-Lizenz – https://hubesoft.de

Verschlüsselte BitLocker-Container auf beliebigen Laufwerken erstellen,
öffnen und schließen.

Ein Container ist eine einzelne Datei (.vhdx) auf einer SSD, einem
USB-Stick oder einem Netzlaufwerk. Verschlüsselt wird nur der Inhalt
dieser Datei, nicht das ganze Laufwerk. Geöffnet erscheint der Container
als eigenes Laufwerk im Explorer.

Voraussetzungen
---------------
- Windows 10 oder 11 (64 Bit).
- Administratorrechte: Das Anhängen von Containern und BitLocker
  benötigen sie. Windows fragt bei jedem Start nach.
- Zum ERSTELLEN verschlüsselter Container: Windows Pro, Enterprise oder
  Education. Windows Home kann keine BitLocker-Container erstellen;
  das Programm zeigt dann einen Hinweis.

Installation
------------
Mit Installationsprogramm (empfohlen):
  HS-BitLockerContainer_Setup.exe starten und dem Assistenten folgen.
  Installiert wird für alle Benutzer nach "Programme" (mit
  Administratorrechten, weil das Programm selbst mit Adminrechten läuft).
  Entfernen über Windows-Einstellungen > Apps.

Hinweis zu Windows SmartScreen:
  Programm und Installationsprogramm sind nicht digital signiert. Beim
  ersten Start kann Windows daher "Der Computer wurde durch Windows
  geschützt" bzw. "Unbekannter Herausgeber" melden. Starten über
  "Weitere Informationen" > "Trotzdem ausführen".

Ohne Installation (portabel):
  ZIP-Datei entpacken und HS-BitLockerContainer.exe per Doppelklick
  starten. Den Ordner am besten an einen Ort legen, an dem nur
  Administratoren schreiben dürfen.

Bedienung
---------
1. "Neuer Container …": Speicherort und Größe wählen, dazu Art
   (dynamisch oder feste Größe), Dateisystem (NTFS oder exFAT) und
   Verschlüsselung (Standard XTS-AES 256 Bit).
2. Zugangscode: erzeugen lassen (empfohlen) oder selbst wählen
   (8 bis 256 Zeichen).
3. Nach dem Erstellen zeigt das Programm den Zugangscode und den
   48-stelligen Wiederherstellungsschlüssel. Kopieren, als Textdatei
   speichern oder drucken und sicher aufbewahren – NICHT im Container
   selbst. Ohne Code und Schlüssel sind die Daten verloren.
4. Der neue Container ist danach als Laufwerk geöffnet.
   "Schließen" sperrt ihn und hängt ihn ab.
5. "Öffnen" hängt einen Container aus der Liste an und fragt nach dem
   Zugangscode oder dem Wiederherstellungsschlüssel.
6. "Vorhandenen hinzufügen …" nimmt eine .vhdx-Datei in die Liste auf;
   sie kann auch auf das Fenster gezogen werden.
7. Laufwerksbuchstabe: Beim Erstellen lässt er sich festlegen
   (Standard "automatisch"). Das Programm merkt ihn sich je Container,
   zeigt ihn in der Spalte "Laufwerk" und verwendet ihn beim Öffnen
   wieder. Ist er belegt, schlägt es den nächsten freien Buchstaben vor.
   Bei geschlossenem Container ändert "Laufwerksbuchstabe …" ihn oder
   stellt ihn auf "automatisch" zurück.

Smartcard (YubiKey)
-------------------
Statt oder zusätzlich zum Zugangscode lässt sich ein Container mit einer
Smartcard und ihrer PIN schützen, z. B. mit einem YubiKey mit
PIV-Funktion. Das nutzt den Zertifikatsschutz von BitLocker selbst; auch
der Explorer kann den Container dann entsperren, sobald die Karte
steckt.

Einrichten (YubiKey, einmalig) mit dem YubiKey Manager (ykman):
  ykman piv keys generate --algorithm RSA2048 9a pub.pem
  ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
Achtung: Das belegt Slot 9A und überschreibt, was dort liegt. Danach den
YubiKey kurz abziehen und wieder einstecken.

Verwenden:
- Neuer Container > Schutz: "Smartcard oder Zugangscode" oder "nur
  Smartcard".
- Geöffneter Container: Extras > Smartcard hinzufügen …, auf Wunsch den
  Zugangscode entfernen.

Gut zu wissen:
- Ein Container ist nur so sicher wie sein schwächster Zugang. Solange
  ein Zugangscode besteht, schützt die Smartcard vor allem gegen
  abgeschaute oder mitgeschnittene Codes, nicht gegen Angriffe auf die
  Datei. Echten Zwei-Faktor-Schutz bietet "nur Smartcard".
- Der Wiederherstellungsschlüssel öffnet immer; ohne Karte ist er der
  einzige Zugang.
- Windows erlaubt für BitLocker standardmäßig keine selbstsignierten
  Zertifikate. Das Programm setzt deshalb auf dem PC die Richtlinie
  SelfSignedCertificates unter HKLM\SOFTWARE\Policies\Microsoft\FVE. Ob
  andere PCs sie zum Entsperren ebenfalls brauchen, ist noch nicht
  geprüft.
- Nach mehreren falschen PINs sperrt sich die Karte; entsperren lässt
  sie sich mit der PUK (ykman piv access unblock-pin).
- Zertifikat erneuern: 30 Tage vor dem Ablauf weist das Programm darauf
  hin. Neues Zertifikat in einem freien Slot (z. B. 9D) erzeugen,
  Container öffnen, Extras > Smartcard hinzufügen mit "alte
  Smartcard-Zertifikate entfernen". Erst danach das alte Zertifikat auf
  der Karte überschreiben. Ob ein abgelaufenes Zertifikat noch
  entsperrt, ist nicht geprüft.

Netzlaufwerke
-------------
Container auf Netzlaufwerken sind möglich. Manche Netzspeicher (z. B.
FRITZ!Box-NAS) unterstützen nur Container mit fester Größe. Während der
Container geöffnet ist, muss die Netzverbindung bestehen bleiben.

Protokoll
---------
Jeder Vorgang (Erstellen, Öffnen, Schließen) wird protokolliert unter
  %LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle
Das Protokoll enthält weder Zugangscode noch Wiederherstellungsschlüssel,
nur die Schlüssel-ID. Menü "Extras" öffnet das letzte Protokoll und den
Ordner. Es werden die letzten 200 Protokolle aufbewahrt.

Hinweise
--------
- Menü "Sprache": "Wie Windows" (Standard) folgt der Anzeigesprache von
  Windows (Deutsch, Englisch, Spanisch oder Französisch, sonst Englisch).
  Der Startparameter /lang:de, /lang:en, /lang:es oder /lang:fr gilt nur
  für diesen Start.
- Menü "Darstellung": "System" (Standard) folgt der Windows-Einstellung für
  den hellen/dunklen App-Modus; alternativ fest "Hell" oder "Dunkel".
  Die Auswahl und die Containerliste werden gespeichert unter
  %APPDATA%\HubeSoft\HS-BitLockerContainer\einstellungen.ini
- Beim Beenden fragt das Programm, ob geöffnete Container geschlossen
  werden sollen.
- Bedienung per Tastatur: Alt zeigt die Tastenkürzel an; Tab wechselt
  zwischen den Feldern.
- Barrierefreiheit: Die Schrift folgt der Windows-Einstellung "Textgröße"
  (mindestens 10 pt), alle Texte erfüllen den Mindestkontrast nach
  WCAG 2.1 AA, Statusmeldungen werden Screenreadern angesagt. Ein
  Windows-Kontrastdesign wird automatisch übernommen.

Lizenz
------
HS-BitLockerContainer ist kostenlos: MIT-Lizenz, Copyright (c) 2026
HubeSoft (siehe LICENSE.txt).

Webseite: https://hubesoft.de

Versionen
---------
1.2.0  Smartcard-Schutz (z. B. YubiKey mit PIN): beim Erstellen
       "Smartcard oder Zugangscode" oder "nur Smartcard", für geöffnete
       Container über Extras > Smartcard hinzufügen (auf Wunsch ohne
       Zugangscode); Hinweis vor dem Ablauf des Zertifikats, Erneuern in
       einem Schritt.
1.1.0  Laufwerksbuchstabe je Container wählbar, gemerkt und in der Liste
       angezeigt; ist er belegt, schlägt das Programm den nächsten
       freien vor. Beim Erstellen erscheint keine Windows-Meldung
       "Datenträger formatieren?" mehr. Beim Öffnen steht der Cursor
       im Dialog "Container entsperren" sofort im Eingabefeld.
1.0.0  Erste reguläre Version, unter Windows 11 Pro getestet. Nach dem
       Entsperren zeigt der Explorer jetzt das Container-Laufwerk;
       Explorer-Fenster auf dem Container verhindern das Schließen
       nicht mehr.
0.9.0  Erste Vorabversion in Deutsch, Englisch, Spanisch und Französisch.
