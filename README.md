<p align="center">
  <img src="./assets/banner.svg" alt="UxPlay for Windows — AirPlay 2 Receiver" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><strong>Latest Release</strong></a> &nbsp;·&nbsp;
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736">UxPlay Receiver ZIP</a> &nbsp;·&nbsp;
  <a href="./README_EN.md">English</a> &nbsp;·&nbsp;
  <a href="./README_AR.md">العربية</a> &nbsp;·&nbsp;
  <a href="./LICENSE.rtf">GPL-3.0</a>
</p>

---

Mirror any iPhone, iPad, or Mac screen + audio to Windows 10/11 over Wi-Fi — free, open-source replacement for LonelyScreen. Includes **UxPlay Control**, a minimal C#/.NET companion app for 1-click Bonjour/Firewall fixes and visual `arguments.txt` configuration.

<p dir="rtl">
بديل مجاني ومفتوح المصدر لـ LonelyScreen — اعكس شاشة وصوت أي جهاز أبل على ويندوز 10/11 عبر الواي فاي، بدون إعلانات أو اشتراكات، مع أداة <strong>UxPlay Control</strong> لإصلاح Bonjour والجدار الناري وتعديل الإعدادات بضغطة زر.
</p>

### Quick Start

1. Download [`UxPlay-2.0.0.1736.zip`](https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736) and extract it.
2. *(Optional)* Download **`UxPlayControl`** from the [latest release](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest) and place it beside `uxplay-windows.exe` to auto-fix Bonjour / Firewall / Network and configure 4K, PIN, or custom name visually.
3. Run `uxplay-windows.exe` (or start it from `UxPlayControl`), open **Screen Mirroring** on your Apple device, and select your PC.

Full guides & troubleshooting: [English](./README_EN.md) · [العربية](./README_AR.md)

### Build `UxPlayControl` from Source

```powershell
dotnet test UxPlayControl.sln -c Release
dotnet build UxPlayControl.sln -c Release
```

### Credits

- [FDH2/UxPlay](https://github.com/FDH2/UxPlay) — AirPlay 2 engine
- [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows) — Windows packaging & tray icon
