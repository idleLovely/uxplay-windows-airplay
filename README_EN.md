<p align="center">
  <img src="./assets/banner.svg" alt="UxPlay for Windows — AirPlay 2 Receiver" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><img src="https://img.shields.io/badge/Download-Latest_Release-E11D48?style=for-the-badge&labelColor=09090D" alt="Download Latest Release" /></a>
  <a href="./README.md"><img src="https://img.shields.io/badge/Overview-Main-14141D?style=for-the-badge&labelColor=09090D" alt="Main Overview" /></a>
  <a href="./README_AR.md"><img src="https://img.shields.io/badge/Docs-Arabic-14141D?style=for-the-badge&labelColor=09090D" alt="Arabic Documentation" /></a>
  <a href="./LICENSE.rtf"><img src="https://img.shields.io/badge/License-GPL--3.0-14141D?style=for-the-badge&labelColor=09090D" alt="License GPL-3.0" /></a>
</p>

---

## What is UxPlay for Windows?

[UxPlay](https://github.com/FDH2/UxPlay) is an open-source **AirPlay 2** receiver (GPL-3.0), packaged for Windows by [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows). It turns your Windows PC into a clean, ad-free AirPlay receiver — a free open-source replacement for LonelyScreen.

| Included | Zero Bloat |
| :--- | :--- |
| Real-time iPhone, iPad & Mac screen mirroring | No ads or watermarks |
| Audio streaming including lossless Apple Music (ALAC) | No account or sign-in |
| HLS video streaming (e.g., YouTube) & photo casting | No subscription or telemetry |

---

## Requirements

| Requirement | Details |
| :--- | :--- |
| **OS** | Windows 10 (1809+) or Windows 11 (`x64`) |
| **Bonjour** | **Required** — bundled with [iTunes](https://www.apple.com/itunes/), or install [Bonjour for Windows](https://bonjour.apple.com/download/) standalone |
| **Network** | Apple device and Windows PC on the **same Wi-Fi / LAN** |

---

## Quick Start

1. **[Download the latest release ZIP](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest)** and extract it anywhere (e.g. `C:\UxPlay`).
2. Double-click **`uxplay-windows.exe`** — a tray icon appears in the bottom-right taskbar corner.
3. On your iPhone / iPad / Mac, open **Control Center → Screen Mirroring** and select your PC.

> [!IMPORTANT]
> **First run only:** When Windows Defender Firewall prompts you, click **Allow access** for both **Private** and **Public** networks.

---

## Command-Line Options

```powershell
.\uxplay-windows.exe -n MyPC -nh
```

| Option | Behavior |
| :--- | :--- |
| `-n NAME` | Custom receiver name shown in Apple Screen Mirroring |
| `-nh` | Hide `@hostname` suffix from the displayed name |
| `-fs` | Start in fullscreen mode (D3D11 / D3D12) |
| `-h265` | Enable HEVC / 4K streaming |
| `-pin` | Require a 4-digit PIN before connecting |
| `-s wxh[@r]` | Request a specific resolution & refresh rate (default `1920x1080@60`) |
| `-al x` | Audio latency in seconds (default `0.25`) |

> [!TIP]
> To save permanent options (one flag per line), edit:
> `%APPDATA%\leapbtw\uxplay-windows\arguments.txt`

---

## Troubleshooting

<details>
<summary><strong>PC not showing up in the AirPlay menu? (4 quick fixes)</strong></summary>

#### 1. Check the Bonjour Service (most common)
```powershell
Get-Service 'Bonjour Service'
```
If the status is `Stopped`, open PowerShell **as Administrator** and start it:
```powershell
Start-Service 'Bonjour Service'
```

#### 2. Verify Windows Defender Firewall
Open **Windows Defender Firewall → Allow an app through Windows Defender Firewall** and make sure `uxplay-windows.exe` is checked for both **Private** and **Public**.

#### 3. Switch Network Profile to Private
```powershell
Set-NetConnectionProfile -InterfaceAlias "Wi-Fi" -NetworkCategory Private
```

#### 4. Clean Restart
```powershell
taskkill /F /IM uxplay-windows.exe
.\uxplay-windows.exe
```

</details>

---

## Known Limitations

- **DRM-protected video** (Netflix, Apple TV+, YouTube Premium DRM streams) uses FairPlay Streaming and cannot be mirrored.
- **Fullscreen** requires the `-fs` flag.
- **Default stream** is `1920x1080@60`; pass `-h265` for 4K HEVC.

---

## Credits & License

| Project | Role |
| :--- | :--- |
| [FDH2/UxPlay](https://github.com/FDH2/UxPlay) | Core AirPlay 2 engine |
| [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows) | Windows packaging & system tray integration |

Licensed under **GNU General Public License v3.0 (`GPL-3.0-or-later`)**.
