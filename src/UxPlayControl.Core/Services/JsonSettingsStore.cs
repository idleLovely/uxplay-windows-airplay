using System.Text;
using System.Text.Json;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Localization;
using UxPlayControl.Core.Models;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Persists <see cref="AppSettings"/> as formatted JSON in <c>%APPDATA%\UxPlayControl\settings.json</c>,
/// with automatic migration from legacy v2.1 settings if present.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string? _legacyFilePath;

    /// <summary>
    /// Initializes a new instance targeting the standard user Roaming AppData folder.
    /// </summary>
    public JsonSettingsStore()
        : this(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "UxPlayControl",
                "settings.json"),
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "idleLovely",
                "UxPlayControl",
                "settings.json"))
    {
    }

    /// <summary>
    /// Initializes a new instance with explicit file paths for isolated testing.
    /// </summary>
    /// <param name="settingsFilePath">Primary <c>settings.json</c> path.</param>
    /// <param name="legacyFilePath">Optional v2.1 settings path for one-time fallback read.</param>
    public JsonSettingsStore(string settingsFilePath, string? legacyFilePath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFilePath);
        SettingsFilePath = settingsFilePath;
        _legacyFilePath = legacyFilePath;
    }

    /// <inheritdoc />
    public string SettingsFilePath { get; }

    /// <inheritdoc />
    public AppSettings Load()
    {
        AppSettings? loaded = TryReadFile(SettingsFilePath);
        if (loaded is not null)
        {
            return Normalize(loaded);
        }

        if (!string.IsNullOrWhiteSpace(_legacyFilePath))
        {
            AppSettings? legacy = TryReadFile(_legacyFilePath);
            if (legacy is not null)
            {
                return Normalize(legacy);
            }
        }

        return AppSettings.Default;
    }

    /// <inheritdoc />
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        AppSettings normalized = Normalize(settings);
        string? dir = Path.GetDirectoryName(SettingsFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempPath = SettingsFilePath + ".tmp";
        string json = JsonSerializer.Serialize(normalized, SerializerOptions);
        File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, SettingsFilePath, overwrite: true);
    }

    private static AppSettings? TryReadFile(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            string json = File.ReadAllText(path, Encoding.UTF8);
            return JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
        }
        catch
        {
            return null;
        }
    }

    private static AppSettings Normalize(AppSettings raw) => raw with
    {
        Language = AppLocalizer.NormalizeLanguage(raw.Language),
        UxPlayExecutablePath = string.IsNullOrWhiteSpace(raw.UxPlayExecutablePath)
            ? null
            : raw.UxPlayExecutablePath.Trim(),
    };
}
