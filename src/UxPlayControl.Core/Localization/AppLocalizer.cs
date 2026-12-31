using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Localization;

/// <summary>
/// Bilingual (<c>en</c> / <c>ar</c>) localizer for ViewModel status strings,
/// diagnostic check descriptions, connection states, and validation messages.
/// </summary>
public static class AppLocalizer
{
    /// <summary>
    /// Normalizes any language code to either <c>"ar"</c> or <c>"en"</c>.
    /// </summary>
    /// <param name="languageCode">Input language code.</param>
    /// <returns><c>"ar"</c> for Arabic; otherwise <c>"en"</c>.</returns>
    public static string NormalizeLanguage(string? languageCode) =>
        !string.IsNullOrWhiteSpace(languageCode) &&
        languageCode.Trim().StartsWith("ar", StringComparison.OrdinalIgnoreCase)
            ? "ar"
            : "en";

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="languageCode"/> represents Arabic (RTL).
    /// </summary>
    /// <param name="languageCode">Language code to test.</param>
    /// <returns><see langword="true"/> for Arabic; otherwise <see langword="false"/>.</returns>
    public static bool IsArabic(string? languageCode) =>
        string.Equals(NormalizeLanguage(languageCode), "ar", StringComparison.Ordinal);

    /// <summary>
    /// Formats a localized runtime status summary for the header bar and tray tooltip.
    /// </summary>
    /// <param name="isRunning">Whether <c>uxplay-windows.exe</c> is running.</param>
    /// <param name="connectionState">Detected live AirPlay session state.</param>
    /// <param name="lang">Language code (<c>"en"</c> or <c>"ar"</c>).</param>
    /// <returns>Localized status string.</returns>
    public static string FormatRuntimeStatus(bool isRunning, ReceiverConnectionState connectionState, string lang)
    {
        bool ar = IsArabic(lang);
        if (!isRunning)
        {
            return ar ? "المستقبل متوقف" : "Receiver stopped";
        }

        return connectionState switch
        {
            ReceiverConnectionState.Connecting => ar ? "المستقبل يعمل · جارٍ الاتصال..." : "Receiver running · Connecting...",
            ReceiverConnectionState.StreamingMirror => ar ? "المستقبل يعمل · انعكاس الشاشة نشط" : "Receiver running · Screen mirroring",
            ReceiverConnectionState.StreamingAudio => ar ? "المستقبل يعمل · بث الصوت نشط (ALAC)" : "Receiver running · Audio streaming",
            _ => ar ? "المستقبل يعمل · بانتظار أجهزة AirPlay" : "Receiver running · Listening for AirPlay",
        };
    }

    /// <summary>
    /// Formats a short badge label for the live log drawer connection pill.
    /// </summary>
    /// <param name="state">Connection state.</param>
    /// <param name="lang">Language code.</param>
    /// <returns>Short localized connection badge text.</returns>
    public static string FormatConnectionBadge(ReceiverConnectionState state, string lang)
    {
        bool ar = IsArabic(lang);
        return state switch
        {
            ReceiverConnectionState.IdleListening => ar ? "بانتظار الاتصال" : "Listening",
            ReceiverConnectionState.Connecting => ar ? "يتصل الآن" : "Connecting",
            ReceiverConnectionState.StreamingMirror => ar ? "بث الشاشة نشط" : "Mirroring",
            ReceiverConnectionState.StreamingAudio => ar ? "بث الصوت نشط" : "Audio Active",
            _ => ar ? "متوقف" : "Offline",
        };
    }

    /// <summary>
    /// Formats a localized detail line for a <see cref="HealthCheckResult"/>.
    /// </summary>
    /// <param name="result">Health check result.</param>
    /// <param name="lang">Language code.</param>
    /// <returns>Localized detail text.</returns>
    public static string FormatHealthDetail(HealthCheckResult result, string lang)
    {
        ArgumentNullException.ThrowIfNull(result);
        bool ar = IsArabic(lang);

        return result.StatusCode switch
        {
            HealthStatusCode.BonjourRunning => ar
                ? "تعمل بنجاح"
                : "Running",
            HealthStatusCode.BonjourStopped => ar
                ? $"مثبّتة ولكن متوقفة ({result.StatusArg ?? "Stopped"}) — اضغط إصلاح تلقائي لتشغيلها"
                : $"Installed but {result.StatusArg ?? "Stopped"} — click Auto-Fix to start",
            HealthStatusCode.BonjourNotInstalled => ar
                ? "غير مثبّتة (مطلوبة لاكتشاف أجهزة AirPlay)"
                : "Not installed (required for AirPlay discovery)",
            HealthStatusCode.BonjourQueryFailed => ar
                ? $"تعذّر فحص الخدمة ({result.StatusArg})"
                : $"Could not query service ({result.StatusArg})",
            HealthStatusCode.FirewallExeNotLocated => ar
                ? "حدّد موقع uxplay-windows.exe للتحقق من جدار الحماية"
                : "Locate uxplay-windows.exe to verify firewall rule",
            HealthStatusCode.FirewallAllowed => ar
                ? "قاعدة الاتصال الوارد مسموحة لـ uxplay-windows.exe"
                : "Inbound rule allowed for uxplay-windows.exe",
            HealthStatusCode.FirewallMissing => ar
                ? "لا توجد قاعدة سماح واردة لـ uxplay-windows.exe"
                : "No inbound allow rule found for uxplay-windows.exe",
            HealthStatusCode.NetworkNone => ar
                ? "لم يتم اكتشاف اتصال شبكة نشط"
                : "No active network detected",
            HealthStatusCode.NetworkPrivateOrDomain => ar
                ? $"{result.StatusArg} (شبكة خاصة)"
                : result.Detail,
            HealthStatusCode.NetworkPublic => ar
                ? $"{result.StatusArg} مضبوطة كشبكة عامة (Public) — يفضّل تحويلها إلى خاصة (Private)"
                : $"{result.StatusArg} is Public — AirPlay prefers Private",
            _ => result.Detail,
        };
    }

    /// <summary>
    /// Retrieves a general localized feedback string by key.
    /// </summary>
    /// <param name="key">Message identifier.</param>
    /// <param name="lang">Language code.</param>
    /// <param name="arg">Optional interpolation value.</param>
    /// <returns>Localized feedback text.</returns>
    public static string Get(string key, string lang, string? arg = null)
    {
        bool ar = IsArabic(lang);
        return key switch
        {
            "CheckingReceiver" => ar ? "جارٍ فحص المستقبل..." : "Checking receiver...",
            "Checking" => ar ? "جارٍ الفحص..." : "Checking...",
            "Start" => ar ? "تشغيل" : "Start",
            "Stop" => ar ? "إيقاف" : "Stop",
            "StartReceiver" => ar ? "تشغيل المستقبل" : "Start Receiver",
            "StopReceiver" => ar ? "إيقاف المستقبل" : "Stop Receiver",
            "RestartReceiver" => ar ? "إعادة تشغيل المستقبل" : "Restart Receiver",
            "OpenWindow" => ar ? "فتح UxPlay Control" : "Open UxPlay Control",
            "PresetsMenu" => ar ? "الإعدادات الجاهزة" : "Presets",
            "ExitApp" => ar ? "خروج" : "Exit",
            "ExeNotLocated" => ar ? "لم يتم العثور على uxplay-windows.exe" : "uxplay-windows.exe not located",
            "ExeLocateHint" => ar ? "ضع الأداة بجانب uxplay-windows.exe أو اضغط «تحديد...»" : "Place UxPlayControl.exe beside uxplay-windows.exe or click Locate...",
            "RefreshingChecks" => ar ? "جارٍ تحديث فحص النظام..." : "Refreshing system checks...",
            "StatusUpdated" => ar ? "تم تحديث حالة النظام." : "Status updated.",
            "RunningAutoFix" => ar ? "جارٍ تنفيذ الإصلاح التلقائي بصلاحية مسؤول..." : "Running elevated repair...",
            "ReceiverStarted" => ar ? "تم تشغيل مستقبل UxPlay." : "UxPlay started.",
            "ReceiverStopped" => ar ? "تم إيقاف مستقبل UxPlay." : "UxPlay stopped.",
            "ReceiverRestarted" => ar ? "تمت إعادة تشغيل UxPlay." : "UxPlay restarted.",
            "LocateFirst" => ar ? "حدّد موقع uxplay-windows.exe أولاً." : "Locate uxplay-windows.exe first.",
            "SavedArgs" => ar ? $"تم حفظ {arg}." : $"Saved {arg}.",
            "SavedAndRestarted" => ar ? "تم حفظ الإعدادات وإعادة تشغيل UxPlay." : "Saved arguments.txt and restarted UxPlay.",
            "SavedExeLocation" => ar ? "تم حفظ مسار uxplay-windows.exe." : "Saved uxplay-windows.exe location.",
            "PresetApplied" => ar ? $"تم تطبيق إعداد: {arg}" : $"Applied preset: {arg}",
            "AdminDeniedProgramData" => ar
                ? "لا توجد صلاحية للكتابة في ProgramData\\uxplay-windows\\arguments.txt — شغّل الأداة كمسؤول."
                : "Permission denied writing ProgramData\\uxplay-windows\\arguments.txt — run as Admin.",
            "LogCopied" => ar ? "تم نسخ السجل إلى الحافظة." : "Copied activity log to clipboard.",
            "LogSaved" => ar ? $"تم حفظ السجل في {arg}." : $"Saved activity log to {arg}.",
            "LogCleared" => ar ? "تم مسح السجل." : "Cleared activity log.",
            "LogEmpty" => ar ? "لا توجد سجلات بعد — شغّل المستقبل لعرض النشاط المباشر." : "No log entries yet — start the receiver to view live activity.",
            "UpdateAvailableBadge" => ar ? $"تحديث متاح {arg} ↗" : $"Update {arg} ↗",
            _ => key,
        };
    }
}
