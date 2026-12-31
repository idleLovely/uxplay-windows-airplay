using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Localization;

namespace UxPlayControl.Services;

/// <summary>
/// WPF implementation of <see cref="IPlatformInteractionService"/> handling dynamic XAML language
/// dictionaries, native file dialogs, clipboard access, and safe external URL launches.
/// </summary>
public sealed class WpfPlatformInteractionService : IPlatformInteractionService
{
    private const string EnglishDictUri = "pack://application:,,,/UxPlayControl;component/Resources/Strings.en.xaml";
    private const string ArabicDictUri = "pack://application:,,,/UxPlayControl;component/Resources/Strings.ar.xaml";

    private string _currentLanguage = "en";

    /// <inheritdoc />
    public void ApplyLanguage(string languageCode)
    {
        string normalized = AppLocalizer.NormalizeLanguage(languageCode);
        _currentLanguage = normalized;

        Application? app = Application.Current;
        if (app is null)
        {
            return;
        }

        string targetSource = normalized == "ar" ? ArabicDictUri : EnglishDictUri;
        var merged = app.Resources.MergedDictionaries;

        ResourceDictionary? existingStrings = merged.FirstOrDefault(d =>
            d.Source is not null &&
            d.Source.OriginalString.Contains("Strings.", StringComparison.OrdinalIgnoreCase));

        ResourceDictionary nextDict = new()
        {
            Source = new Uri(targetSource, UriKind.Absolute),
        };

        if (existingStrings is not null)
        {
            int idx = merged.IndexOf(existingStrings);
            merged[idx] = nextDict;
        }
        else
        {
            merged.Add(nextDict);
        }
    }

    /// <inheritdoc />
    public string? PromptLocateExecutable()
    {
        bool ar = AppLocalizer.IsArabic(_currentLanguage);
        OpenFileDialog dialog = new()
        {
            Title = ar ? "تحديد موقع uxplay-windows.exe" : "Locate uxplay-windows.exe",
            Filter = "UxPlay Receiver (uxplay-windows.exe)|uxplay-windows.exe|Executable Files (*.exe)|*.exe",
            CheckFileExists = true,
        };

        Window? owner = Application.Current?.MainWindow;
        bool? ok = owner is { IsLoaded: true } ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return ok == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? PromptSaveLogFile(string defaultFileName)
    {
        bool ar = AppLocalizer.IsArabic(_currentLanguage);
        SaveFileDialog dialog = new()
        {
            Title = ar ? "حفظ سجل النشاط" : "Save Activity Log",
            FileName = defaultFileName,
            DefaultExt = ".log",
            Filter = "Log Files (*.log;*.txt)|*.log;*.txt|All Files (*.*)|*.*",
        };

        Window? owner = Application.Current?.MainWindow;
        bool? ok = owner is { IsLoaded: true } ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return ok == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public void CopyToClipboard(string text)
    {
        Clipboard.SetDataObject(text ?? string.Empty, copy: true);
    }

    /// <inheritdoc />
    public void OpenExternalUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            return;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return;
        }

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }
}
