<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/banner-dark.png" />
    <source media="(prefers-color-scheme: light)" srcset="./assets/banner-light.png" />
    <img src="./assets/banner-dark.png" alt="UxPlay for Windows: AirPlay 2 Receiver" width="100%" />
  </picture>
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><strong>Download Latest Release (v3.0.0)</strong></a> &nbsp;·&nbsp;
  <a href="./README.md">Overview</a> &nbsp;·&nbsp;
  <a href="./README_AR.md">العربية</a> &nbsp;·&nbsp;
  <a href="./LICENSE.rtf">GPL-3.0</a>
</p>

---

## What is UxPlay for Windows?

[UxPlay](https://github.com/FDH2/UxPlay) is an open-source **AirPlay 2** receiver (GPL-3.0), packaged for Windows by [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows). Paired with **UxPlay Control v3.0.0**, it turns your Windows 10/11 PC into a fast, ad-free AirPlay receiver, a clean open-source replacement for LonelyScreen.

| Included | Zero Bloat |
| :--- | :--- |
| Real-time iPhone, iPad & Mac screen mirroring (up to 4K60 HEVC) | No ads or watermarks |
| Audio streaming including lossless Apple Music (ALAC) | No account or sign-in |
| HLS video streaming (e.g., YouTube) & photo casting | No subscription or telemetry |

---

## What's New in UxPlay Control `v3.0.0`

- **Clean MVVM Architecture**: Modular `UxPlayControl.Core` + WPF Obsidian Crimson Noir shell backed by 50+ xUnit tests.
- **Full Bilingual UI (English LTR + العربية RTL)**: Instant header toggle switching every label, status detail, tray menu, and `FlowDirection`, persisted in `%APPDATA%\UxPlayControl\settings.json`.
- **1-Click Presets**: Apply tuned profiles without losing your custom receiver name or extra flags:
  - **Balanced 1080p**: `1920x1080@60` everyday mirroring
  - **4K Cinema (HEVC)**: `3840x2160@60` + `-h265`
  - **Low-Latency Gaming**: `1920x1080@60` + `-al 0.1` + `-fs`
  - **Audio Only (ALAC)**: Headless audio (`-vs 0`) + `-nohold` + `-al 0.1`
  - **Secure Presentation**: PIN access (`-pin`) + Fullscreen (`-fs`)
- **System Tray, Minimize to Tray & Windows Startup**: Right-click tray menu (*Open*, *Start / Stop Receiver*, *Restart*, *Presets*, *Exit*), optional *Minimize to tray on close*, *Launch at Windows startup* via `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin required), and Single-Instance enforcement.
- **Live Activity & Connection Log Drawer**: Captures `uxplay-windows.exe` `stdout`/`stderr` in a memory-safe ring buffer with live AirPlay state badges (*Offline*, *Listening*, *Connecting*, *Mirroring*, *Audio Active*) and *Copy / Save / Clear* actions.
- **Non-Blocking Update Checker**: Quietly checks GitHub Releases on startup and displays a subtle header badge when a newer version is published.

---

## Requirements

| Requirement | Details |
| :--- | :--- |
| **OS** | Windows 10 (1809+) or Windows 11 (`x64`) |
| **Bonjour** | **Required**: bundled with [iTunes](https://www.apple.com/itunes/), or install [Bonjour for Windows](https://bonjour.apple.com/download/) standalone |
| **Network** | Apple device and Windows PC on the **same Wi-Fi / LAN** |

---

## Quick Start

1. **[Download `UxPlay-2.0.0.1736.zip`](https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736)** and extract it anywhere (e.g. `C:\UxPlay`).
2. Download **`UxPlayControl-v3.0.0-win-x64.exe`** from the [latest release](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest) into the same folder.
3. Launch **`UxPlayControl`** to verify Bonjour/Firewall/Network health, select a 1-click preset, and click **Start**.
4. On your iPhone / iPad / Mac, open **Control Center → Screen Mirroring** and select your PC.

> [!IMPORTANT]
> **First run only:** When Windows Defender Firewall prompts you, click **Allow access** for both **Private** and **Public** networks (or click **Auto-Fix (Admin)** inside `UxPlay Control`).

---

## Supported Command-Line Options (`arguments.txt`)

```powershell
.\uxplay-windows.exe -n MyPC -nh -s 1920x1080@60
```

| Option | Behavior |
| :--- | :--- |
| `-n NAME` | Custom receiver name shown in Apple Screen Mirroring |
| `-nh` | Hide `@hostname` suffix from the displayed name |
| `-s wxh[@r]` | Request a specific resolution & refresh rate (default `1920x1080@60`) |
| `-fps n` | Maximum streaming framerate (`1` to `240`) |
| `-al x` | Audio latency in seconds (default `0.25`, e.g. `0.1` for low latency) |
| `-h265` | Enable HEVC / 4K streaming |
| `-fs` | Start in fullscreen mode (`D3D11` / `D3D12`) |
| `-pin[xxxx]` | Require a 4-digit PIN (random per session, or fixed `xxxx`) |
| `-reg` | Remember PIN-verified client devices across sessions |
| `-nohold` | Drop active connection automatically when a new client connects |
| `-r R\|L` | Rotate video 90° Right (clockwise) or Left (counter-clockwise) |
| `-f H\|V\|I` | Flip video Horizontal (`H`), Vertical (`V`), or 180° Invert (`I`) |
| `-vs SINK` | Choose GStreamer video sink (`d3d11videosink`, `d3d12videosink`, or `0` for audio-only) |
| `-vsync [x\|no]` | Timestamp A/V sync offset in ms, or `no` to disable frame dropping |
| `-avdec` | Force software H.264 decoding (`avdec_h264`) |
| `-reset n` | Reset connection after `n` seconds of client silence (`0` = never) |

> [!TIP]
> `UxPlay Control` reads and writes `%ProgramData%\uxplay-windows\arguments.txt` (if present) or `%APPDATA%\leapbtw\uxplay-windows\arguments.txt`, preserving `#` comments and any extra custom flags verbatim. Companion preferences are stored in `%APPDATA%\UxPlayControl\settings.json`.

---

## Troubleshooting

<details>
<summary><strong>PC not showing up in the AirPlay menu? (4 quick fixes)</strong></summary>

#### 1. Check the Bonjour Service (most common)
```powershell
Get-Service 'Bonjour Service'
```
If the status is `Stopped`, click **Auto-Fix (Admin)** in `UxPlay Control` or run PowerShell **as Administrator**:
```powershell
Start-Service 'Bonjour Service'
```

#### 2. Verify Windows Defender Firewall
Click **Auto-Fix (Admin)** in `UxPlay Control`, or open **Windows Defender Firewall → Allow an app through Windows Defender Firewall** and ensure `uxplay-windows.exe` is allowed on **Private** and **Public**.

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
| [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows) | Windows packaging & GStreamer runtime bundle |

Licensed under **GNU General Public License v3.0 (`GPL-3.0-or-later`)**.
