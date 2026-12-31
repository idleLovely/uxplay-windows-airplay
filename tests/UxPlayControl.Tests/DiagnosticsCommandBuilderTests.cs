using UxPlayControl.Core.Services;
using Xunit;

namespace UxPlayControl.Tests;

public sealed class DiagnosticsCommandBuilderTests
{
    [Fact]
    public void BuildRepairScript_NoActions_ReturnsEmpty()
    {
        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour: false,
            addFirewallRule: false,
            uxPlayExePath: null,
            switchPublicNetworksToPrivate: false);

        Assert.Equal(string.Empty, script);
    }

    [Fact]
    public void BuildRepairScript_FirewallWithoutExePath_ReturnsEmpty()
    {
        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour: false,
            addFirewallRule: true,
            uxPlayExePath: "   ",
            switchPublicNetworksToPrivate: false);

        Assert.Equal(string.Empty, script);
    }

    [Fact]
    public void BuildRepairScript_AllActions_EscapesQuotesAndIncludesCommands()
    {
        const string exePath = @"C:\User's Apps\UxPlay\uxplay-windows.exe";

        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour: true,
            addFirewallRule: true,
            uxPlayExePath: exePath,
            switchPublicNetworksToPrivate: true);

        Assert.Contains("Start-Service -Name 'Bonjour Service'", script, StringComparison.Ordinal);
        Assert.Contains("'C:\\User''s Apps\\UxPlay\\uxplay-windows.exe'", script, StringComparison.Ordinal);
        Assert.Contains("New-NetFirewallRule", script, StringComparison.Ordinal);
        Assert.Contains("Set-NetConnectionProfile -NetworkCategory Private", script, StringComparison.Ordinal);
    }

    [Fact]
    public void QuotePowerShellLiteral_NullInput_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => DiagnosticsCommandBuilder.QuotePowerShellLiteral(null!));
    }
}
