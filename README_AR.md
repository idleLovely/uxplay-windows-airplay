<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/banner-dark.png" />
    <source media="(prefers-color-scheme: light)" srcset="./assets/banner-light.png" />
    <img src="./assets/banner-dark.png" alt="UxPlay for Windows: مستقبل AirPlay 2 لويندوز" width="100%" />
  </picture>
</p>

<p align="center">
  <a href="https://github.com/idleLovely/uxplay-windows-airplay/releases/latest"><strong>تحميل آخر إصدار (v3.0.0)</strong></a> &nbsp;·&nbsp;
  <a href="./README.md">الرئيسية</a> &nbsp;·&nbsp;
  <a href="./README_EN.md">English</a> &nbsp;·&nbsp;
  <a href="./LICENSE.rtf">GPL-3.0</a>
</p>

---

<div dir="rtl">

## وش هذا البرنامج؟

[UxPlay](https://github.com/FDH2/UxPlay) هو مستقبل **AirPlay 2** مفتوح المصدر برخصة GPL-3.0، جهّزه للويندوز فريق [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows). ومع أداة **UxPlay Control v3.0.0** يتحوّل جهازك إلى مستقبل Apple TV احترافي، بديل مجاني ونظيف تماماً لـ LonelyScreen.

- يعكس شاشة الآيفون، الآيباد، أو الماك على ويندوز لحظة بلحظة عبر الواي فاي حتى دقة `4K@60` HEVC.
- يبث الصوت بما فيه Apple Music بصيغة ALAC بدون ضغط.
- يبث الفيديو من يوتيوب عبر HLS ويعرض الصور.
- **بدون** إعلانات، بدون حساب، بدون اشتراك، وبدون تتبّع.

---

## الجديد في `UxPlay Control v3.0.0`

- **واجهة ثنائية اللغة بالكامل (العربية RTL + English LTR)**: تبديل فوري بضغطة زر من الشريط العلوي مع انعكاس كامل لاتجاه الواجهة وحفظ التفضيل في `%APPDATA%\UxPlayControl\settings.json`.
- **إعدادات جاهزة بضغطة زر (1-Click Presets)** مع الحفاظ على اسم جهازك وأي أعلام مخصصة:
  - **متوازن 1080p (`Balanced 1080p`)**: بث يومي سلس بدقة `1920x1080@60`.
  - **سينما 4K (`4K Cinema HEVC`)**: دقة `3840x2160@60` مع تفعيل `-h265`.
  - **ألعاب باستجابة سريعة (`Low-Latency Gaming`)**: `1920x1080@60` مع `-al 0.1` ووضع الشاشة الكاملة `-fs`.
  - **صوت فقط (`Audio Only ALAC`)**: بث صوتي بدون نافذة فيديو (`-vs 0`) مع تبديل سريع للأجهزة (`-nohold`) وزمن استجابة `0.1` ثانية.
  - **عرض تقديمي آمن (`Secure Presentation`)**: حماية برمز PIN (`-pin`) مع شاشة كاملة (`-fs`).
- **أيقونة شريط المهام والتشغيل مع ويندوز**: قائمة كليك يمين سريعة (*فتح*، *تشغيل/إيقاف المستقبل*، *إعادة تشغيل*، *الإعدادات الجاهزة*، *خروج*)، مع خيار **تصغير إلى شريط المهام عند الإغلاق**، وخيار **التشغيل تلقائياً مع بداية ويندوز** بدون الحاجة لصلاحيات مسؤول، ومنع فتح أكثر من نسخة في نفس الوقت.
- **لوحة سجل النشاط والاتصال المباشر + فحص التحديثات**: عرض حي لمخرجات `uxplay-windows.exe` وحالة الاتصال (*متوقف*، *بانتظار الاتصال*، *يتصل الآن*، *بث الشاشة نشط*، *بث الصوت نشط*) مع خيارات النسخ والحفظ والمسح، وتنبيه لطيف عند توفر إصدار جديد على GitHub.

---

## المتطلبات

| المتطلب | التفاصيل |
| :--- | :--- |
| **نظام التشغيل** | Windows 10 (1809+) أو Windows 11 (`x64`) |
| **Bonjour** | **مطلوب:** يجي مع [iTunes](https://www.apple.com/itunes/) أو نزّل [Bonjour for Windows](https://bonjour.apple.com/download/) لحاله |
| **الشبكة** | جهاز أبل والكمبيوتر على **نفس شبكة الواي فاي** |

---

## التشغيل السريع

1. **[حمّل `UxPlay-2.0.0.1736.zip`](https://github.com/idleLovely/uxplay-windows-airplay/releases/tag/v2.0.0.1736)** وفك الضغط في أي مجلد (مثلاً `C:\UxPlay`).
2. حمّل أداة **`UxPlayControl-v3.0.0-win-x64.exe`** من [آخر إصدار](https://github.com/idleLovely/uxplay-windows-airplay/releases/latest) وحطّها في نفس المجلد.
3. شغّل **`UxPlayControl`** لفحص وإصلاح Bonjour والجدار الناري والشبكة بضغطة زر، واختر أحد الإعدادات الجاهزة واضغط **تشغيل**.
4. من جهازك (آيفون / آيباد / ماك): افتح **مركز التحكم ← انعكاس الشاشة (Screen Mirroring)** واختر اسم جهازك.

> [!IMPORTANT]
> **أول مرة فقط:** إذا طلع لك تنبيه جدار الحماية (Windows Firewall)، اضغط **Allow access** لشبكات **Private** و **Public** (أو اضغط **إصلاح تلقائي** من داخل `UxPlay Control`).

---

## خيارات سطر الأوامر المدعومة (`arguments.txt`)

</div>

```powershell
.\uxplay-windows.exe -n MyPC -nh -s 1920x1080@60
```

<div dir="rtl">

| الخيار | الوظيفة |
| :--- | :--- |
| `-n NAME` | الاسم اللي يظهر في قائمة AirPlay على جهازك |
| `-nh` | إخفاء لاحقة `@hostname` من الاسم |
| `-s wxh[@r]` | تحديد الدقة ومعدل الإطارات (الافتراضي `1920x1080@60`) |
| `-fps n` | الحد الأقصى لمعدل الإطارات (`1` إلى `240`) |
| `-al x` | تعديل تأخير الصوت بالثواني (الافتراضي `0.25`، وللاستجابة السريعة `0.1`) |
| `-h265` | تفعيل بث HEVC ودقة 4K |
| `-fs` | تشغيل بوضع الشاشة الكاملة (`D3D11 / D3D12`) |
| `-pin[xxxx]` | طلب رمز PIN من 4 أرقام قبل الاتصال (عشوائي أو ثابت `xxxx`) |
| `-reg` | تذكّر الأجهزة الموثوقة بعد إدخال رمز PIN |
| `-nohold` | السماح لجهاز جديد بالاتصال فوراً وفصل الجهاز الحالي |
| `-r R\|L` | تدوير العرض 90 درجة لليمين (`R`) أو لليسار (`L`) |
| `-f H\|V\|I` | قلب الصورة أفقياً (`H`) أو عمودياً (`V`) أو تدوير 180 درجة (`I`) |
| `-vs SINK` | اختيار مخرج الفيديو (`d3d11videosink`، `d3d12videosink`، أو `0` للبث الصوتي فقط) |
| `-vsync [x\|no]` | ضبط مزامنة الصوت والفيديو بالمللي ثانية أو `no` لإيقاف إسقاط الإطارات |
| `-avdec` | فرض فك تشفير الفيديو برمجياً (`avdec_h264`) |
| `-reset n` | إعادة تعيين الاتصال بعد `n` ثانية من السكون (`0` لتعطيل المهلة) |

> [!TIP]
> تحفظ الأداة خيارات المستقبل في `%APPDATA%\leapbtw\uxplay-windows\arguments.txt` (أو `%ProgramData%\uxplay-windows\arguments.txt` إن وُجد) مع الحفاظ الكامل على التعليقات `#` وأي أعلام مخصصة إضافية، بينما تُحفظ تفضيلات الواجهة في `%APPDATA%\UxPlayControl\settings.json`.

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

لو الحالة `Stopped`، اضغط **إصلاح تلقائي (مسؤول)** في `UxPlay Control` أو افتح PowerShell **كمسؤول (Administrator)** ونفّذ:

</div>

```powershell
Start-Service 'Bonjour Service'
```

<div dir="rtl">

#### 2. جدار الحماية (Windows Defender Firewall)
اضغط **إصلاح تلقائي (مسؤول)** في الأداة، أو افتح **Windows Defender Firewall ← Allow an app to communicate** وتأكد إن `uxplay-windows.exe` مفعّل لكل من **Private** و **Public**.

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

- **محتوى DRM ما يشتغل:** مثل Netflix و Apple TV+ و YouTube Premium المحمي بـ FairPlay.
- **الشاشة الكاملة** تحتاج خيار `-fs`.
- **الدقة الافتراضية** `1920x1080@60`، ولدقة 4K استخدم `-h265`.

---

## المصدر والترخيص

| المشروع | الدور |
| :--- | :--- |
| [FDH2/UxPlay](https://github.com/FDH2/UxPlay) | محرك AirPlay 2 الأساسي |
| [leapbtw/uxplay-windows](https://github.com/leapbtw/uxplay-windows) | حزمة ويندوز ومكتبات GStreamer |

مرخّص تحت رخصة **GNU General Public License v3.0 (`GPL-3.0-or-later`)**.

</div>

<!--
SPDX-License-Identifier: GPL-3.0-or-later
-->
