<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/banner-dark.png" />
    <source media="(prefers-color-scheme: light)" srcset="./assets/banner-light.png" />
    <img src="./assets/banner-dark.png" alt="UxPlay for Windows: AirPlay 2 Receiver" width="100%" />
  </picture>
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><strong>Latest Release (v3.0.0)</strong></a> &nbsp;·&nbsp;
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736">UxPlay Receiver ZIP</a> &nbsp;·&nbsp;
  <a href="./README_EN.md">English</a> &nbsp;·&nbsp;
  <a href="./README_AR.md">العربية</a> &nbsp;·&nbsp;
  <a href="./LICENSE.rtf">GPL-3.0</a>
</p>

---

Mirror any iPhone, iPad, or Mac screen + lossless ALAC audio to Windows 10/11 over Wi-Fi, a free, open-source replacement for LonelyScreen. Includes **UxPlay Control v3.0.0**, a bilingual (**English LTR / العربية RTL**) C#/.NET 10 companion center with 1-click presets, Bonjour/Firewall auto-fix, system tray integration, live connection logging, and visual `arguments.txt` configuration.

<p dir="rtl">
بديل مجاني ومفتوح المصدر لـ LonelyScreen. اعكس شاشة وصوت أي جهاز أبل على ويندوز 10/11 عبر الواي فاي بدون إعلانات أو اشتراكات، مع أداة <strong>UxPlay Control v3.0.0</strong> ثنائية اللغة (العربية RTL / الإنجليزية LTR) للإعدادات الجاهزة بضغطة زر، وإصلاح Bonjour والجدار الناري، وأيقونة شريط المهام، وسجل الاتصال المباشر.
</p>

### Highlights in `UxPlay Control v3.0.0`

- **Bilingual UI (`EN` / `عربي`)**: Instant runtime language & `LTR`/`RTL` toggle persisted in `%APPDATA%\UxPlayControl\settings.json`.
- **1-Click Streaming Presets**: *Balanced 1080p*, *4K Cinema (HEVC)*, *Low-Latency Gaming*, *Audio Only (ALAC)*, and *Secure Presentation*.
- **Desktop & Tray Integration**: Native System Tray menu, *Minimize to tray on close*, *Launch at Windows startup* (`HKCU\...\Run`), and Single-Instance window activation.
- **Expanded `arguments.txt` Engine**: Visual controls for `-r R|L`, `-f H|V|I`, `-fps`, `-vs`, `-vsync`, `-avdec`, `-reg`, `-nohold`, `-reset`, and `-pin[xxxx]` with lossless round-trip preservation of `#` comments and custom flags.
- **Live Activity Log Drawer & Update Checker**: Bounded ring-buffer `stdout`/`stderr` capture with live AirPlay connection status and non-blocking GitHub release alerts.

### Quick Start

1. Download [`UxPlay-2.0.0.1736.zip`](https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736) and extract it (e.g. `C:\UxPlay`).
2. Download **`UxPlayControl`** (`v3.0.0`) from the [latest release](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest) and place it beside `uxplay-windows.exe`.
3. Launch `UxPlayControl.exe`, pick a 1-click preset or click **Start**, then open **Control Center → Screen Mirroring** on your Apple device and select your PC.

Full guides & troubleshooting: [English](./README_EN.md) · [العربية](./README_AR.md)

### Build & Test `UxPlayControl` from Source

```powershell
dotnet build UxPlayControl.sln -c Release
dotnet test UxPlayControl.sln -c Release
```

### Credits

- [FDH2/UxPlay](https://github.com/FDH2/UxPlay): AirPlay 2 engine
- [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows): Windows packaging & runtime bundle
