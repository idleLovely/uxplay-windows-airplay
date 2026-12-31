using Microsoft.Win32;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Services;

/// <summary>
/// Per-user Windows Registry store backed by <see cref="Registry.CurrentUser"/> (<c>HKCU</c>).
/// </summary>
public sealed class WindowsRegistryValueStore : IRegistryValueStore
{
    /// <inheritdoc />
    public string? GetValue(string subKeyPath, string valueName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subKeyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(valueName);

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: false);
        return key?.GetValue(valueName) as string;
    }

    /// <inheritdoc />
    public void SetValue(string subKeyPath, string valueName, string valueData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subKeyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(valueName);
        ArgumentNullException.ThrowIfNull(valueData);

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKeyPath, writable: true);
        key.SetValue(valueName, valueData, RegistryValueKind.String);
    }

    /// <inheritdoc />
    public void DeleteValue(string subKeyPath, string valueName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subKeyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(valueName);

        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}
