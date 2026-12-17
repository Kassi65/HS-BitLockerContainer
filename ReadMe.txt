HS-BitLockerContainer 1.2.0
===========================
HubeSoft – MIT License – https://hubesoft.de

Create, open and close encrypted BitLocker containers on any drive.

A container is a single file (.vhdx) on an SSD, a USB stick or a network
drive. Only the contents of this file are encrypted, not the whole drive.
When open, the container appears as a drive of its own in Explorer.

Requirements
------------
- Windows 10 or 11 (64-bit).
- Administrator rights: attaching containers and BitLocker require them.
  Windows asks for confirmation at every start.
- To CREATE encrypted containers: Windows Pro, Enterprise or Education.
  Windows Home cannot create BitLocker containers; the program shows a
  note in that case.

Installation
------------
With the installer (recommended):
  Run HS-BitLockerContainer_Setup.exe and follow the wizard.
  It installs for all users into "Program Files" (with administrator
  rights, because the program itself runs with administrator rights).
  Uninstall via Windows Settings > Apps.

Windows SmartScreen note:
  Program and installer are not digitally signed. On first start Windows
  may therefore report "Windows protected your PC" or "Unknown
  publisher". Start via "More info" > "Run anyway".

Without installation (portable):
  Extract the ZIP file and double-click HS-BitLockerContainer.exe.
  Preferably put the folder in a place where only administrators can
  write.

How to use
----------
1. "New container …": choose location and size, plus type (dynamic or
   fixed size), file system (NTFS or exFAT) and encryption (default
   XTS-AES 256-bit).
2. Access code: let the program generate one (recommended) or choose
   your own (8 to 256 characters).
3. After creating, the program shows the access code and the 48-digit
   recovery key. Copy, save as a text file or print them and keep them
   in a safe place – NOT inside the container itself. Without code and
   key the data is lost.
4. The new container is then open as a drive. "Close" locks and
   detaches it.
5. "Open" attaches a container from the list and asks for the access
   code or the recovery key.
6. "Add existing …" adds a .vhdx file to the list; you can also drag it
   onto the window.
7. Drive letter: you can choose it when creating (default "automatic").
   The program remembers it for each container, shows it in the
   "Drive" column and uses it again when opening. If it is in use, the
   program suggests the next free letter. While a container is closed,
   "Drive letter …" changes it or sets it back to "automatic".

Smart card (YubiKey)
--------------------
Instead of or in addition to the access code, a container can be
protected with a smart card and its PIN, e.g. a YubiKey with the PIV
function. This uses BitLocker’s own certificate protection; Explorer can
then unlock the container too as soon as the card is inserted.

Setup (YubiKey, once) with YubiKey Manager (ykman):
  ykman piv keys generate --algorithm RSA2048 9a pub.pem
  ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
Caution: this uses slot 9A and overwrites whatever is stored there.
Afterwards, unplug the YubiKey briefly and plug it in again.

Use:
- New container > Protection: "smart card or access code" or "smart
  card only".
- Open container: Tools > Change protection … sets, replaces or
  removes the access code and smart card.

Good to know:
- A container is only as secure as its weakest way in. As long as an
  access code exists, the smart card mainly protects against codes that
  are watched or recorded, not against attacks on the file. Real
  two-factor protection requires "smart card only".
- The recovery key always opens the container; without the card it is
  the only way in.
- By default, Windows does not allow self-signed certificates for
  BitLocker. The program therefore sets the policy
  SelfSignedCertificates under HKLM\SOFTWARE\Policies\Microsoft\FVE on
  the PC. Whether other PCs also need it for unlocking has not been
  tested yet.
- After several wrong PINs the card locks itself; it can be unlocked
  with the PUK (ykman piv access unblock-pin).
- Renewing the certificate: the program gives notice 30 days before it
  expires. Create a new certificate in a free slot (e.g. 9D), open the
  container, then Tools > Change protection, smart card "replace".
  Only then overwrite the old certificate on the card.
  Whether an expired certificate still unlocks has not been tested.

Network drives
--------------
Containers on network drives are possible. Some network storage (e.g.
FRITZ!Box NAS) only supports fixed-size containers. While the container
is open, the network connection must remain available.

Log
---
Every operation (create, open, close) is logged in
  %LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle
The log contains neither access code nor recovery key, only the key ID.
The "Tools" menu opens the last log and the folder. The last 200 logs
are kept.

Notes
-----
- "Language" menu: "Like Windows" (default) follows the Windows display
  language (German, English, Spanish or French, otherwise English).
  The start parameter /lang:de, /lang:en, /lang:es or /lang:fr applies
  to this start only.
- "Appearance" menu: "System" (default) follows the Windows light/dark
  app mode; alternatively always "Light" or "Dark".
  The choice and the container list are saved in
  %APPDATA%\HubeSoft\HS-BitLockerContainer\einstellungen.ini
- When you exit, the program asks whether open containers should be
  closed.
- Keyboard use: Alt shows the access keys; Tab moves between fields.
- Accessibility: the font follows the Windows "Text size" setting
  (at least 10 pt), all texts meet the WCAG 2.1 AA minimum contrast,
  status messages are announced to screen readers. A Windows contrast
  theme is applied automatically.

License
-------
HS-BitLockerContainer is free: MIT License, Copyright (c) 2026 HubeSoft
(see LICENSE.txt).

Website: https://hubesoft.de

Versions
--------
1.2.0  Smart card protection (e.g. YubiKey with PIN): when creating,
       "smart card or access code" or "smart card only"; for open
       containers via Tools > Change protection (change or remove the
       access code and smart card); notice before the certificate expires, renewal in one
       step.
1.1.0  Drive letter selectable per container, remembered and shown in
       the list; if it is in use, the program suggests the next free
       one. No more "You need to format the disk" message from Windows
       while creating a container. When opening, the input field of the
       unlock dialog has the focus right away.
1.0.0  First regular version, tested on Windows 11 Pro. After unlocking,
       Explorer now shows the container drive; Explorer windows on
       the container no longer prevent closing it.
0.9.0  First pre-release in German, English, Spanish and French.
