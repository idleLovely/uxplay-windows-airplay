using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class SettingsAndStartupTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsAndStartupTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "UxPlayControlTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void JsonSettingsStore_MissingFile_ReturnsDefaultSettings()
    {
        string path = Path.Combine(_tempDir, "missing", "settings.json");
        JsonSettingsStore store = new(path);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default, loaded);
        Assert.Equal("en", loaded.Language);
        Assert.True(loaded.MinimizeToTrayOnClose);
    }

    [Fact]
    public void JsonSettingsStore_SaveAndLoad_RoundTripsAllPreferences()
    {
        string path = Path.Combine(_tempDir, "UxPlayControl", "settings.json");
        JsonSettingsStore store = new(path);
        AppSettings expected = new()
        {
            Language = "ar",
            MinimizeToTrayOnClose = false,
            UxPlayExecutablePath = @"C:\UxPlay\uxplay-windows.exe",
            IsLogDrawerOpen = true,
        };

        store.Save(expected);
        AppSettings actual = store.Load();

        Assert.True(File.Exists(path));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void JsonSettingsStore_CorruptJson_ReturnsDefaultWithoutThrowing()
    {
        string path = Path.Combine(_tempDir, "corrupt.json");
        File.WriteAllText(path, "{ broken json !!!");
        JsonSettingsStore store = new(path);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default, loaded);
    }

    [Fact]
    public void JsonSettingsStore_LegacyV2Settings_MigratesExecutablePathWhenPrimaryMissing()
    {
        string primary = Path.Combine(_tempDir, "v3", "settings.json");
        string legacy = Path.Combine(_tempDir, "idleLovely", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
        File.WriteAllText(legacy, """{"UxPlayExecutablePath":"C:\\UxPlay\\uxplay-windows.exe"}""");

        JsonSettingsStore store = new(primary, legacy);
        AppSettings loaded = store.Load();

        Assert.Equal(@"C:\UxPlay\uxplay-windows.exe", loaded.UxPlayExecutablePath);
        Assert.Equal("en", loaded.Language);
    }

    [Fact]
    public void JsonSettingsStore_NormalizesLanguageVariants()
    {
        string path = Path.Combine(_tempDir, "lang.json");
        JsonSettingsStore store = new(path);

        store.Save(AppSettings.Default with { Language = "ar-SA" });
        Assert.Equal("ar", store.Load().Language);

        store.Save(AppSettings.Default with { Language = "fr-FR" });
        Assert.Equal("en", store.Load().Language);
    }

    [Fact]
    public void StartupRegistrationService_EnableAndDisable_ManagesHkcuRunEntry()
    {
        InMemoryRegistryStore registry = new();
        StartupRegistrationService service = new(registry, () => @"C:\Apps\UxPlay Control\UxPlayControl.exe");

        Assert.False(service.IsEnabled());

        service.SetEnabled(true);
        Assert.True(service.IsEnabled());
        Assert.Equal(
            "\"C:\\Apps\\UxPlay Control\\UxPlayControl.exe\" --minimized",
            registry.GetValue(StartupRegistrationService.RunSubKeyPath, StartupRegistrationService.RunValueName));

        service.SetEnabled(false);
        Assert.False(service.IsEnabled());
        Assert.Null(registry.GetValue(StartupRegistrationService.RunSubKeyPath, StartupRegistrationService.RunValueName));
    }

    private sealed class InMemoryRegistryStore : IRegistryValueStore
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public string? GetValue(string subKeyPath, string valueName) =>
            _values.TryGetValue($"{subKeyPath}\\{valueName}", out string? val) ? val : null;

        public void SetValue(string subKeyPath, string valueName, string valueData) =>
            _values[$"{subKeyPath}\\{valueName}"] = valueData;

        public void DeleteValue(string subKeyPath, string valueName) =>
            _values.Remove($"{subKeyPath}\\{valueName}");
    }
}
