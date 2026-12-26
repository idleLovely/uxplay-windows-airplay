using Microsoft.VisualStudio.TestTools.UnitTesting;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Tests;

[TestClass]
public sealed class DiagnosticsCommandBuilderTests
{
    [TestMethod]
    public void BuildRepairScript_NoActions_ReturnsEmpty()
    {
        // Act
        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour: false,
            addFirewallRule: false,
            uxPlayExePath: null,
            switchPublicNetworksToPrivate: false);

        // Assert
        Assert.AreEqual(string.Empty, script);
    }

    [TestMethod]
    public void BuildRepairScript_AllActions_EscapesQuotesAndIncludesCommands()
    {
        // Arrange
        const string exePath = @"C:\User's Apps\UxPlay\uxplay-windows.exe";

        // Act
        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour: true,
            addFirewallRule: true,
            uxPlayExePath: exePath,
            switchPublicNetworksToPrivate: true);

        // Assert
        StringAssert.Contains(script, "Start-Service -Name 'Bonjour Service'");
        StringAssert.Contains(script, "'C:\\User''s Apps\\UxPlay\\uxplay-windows.exe'");
        StringAssert.Contains(script, "New-NetFirewallRule");
        StringAssert.Contains(script, "Set-NetConnectionProfile -NetworkCategory Private");
    }

    [TestMethod]
    public void QuotePowerShellLiteral_NullInput_ThrowsArgumentNullException()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DiagnosticsCommandBuilder.QuotePowerShellLiteral(null!));
    }
}
