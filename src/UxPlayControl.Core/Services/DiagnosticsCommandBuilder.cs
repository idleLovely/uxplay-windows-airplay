using System.Text;

namespace UxPlayControl.Core.Services;

/// <summary>
/// Builds safe, deterministic PowerShell repair commands for Windows prerequisites
/// required by UxPlay (Bonjour service, Windows Defender Firewall, Private network profile).
/// </summary>
public static class DiagnosticsCommandBuilder
{
    /// <summary>
    /// Standard firewall rule display name created by UxPlay Control.
    /// </summary>
    public const string FirewallRuleName = "UxPlay AirPlay Receiver";

    /// <summary>
    /// Escapes a string literal safely for inclusion inside single-quoted PowerShell strings.
    /// </summary>
    /// <param name="value">Raw literal value.</param>
    /// <returns>Escaped literal wrapped in single quotes.</returns>
    public static string QuotePowerShellLiteral(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return $"'{value.Replace("'", "''", StringComparison.Ordinal)}'";
    }

    /// <summary>
    /// Builds a PowerShell script that fixes only the requested prerequisites.
    /// </summary>
    /// <param name="startBonjour">Whether to start and enable automatic startup for Bonjour Service.</param>
    /// <param name="addFirewallRule">Whether to ensure an inbound allow rule exists for <paramref name="uxPlayExePath"/>.</param>
    /// <param name="uxPlayExePath">Full path to <c>uxplay-windows.exe</c> when adding a firewall rule.</param>
    /// <param name="switchPublicNetworksToPrivate">Whether to set active Public network profiles to Private.</param>
    /// <returns>A complete PowerShell repair script, or an empty string if no actions were requested.</returns>
    public static string BuildRepairScript(
        bool startBonjour,
        bool addFirewallRule,
        string? uxPlayExePath,
        bool switchPublicNetworksToPrivate)
    {
        StringBuilder sb = new();
        sb.AppendLine("$ErrorActionPreference = 'Stop'");

        bool anyAction = false;

        if (startBonjour)
        {
            anyAction = true;
            sb.AppendLine("Set-Service -Name 'Bonjour Service' -StartupType Automatic");
            sb.AppendLine("Start-Service -Name 'Bonjour Service'");
        }

        if (addFirewallRule && !string.IsNullOrWhiteSpace(uxPlayExePath))
        {
            anyAction = true;
            string quotedRule = QuotePowerShellLiteral(FirewallRuleName);
            string quotedExe = QuotePowerShellLiteral(uxPlayExePath.Trim());
            sb.AppendLine($"Get-NetFirewallRule -DisplayName {quotedRule} -ErrorAction SilentlyContinue | Remove-NetFirewallRule");
            sb.AppendLine($"New-NetFirewallRule -DisplayName {quotedRule} -Direction Inbound -Action Allow -Program {quotedExe} -Profile Private,Public -Enabled True | Out-Null");
        }

        if (switchPublicNetworksToPrivate)
        {
            anyAction = true;
            sb.AppendLine("Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -eq 'Public' } | Set-NetConnectionProfile -NetworkCategory Private");
        }

        return anyAction ? sb.ToString().TrimEnd() : string.Empty;
    }
}
