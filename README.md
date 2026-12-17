**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

# HS-BitLockerContainer

Create, open and close encrypted BitLocker containers on any drive – free and open source.

<p>
  <img src="docs/screenshot-en-hell.png" alt="HS-BitLockerContainer in light appearance" width="49%">
  <img src="docs/screenshot-en-dunkel.png" alt="HS-BitLockerContainer in dark appearance" width="49%">
</p>

A container is a single `.vhdx` file on an SSD, a USB stick or a network drive. Only the contents of this file are encrypted with BitLocker, not the whole drive. When open, the container appears as a drive of its own in Explorer.

## Features

- Creates a container in a few steps: location, size, dynamic or fixed size, NTFS or exFAT, encryption XTS-AES 256/128 or AES-CBC 256/128
- Access code generated (recommended) or chosen by you
- Shows the access code and the 48-digit BitLocker recovery key – copy, save as text file or print; warns if you save the key inside the container or on the same drive
- Opens containers with the access code or the recovery key, closes (locks and detaches) them with one click
- Optional smart card or YubiKey with PIN (two-factor protection via BitLocker): “smart card or access code” or “smart card only”; notice before the certificate expires, renewal in one step
- Drive letter per container, chosen by you or automatic; the program remembers it, shows it in the list and suggests the next free letter if it is in use
- Containers on local drives, USB sticks and network drives (with a note on network limitations)
- Log of every operation – without secrets, only the key ID
- User interface and installer in German, English, Spanish and French
- Light and dark appearance (follows Windows by default), Windows contrast themes
- Accessible: WCAG 2.1 AA minimum contrast, font follows the Windows text size, fully keyboard operable, status messages for screen readers
- 64-bit program, no runtime installation required

## Comparison with TrueCrypt and VeraCrypt

HS-BitLockerContainer is quite comparable to TrueCrypt and VeraCrypt. (TrueCrypt has not been developed since 2014; VeraCrypt is its successor.)

The basic idea is almost identical: you create an encrypted container file, open it with a password and then use it like an ordinary drive.

The main difference lies in the technical implementation:

- TrueCrypt/VeraCrypt use their own encryption technology.
- HS-BitLockerContainer uses Microsoft BitLocker and Windows virtual hard disks in VHDX format.

### Feature comparison

| Property | HS-BitLockerContainer | VeraCrypt |
|---|---|---|
| Encrypted container files | ✅ VHDX | ✅ Own container format |
| Mounted as a drive | ✅ Yes | ✅ Yes |
| Password protection | ✅ Yes | ✅ Yes |
| AES-256 encryption | ✅ Yes | ✅ Yes |
| Automatic encryption when writing | ✅ By BitLocker | ✅ Yes |
| Dynamically growing containers | ✅ Yes | ✅ NTFS only |
| USB sticks | ✅ Yes | ✅ Yes |
| Network drives | ✅ Yes ¹ | ✅ Yes ² |
| Windows 10/11 | ✅ Yes | ✅ Version 1809 or later, and 11 |
| Linux/macOS | ❌ No (program is Windows only) | ✅ Yes |
| Windows Home | ❌ Cannot create ³ | ✅ Yes |
| Hidden containers | ❌ No | ✅ Yes |
| Smart card / YubiKey | ✅ PIV certificate with PIN (via BitLocker) | ✅ Key file on the token (PKCS #11) |
| Own encryption driver | ❌ No | ✅ Yes |
| Recovery key | ✅ Yes | ❌ No, volume header backup |
| Open source | Program yes (MIT), BitLocker no | ✅ Yes |
| Administrator rights | At every start | For installation; opening works without afterwards |

¹ Some network storage (e.g. FRITZ!Box NAS) supports fixed-size containers only. A container must not be opened on two PCs at the same time.

² A shared container file may only be mounted read-only by several systems.

³ Opening is intended to work on Windows Home but has not been tested.

As of December 2026, VeraCrypt 1.26.31. Sources: [VeraCrypt documentation](https://veracrypt.io/en/Documentation.html), [Microsoft BitLocker documentation](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/), source code of HS-BitLockerContainer.

### An interesting technical approach

HS-BitLockerContainer does not implement an encryption algorithm of its own. Instead, the program combines:

- virtual hard disks (VHDX)
- the Windows file system NTFS or exFAT
- Microsoft BitLocker
- a graphical user interface to manage it all

Windows does the actual encryption.

So the application does not have to implement the cryptography itself. In return it depends on BitLocker, whose source code is not public.

However, this does not automatically mean that the application is secure. Mistakes during initialisation, password handling or closing a container can be relevant to security too.

### Security compared

In principle, both solutions can provide strong encryption.

**Advantages of HS-BitLockerContainer:**

- Uses the BitLocker encryption included in Windows (XTS-AES or AES-CBC, 128 or 256 bit).
- No additional encryption driver.
- 48-digit recovery key in case the access code is lost.
- Optional smart card or YubiKey with PIN as a second factor, with no software besides Windows.
- Can generate a random access code (20 characters).

**Disadvantages of HS-BitLockerContainer:**

- Creating requires Windows Pro, Enterprise or Education; no Linux or macOS.
- The encryption itself (BitLocker) is not open source.
- No hidden containers and no key files; the file is recognisable as a virtual hard disk.
- Initially only used space is encrypted: even with a fixed size, it can be seen from outside which areas have never been written.
- Access codes you choose yourself are only checked for length (at least 8 characters).
- Young project without an independent security audit; program and setup are not digitally signed.

**Advantages of VeraCrypt:**

- Open-source encryption.
- Several encryption algorithms and configurable key derivation (PBKDF2 or Argon2id).
- Key files and hidden volumes.
- Runs on Windows (including Home), Linux, macOS, FreeBSD and OpenBSD.
- Independently audited (Quarkslab, 2016).

**Disadvantages of VeraCrypt:**

- Needs its own driver, whose installation requires administrator rights.
- No recovery key like BitLocker’s.
- According to the documentation, dynamic containers are considerably slower and less secure.
- More settings and therefore more to learn.
- The audit mentioned is ten years old and covered an older version.

Which solution fits better depends on the use: HS-BitLockerContainer for simple containers on Windows Pro, VeraCrypt if cross-platform use, open-source encryption or hidden volumes matter.

## Requirements

- Windows 10 or 11 (64-bit). The required .NET Framework 4.8 is part of Windows.
- **Administrator rights:** attaching virtual disks and BitLocker require them; Windows asks for confirmation at every start.
- **Creating encrypted containers requires Windows Pro, Enterprise or Education.** Windows Home has no BitLocker for such volumes; the program shows a note there.

## Download and installation

| File | Description |
|---|---|
| `HS-BitLockerContainer_Setup.exe` | Installer (recommended). Installs for all users into *Program Files* (requires administrator rights, because the program itself runs elevated); uninstall via *Settings › Apps*. |
| `HS-BitLockerContainer.zip` | Portable version: extract and run `HS-BitLockerContainer.exe`. Preferably keep the folder where only administrators can write. |

> **SmartScreen note:** Program and setup are not digitally signed. Windows may report “Windows protected your PC” on first start. Choose *More info › Run anyway*.

## Smart card (YubiKey)

Instead of or in addition to the access code, a container can be protected with a smart card and its PIN, e.g. a YubiKey with the PIV function. This uses BitLocker’s own certificate protection; Explorer can then unlock the container too as soon as the card is inserted.

Setup (YubiKey, once) with YubiKey Manager (`ykman`):

```powershell
ykman piv keys generate --algorithm RSA2048 9a pub.pem
ykman piv certificates generate --subject "CN=HS-BitLockerContainer" --valid-days 3650 9a pub.pem
```

Caution: this uses slot 9A and overwrites whatever is stored there. Afterwards, unplug the YubiKey briefly and plug it in again.

Use:

- New container › Protection: “smart card or access code” or “smart card only”.
- Open container: Tools › Change protection … sets, replaces or removes the access code and smart card.

Good to know:

- A container is only as secure as its weakest way in. As long as an access code exists, the smart card mainly protects against codes that are watched or recorded, not against attacks on the file. Real two-factor protection requires “smart card only”.
- The recovery key always opens the container; without the card it is the only way in.
- By default, Windows does not allow self-signed certificates for BitLocker. The program therefore sets the policy `SelfSignedCertificates` under `HKLM\SOFTWARE\Policies\Microsoft\FVE` on the PC. Whether other PCs also need it for unlocking has not been tested yet.
- After several wrong PINs the card locks itself; it can be unlocked with the PUK (`ykman piv access unblock-pin`).
- Renewing the certificate: the program gives notice 30 days before it expires. Create a new certificate in a free slot (e.g. 9D), open the container, then Tools › Change protection, smart card “replace”. Only then overwrite the old certificate on the card. Whether an expired certificate still unlocks has not been tested.

## Network drives

Containers on network drives work, but some network storage (e.g. FRITZ!Box NAS) supports **fixed-size** containers only. The network connection must remain available while the container is open.

## Log

Each operation is logged in `%LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle` (the last 200 are kept). Logs never contain the access code or the recovery key.

## Build it yourself

Required: a current [.NET SDK](https://dotnet.microsoft.com/download) and, for the setup, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                       # Tests, program, ZIP and setup → dist\
dotnet build src\HSBitLockerContainer.Core
.\tools\Test-Integration.ps1      # As administrator: creates, opens and closes test containers
```

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Program files and setup are built from this repository by GitHub Actions ([release.yml](.github/workflows/release.yml)) and signed through SignPath; every signing request is approved manually.

Privacy policy: This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## License

HS-BitLockerContainer is free and licensed under the [MIT License](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
