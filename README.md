**English** · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md)

# HS-BitLockerContainer

Create, open and close encrypted BitLocker containers on any drive – free and open source.

<p>
  <img src="docs/screenshot-en-hell.png" alt="HS-BitLockerContainer in light appearance" width="49%">
  <img src="docs/screenshot-en-dunkel.png" alt="HS-BitLockerContainer in dark appearance" width="49%">
</p>

A container is a single `.vhdx` file on an SSD, a USB stick or a network drive. Only the contents of this file are encrypted with BitLocker, not the whole drive. When open, the container appears as a drive of its own in Explorer.

> **Pre-release 0.9.0:** So far tested only on Windows 11 Home, where BitLocker encryption is not available. Creating, attaching, formatting and closing containers is tested; **encrypting and unlocking with BitLocker is still untested.** Version 1.0.0 follows after testing on Windows Pro. Please keep an additional backup of important data.

## Features

- Creates a container in a few steps: location, size, dynamic or fixed size, NTFS or exFAT, encryption XTS-AES 256/128 or AES-CBC 256/128
- Access code generated (recommended) or chosen by you
- Shows the access code and the 48-digit BitLocker recovery key – copy, save as text file or print; warns if you save the key inside the container or on the same drive
- Opens containers with the access code or the recovery key, closes (locks and detaches) them with one click
- Containers on local drives, USB sticks and network drives (with a note on network limitations)
- Log of every operation – without secrets, only the key ID
- User interface and installer in German, English, Spanish and French
- Light and dark appearance (follows Windows by default), Windows contrast themes
- Accessible: WCAG 2.1 AA minimum contrast, font follows the Windows text size, fully keyboard operable, status messages for screen readers
- 64-bit program, no runtime installation required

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

## License

HS-BitLockerContainer is free and licensed under the [MIT License](LICENSE.txt) – © 2026 [HubeSoft](https://hubesoft.de).
