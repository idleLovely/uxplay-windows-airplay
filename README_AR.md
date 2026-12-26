<p align="center">
  <img src="./assets/banner.svg" alt="UxPlay for Windows — مستقبل AirPlay 2 لويندوز" width="100%" />
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><img src="https://img.shields.io/badge/Download-Latest_Release-E11D48?style=for-the-badge&labelColor=09090D" alt="تحميل آخر إصدار" /></a>
  <a href="./README.md"><img src="https://img.shields.io/badge/Overview-Main-14141D?style=for-the-badge&labelColor=09090D" alt="الصفحة الرئيسية" /></a>
  <a href="./README_EN.md"><img src="https://img.shields.io/badge/Docs-English-14141D?style=for-the-badge&labelColor=09090D" alt="English Documentation" /></a>
  <a href="./LICENSE.rtf"><img src="https://img.shields.io/badge/License-GPL--3.0-14141D?style=for-the-badge&labelColor=09090D" alt="رخصة GPL-3.0" /></a>
</p>

---

<div dir="rtl">

## وش هذا البرنامج؟

[UxPlay](https://github.com/FDH2/UxPlay) هو مستقبل **AirPlay 2** مفتوح المصدر برخصة GPL-3.0، جهّزه للويندوز فريق [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows). يحوّل جهازك إلى مستقبل Apple TV — بديل مجاني تماماً لـ LonelyScreen.

- يعكس شاشة الآيفون، الآيباد، أو الماك على ويندوز لحظة بلحظة عبر الواي فاي.
- يبث الصوت بما فيه Apple Music بصيغة ALAC بدون ضغط.
- يبث الفيديو من يوتيوب عبر HLS ويعرض الصور.
- **بدون** إعلانات، بدون حساب، بدون اشتراك، وبدون تتبّع.

---

## المتطلبات

| المتطلب | التفاصيل |
| :--- | :--- |
| **نظام التشغيل** | Windows 10 (1809+) أو Windows 11 (`x64`) |
| **Bonjour** | **مطلوب** — يجي مع [iTunes](https://www.apple.com/itunes/) أو نزّل [Bonjour for Windows](https://bonjour.apple.com/download/) لحاله |
| **الشبكة** | جهاز أبل والكمبيوتر على **نفس شبكة الواي فاي** |

---

## التشغيل السريع

1. **[حمّل آخر إصدار مضغوط (ZIP)](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest)** وفك الضغط في أي مجلد (مثلاً `C:\UxPlay`).
2. شغّل **`uxplay-windows.exe`** بدبل كليك — بتظهر أيقونة في شريط المهام أسفل اليمين.
3. من جهازك (آيفون / آيباد / ماك): افتح **مركز التحكم ← انعكاس الشاشة (Screen Mirroring)** واختر اسم جهازك.

> [!IMPORTANT]
> **أول مرة فقط:** إذا طلع لك تنبيه جدار الحماية (Windows Firewall)، اضغط **Allow access** لشبكات **Private** و **Public**.

---

## خيارات سطر الأوامر

</div>

```powershell
.\uxplay-windows.exe -n MyPC -nh
```

<div dir="rtl">

| الخيار | الوظيفة |
| :--- | :--- |
| `-n NAME` | الاسم اللي يظهر في قائمة AirPlay على جهازك |
| `-nh` | إخفاء لاحقة `@hostname` من الاسم |
| `-fs` | تشغيل بوضع الشاشة الكاملة (`D3D11 / D3D12`) |
| `-h265` | تفعيل بث HEVC ودقة 4K |
| `-pin` | طلب رمز PIN من 4 أرقام قبل الاتصال |
| `-s wxh[@r]` | تحديد الدقة ومعدل الإطارات (الافتراضي `1920x1080@60`) |
| `-al x` | تعديل تأخير الصوت بالثواني (الافتراضي `0.25`) |

> [!TIP]
> لحفظ الإعدادات بشكل دائم (خيار واحد في كل سطر)، أضفها في الملف:
> `%APPDATA%\leapbtw\uxplay-windows\arguments.txt`

---

## حل المشاكل

<details>
<summary><strong>جهازك ما يطلع في قائمة AirPlay؟ (4 حلول سريعة)</strong></summary>

#### 1. تأكد إن خدمة Bonjour شغالة (السبب الأشهر)

</div>

```powershell
Get-Service 'Bonjour Service'
```

<div dir="rtl">

لو الحالة `Stopped`، افتح PowerShell **كمسؤول (Administrator)** ونفّذ:

</div>

```powershell
Start-Service 'Bonjour Service'
```

<div dir="rtl">

#### 2. جدار الحماية (Windows Defender Firewall)
افتح **Windows Defender Firewall ← Allow an app to communicate** وتأكد إن `uxplay-windows.exe` مفعّل لكل من **Private** و **Public**.

#### 3. تحويل الشبكة إلى Private

</div>

```powershell
Set-NetConnectionProfile -InterfaceAlias "Wi-Fi" -NetworkCategory Private
```

<div dir="rtl">

#### 4. إعادة تشغيل نظيفة

</div>

```powershell
taskkill /F /IM uxplay-windows.exe
.\uxplay-windows.exe
```

<div dir="rtl">

</details>

---

## حدود معروفة

- **محتوى DRM ما يشتغل** — مثل Netflix و Apple TV+ و YouTube Premium المحمي بـ FairPlay.
- **الشاشة الكاملة** تحتاج خيار `-fs`.
- **الدقة الافتراضية** `1920x1080@60`، ولدقة 4K استخدم `-h265`.

---

## المصدر والترخيص

| المشروع | الدور |
| :--- | :--- |
| [FDH2/UxPlay](https://github.com/FDH2/UxPlay) | محرك AirPlay 2 الأساسي |
| [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows) | حزمة ويندوز وأيقونة شريط المهام |

مرخّص تحت رخصة **GNU General Public License v3.0 (`GPL-3.0-or-later`)**.

</div>

<!--
SPDX-License-Identifier: GPL-3.0-or-later
-->
