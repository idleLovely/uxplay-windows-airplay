namespace UxPlayControl.Core.Models;

/// <summary>
/// Represents the health level of an individual Windows prerequisite check.
/// </summary>
public enum CheckSeverity
{
    /// <summary>Check passed with no action needed.</summary>
    Ok,

    /// <summary>Check has a non-blocking issue that can be auto-fixed.</summary>
    Warning,

    /// <summary>Check failed and blocks AirPlay discovery or streaming.</summary>
    Error,
}

/// <summary>
/// Represents the status of the Apple Bonjour mDNS service.
/// </summary>
public enum BonjourState
{
    /// <summary>Bonjour Service is installed and running.</summary>
    Running,

    /// <summary>Bonjour Service is installed but currently stopped.</summary>
    Stopped,

    /// <summary>Bonjour Service is not installed on this machine.</summary>
    NotInstalled,

    /// <summary>Bonjour Service status could not be queried.</summary>
    Unknown,
}

/// <summary>
/// Canonical status codes enabling instant language switching of diagnostic details.
/// </summary>
public enum HealthStatusCode
{
    /// <summary>Uses the raw <see cref="HealthCheckResult.Detail"/> text verbatim.</summary>
    Custom = 0,

    /// <summary>Bonjour Service is running normally.</summary>
    BonjourRunning,

    /// <summary>Bonjour Service is installed but stopped.</summary>
    BonjourStopped,

    /// <summary>Bonjour Service is not installed.</summary>
    BonjourNotInstalled,

    /// <summary>Bonjour Service query failed.</summary>
    BonjourQueryFailed,

    /// <summary>Executable path is needed before verifying firewall rule.</summary>
    FirewallExeNotLocated,

    /// <summary>Inbound allow rule is present for uxplay-windows.exe.</summary>
    FirewallAllowed,

    /// <summary>Inbound allow rule is missing for uxplay-windows.exe.</summary>
    FirewallMissing,

    /// <summary>No active network profile detected.</summary>
    NetworkNone,

    /// <summary>Active network uses Private or DomainAuthenticated category.</summary>
    NetworkPrivateOrDomain,

    /// <summary>Active network uses Public category.</summary>
    NetworkPublic,
}

/// <summary>
/// Result of a single prerequisite health check.
/// </summary>
/// <param name="Title">Short display label for the check.</param>
/// <param name="Detail">Human-readable status description.</param>
/// <param name="Severity">Health severity level.</param>
/// <param name="CanAutoFix">Whether elevated auto-fix can resolve this check.</param>
/// <param name="StatusCode">Structured code for instant bilingual formatting.</param>
/// <param name="StatusArg">Optional argument (such as network name or error text) for localized formatting.</param>
public sealed record HealthCheckResult(
    string Title,
    string Detail,
    CheckSeverity Severity,
    bool CanAutoFix,
    HealthStatusCode StatusCode = HealthStatusCode.Custom,
    string? StatusArg = null);

/// <summary>
/// Aggregated snapshot of Windows prerequisites and UxPlay runtime status.
/// </summary>
/// <param name="Bonjour">Detected Bonjour service state.</param>
/// <param name="BonjourCheck">Bonjour health check detail.</param>
/// <param name="FirewallCheck">Windows Defender Firewall health check detail.</param>
/// <param name="NetworkCheck">Active network profile health check detail.</param>
/// <param name="IsUxPlayRunning">Whether <c>uxplay-windows.exe</c> is currently running.</param>
/// <param name="ExecutablePath">Resolved path to <c>uxplay-windows.exe</c>, if located.</param>
/// <param name="ArgumentsPath">Active <c>arguments.txt</c> path used by <c>uxplay-windows</c>.</param>
public sealed record DiagnosticSnapshot(
    BonjourState Bonjour,
    HealthCheckResult BonjourCheck,
    HealthCheckResult FirewallCheck,
    HealthCheckResult NetworkCheck,
    bool IsUxPlayRunning,
    string? ExecutablePath,
    string ArgumentsPath)
{
    /// <summary>
    /// Gets a value indicating whether any check can be fixed automatically with administrator privileges.
    /// </summary>
    public bool HasAutoFixableIssues =>
        BonjourCheck.CanAutoFix || FirewallCheck.CanAutoFix || NetworkCheck.CanAutoFix;
}
