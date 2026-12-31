using System.ComponentModel;
using System.Diagnostics;
using System.ServiceProcess;
using System.Text;
using UxPlayControl.Core.Abstractions;
using UxPlayControl.Core.Models;
using UxPlayControl.Core.Services;

namespace UxPlayControl.Services;

/// <summary>
/// Queries Windows prerequisites (Bonjour Service, Defender Firewall, Network Profile)
/// and runs elevated repair scripts on explicit user request.
/// </summary>
public sealed class WindowsDiagnosticsService(
    ArgumentsPathResolver pathResolver,
    IUxPlayProcessService processService) : IDiagnosticsService
{
    private readonly ArgumentsPathResolver _pathResolver =
        pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
    private readonly IUxPlayProcessService _processService =
        processService ?? throw new ArgumentNullException(nameof(processService));

    /// <inheritdoc />
    public async Task<DiagnosticSnapshot> InspectAsync(CancellationToken cancellationToken = default)
    {
        string? exePath = _processService.FindExecutablePath();
        bool isRunning = _processService.IsRunning();
        (string argsPath, _) = _pathResolver.ResolveActivePath();

        (BonjourState bonjourState, HealthCheckResult bonjourCheck) = CheckBonjour();

        Task<HealthCheckResult> firewallTask = CheckFirewallAsync(exePath, cancellationToken);
        Task<HealthCheckResult> networkTask = CheckNetworkAsync(cancellationToken);

        await Task.WhenAll(firewallTask, networkTask).ConfigureAwait(false);

        return new DiagnosticSnapshot(
            bonjourState,
            bonjourCheck,
            await firewallTask.ConfigureAwait(false),
            await networkTask.ConfigureAwait(false),
            isRunning,
            exePath,
            argsPath);
    }

    /// <inheritdoc />
    public async Task<(bool Succeeded, string Message)> RunAutoFixAsync(
        DiagnosticSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        bool startBonjour = snapshot.Bonjour == BonjourState.Stopped;
        bool addFirewall = snapshot.FirewallCheck.CanAutoFix && !string.IsNullOrWhiteSpace(snapshot.ExecutablePath);
        bool fixNetwork = snapshot.NetworkCheck.CanAutoFix;

        string script = DiagnosticsCommandBuilder.BuildRepairScript(
            startBonjour,
            addFirewall,
            snapshot.ExecutablePath,
            fixNetwork);

        if (string.IsNullOrWhiteSpace(script))
        {
            return (true, "No auto-fixable issues found.");
        }

        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

        ProcessStartInfo psi = new()
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand {encoded}",
            UseShellExecute = true,
            Verb = "runas",
        };

        try
        {
            using Process? proc = Process.Start(psi);
            if (proc is null)
            {
                return (false, "Could not launch elevated PowerShell.");
            }

            await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return proc.ExitCode == 0
                ? (true, "Prerequisites repaired.")
                : (false, $"Repair script exited with code {proc.ExitCode}.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, "Administrator prompt was canceled.");
        }
    }

    private static (BonjourState, HealthCheckResult) CheckBonjour()
    {
        try
        {
            ServiceController? service = ServiceController
                .GetServices()
                .FirstOrDefault(s => string.Equals(s.ServiceName, "Bonjour Service", StringComparison.OrdinalIgnoreCase));

            if (service is null)
            {
                return (
                    BonjourState.NotInstalled,
                    new HealthCheckResult(
                        "Bonjour Service",
                        "Not installed (required for AirPlay discovery)",
                        CheckSeverity.Error,
                        CanAutoFix: false,
                        HealthStatusCode.BonjourNotInstalled));
            }

            using (service)
            {
                if (service.Status == ServiceControllerStatus.Running)
                {
                    return (
                        BonjourState.Running,
                        new HealthCheckResult(
                            "Bonjour Service",
                            "Running",
                            CheckSeverity.Ok,
                            CanAutoFix: false,
                            HealthStatusCode.BonjourRunning));
                }

                return (
                    BonjourState.Stopped,
                    new HealthCheckResult(
                        "Bonjour Service",
                        $"Installed but {service.Status} — click Auto-Fix to start",
                        CheckSeverity.Warning,
                        CanAutoFix: true,
                        HealthStatusCode.BonjourStopped,
                        service.Status.ToString()));
            }
        }
        catch (Exception ex)
        {
            return (
                BonjourState.Unknown,
                new HealthCheckResult(
                    "Bonjour Service",
                    $"Could not query service ({ex.Message})",
                    CheckSeverity.Warning,
                    CanAutoFix: false,
                    HealthStatusCode.BonjourQueryFailed,
                    ex.Message));
        }
    }

    private static async Task<HealthCheckResult> CheckFirewallAsync(
        string? exePath,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(exePath))
        {
            return new HealthCheckResult(
                "Windows Firewall",
                "Locate uxplay-windows.exe to verify firewall rule",
                CheckSeverity.Warning,
                CanAutoFix: false,
                HealthStatusCode.FirewallExeNotLocated);
        }

        string quotedExe = DiagnosticsCommandBuilder.QuotePowerShellLiteral(exePath);
        string cmd =
            $"$rules = Get-NetFirewallApplicationFilter -Program {quotedExe} -ErrorAction SilentlyContinue | " +
            "Get-NetFirewallRule -ErrorAction SilentlyContinue | " +
            "Where-Object { $_.Direction -eq 'Inbound' -and $_.Action -eq 'Allow' -and $_.Enabled -eq 'True' }; " +
            "if ($rules) { 'ALLOW' } else { 'MISSING' }";

        (int exitCode, string output) = await RunPowerShellReadOnlyAsync(cmd, cancellationToken)
            .ConfigureAwait(false);

        if (exitCode == 0 && output.Contains("ALLOW", StringComparison.OrdinalIgnoreCase))
        {
            return new HealthCheckResult(
                "Windows Firewall",
                "Inbound rule allowed for uxplay-windows.exe",
                CheckSeverity.Ok,
                CanAutoFix: false,
                HealthStatusCode.FirewallAllowed);
        }

        return new HealthCheckResult(
            "Windows Firewall",
            "No inbound allow rule found for uxplay-windows.exe",
            CheckSeverity.Warning,
            CanAutoFix: true,
            HealthStatusCode.FirewallMissing);
    }

    private static async Task<HealthCheckResult> CheckNetworkAsync(CancellationToken cancellationToken)
    {
        const string cmd =
            "$p = Get-NetConnectionProfile -ErrorAction SilentlyContinue | Select-Object -First 1; " +
            "if ($p) { \"$($p.Name)|$($p.NetworkCategory)\" } else { 'NONE' }";

        (int exitCode, string output) = await RunPowerShellReadOnlyAsync(cmd, cancellationToken)
            .ConfigureAwait(false);

        if (exitCode != 0 || string.IsNullOrWhiteSpace(output) || output.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return new HealthCheckResult(
                "Network Profile",
                "No active network detected",
                CheckSeverity.Warning,
                CanAutoFix: false,
                HealthStatusCode.NetworkNone);
        }

        string[] parts = output.Split('|', 2, StringSplitOptions.TrimEntries);
        string netName = parts.Length > 0 ? parts[0] : "Active network";
        string category = parts.Length > 1 ? parts[1] : "Unknown";

        if (category.Equals("Private", StringComparison.OrdinalIgnoreCase) ||
            category.Equals("DomainAuthenticated", StringComparison.OrdinalIgnoreCase))
        {
            return new HealthCheckResult(
                "Network Profile",
                $"{netName} ({category})",
                CheckSeverity.Ok,
                CanAutoFix: false,
                HealthStatusCode.NetworkPrivateOrDomain,
                netName);
        }

        return new HealthCheckResult(
            "Network Profile",
            $"{netName} is Public — AirPlay prefers Private",
            CheckSeverity.Warning,
            CanAutoFix: true,
            HealthStatusCode.NetworkPublic,
            netName);
    }

    private static async Task<(int ExitCode, string StdOut)> RunPowerShellReadOnlyAsync(
        string script,
        CancellationToken cancellationToken)
    {
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

        ProcessStartInfo psi = new()
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -EncodedCommand {encoded}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using Process proc = new() { StartInfo = psi };
        proc.Start();

        Task<string> outTask = proc.StandardOutput.ReadToEndAsync(cancellationToken);
        await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        string stdout = (await outTask.ConfigureAwait(false)).Trim();

        return (proc.ExitCode, stdout);
    }
}
