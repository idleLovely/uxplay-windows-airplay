using System.Globalization;
using System.Text.RegularExpressions;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Validates <see cref="UxPlayOptions"/> values against documented UxPlay CLI constraints
/// with bilingual (<c>en</c> / <c>ar</c>) error reporting.
/// </summary>
public static partial class ArgumentsValidator
{
    private static readonly HashSet<string> ValidRotations = new(StringComparer.OrdinalIgnoreCase) { "R", "L" };
    private static readonly HashSet<string> ValidFlips = new(StringComparer.OrdinalIgnoreCase) { "H", "V", "I" };

    [GeneratedRegex(@"^\d{3,4}x\d{3,4}(@\d{2,3})?$", RegexOptions.CultureInvariant)]
    internal static partial Regex ResolutionPattern();

    [GeneratedRegex(@"^\d{4}$", RegexOptions.CultureInvariant)]
    internal static partial Regex FourDigitPinPattern();

    /// <summary>
    /// Validates user-entered options before writing to <c>arguments.txt</c>.
    /// </summary>
    /// <param name="options">Options to validate.</param>
    /// <param name="languageCode">Language code (<c>"en"</c> or <c>"ar"</c>) for error messages.</param>
    /// <returns>Localized validation error message, or <see langword="null"/> when valid.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
    public static string? Validate(UxPlayOptions options, string languageCode = "en")
    {
        ArgumentNullException.ThrowIfNull(options);
        bool ar = AppLocalizer.IsArabic(languageCode);

        if (string.IsNullOrWhiteSpace(options.DeviceName))
        {
            return ar ? "لا يمكن ترك اسم المستقبل فارغاً." : "Receiver name cannot be empty.";
        }

        if (options.DeviceName.Any(ch => ch is '\r' or '\n'))
        {
            return ar ? "يجب أن يكون اسم المستقبل في سطر واحد." : "Receiver name must be a single line.";
        }

        if (!string.IsNullOrWhiteSpace(options.FixedPin) &&
            !FourDigitPinPattern().IsMatch(options.FixedPin.Trim()))
        {
            return ar
                ? "رمز PIN الثابت يجب أن يتكون من 4 أرقام (مثل 1234)."
                : "Fixed PIN must be exactly 4 digits (e.g., 1234).";
        }

        if (!string.IsNullOrWhiteSpace(options.Resolution) &&
            !ResolutionPattern().IsMatch(options.Resolution.Trim()))
        {
            return ar
                ? "صيغة الدقة يجب أن تكون WIDTHxHEIGHT أو WIDTHxHEIGHT@FPS (مثل 1920x1080@60)."
                : "Resolution must use WIDTHxHEIGHT or WIDTHxHEIGHT@FPS (e.g., 1920x1080@60).";
        }

        if (!string.IsNullOrWhiteSpace(options.AudioLatency))
        {
            if (!double.TryParse(options.AudioLatency.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) ||
                seconds < 0.0 ||
                seconds > 5.0)
            {
                return ar
                    ? "تأخير الصوت يجب أن يكون رقماً بين 0 و 5 ثوانٍ (مثل 0.25)."
                    : "Audio latency must be a number between 0 and 5 seconds (e.g., 0.25).";
            }
        }

        if (!string.IsNullOrWhiteSpace(options.MaxFps))
        {
            if (!int.TryParse(options.MaxFps.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int fps) ||
                fps < 1 ||
                fps > 240)
            {
                return ar
                    ? "الحد الأقصى للإطارات (-fps) يجب أن يكون بين 1 و 240."
                    : "Max FPS (-fps) must be an integer between 1 and 240.";
            }
        }

        if (!string.IsNullOrWhiteSpace(options.Rotation) &&
            !ValidRotations.Contains(options.Rotation.Trim()))
        {
            return ar
                ? "قيمة التدوير (-r) يجب أن تكون R (يمين 90°) أو L (يسار 90°)."
                : "Rotation (-r) must be 'R' (90° clockwise) or 'L' (90° counter-clockwise).";
        }

        if (!string.IsNullOrWhiteSpace(options.Flip) &&
            !ValidFlips.Contains(options.Flip.Trim()))
        {
            return ar
                ? "قيمة القلب (-f) يجب أن تكون H أو V أو I (تدوير 180°)."
                : "Flip (-f) must be 'H' (horizontal), 'V' (vertical), or 'I' (180° inversion).";
        }

        if (!string.IsNullOrWhiteSpace(options.Vsync))
        {
            string v = options.Vsync.Trim();
            bool validKeyword = string.Equals(v, "no", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(v, "auto", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(v, "yes", StringComparison.OrdinalIgnoreCase);
            bool validOffset = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double ms) &&
                               ms >= -5000.0 &&
                               ms <= 5000.0;
            if (!validKeyword && !validOffset)
            {
                return ar
                    ? "مزامنة الفيديو (-vsync) تقبل 'no' أو قيمة بالمللي ثانية بين -5000 و 5000."
                    : "VSync (-vsync) must be 'no', 'auto', or a delay in milliseconds (-5000 to 5000).";
            }
        }

        if (!string.IsNullOrWhiteSpace(options.ResetTimeout))
        {
            if (!int.TryParse(options.ResetTimeout.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int resetSec) ||
                resetSec < 0 ||
                resetSec > 86400)
            {
                return ar
                    ? "مهلة إعادة الاتصال (-reset) يجب أن تكون عدداً صحيحاً من 0 فأكثر."
                    : "Reset timeout (-reset) must be an integer between 0 and 86400 seconds.";
            }
        }

        return null;
    }
}
