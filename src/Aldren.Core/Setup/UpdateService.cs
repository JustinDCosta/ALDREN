using Aldren.Contracts;
using Aldren.Core.Ipc;
using Aldren.Core.Settings;
using Aldren.Security.Audit;
using Aldren.Security.Gateway;
using Aldren.Security.Tools;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace Aldren.Core.Setup;

/// <summary>
/// In-app updates for an installed copy (Phase 10): Velopack reads the releases of ALDREN's public GitHub repository. A
/// named exception to the egress rule (SECURITY.md): one fixed address, nothing personal sent, off when Settings > About
/// says so, and every check recorded in Activity history. A development build never checks.
/// </summary>
public sealed class UpdateService(SettingsStore settings, AppConnections connections, IAuditLog audit, TimeProvider time, ILogger<UpdateService> log)
    : BackgroundService
{
    public const string Repository = "https://github.com/JustinDCosta/ALDREN";

    private readonly UpdateManager _manager = new(new GithubSource(Repository, null, false));
    private UpdateInfo? _ready;
    private string? _message;

    public bool Installed => _manager.IsInstalled;

    public UpdateState State => new(
        Installed, _manager.CurrentVersion?.ToString() ?? "development build", _ready?.TargetFullRelease.Version.ToString(), _message);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Installed)
        {
            return;
        }

        try
        {
            // Not during startup: the model, voice and the App come first.
            await Task.Delay(TimeSpan.FromMinutes(2), time, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (settings.Current.Setup.CheckForUpdates)
        {
            await CheckAsync(stoppingToken);
        }
    }

    public async Task<UpdateState> CheckAsync(CancellationToken ct)
    {
        if (!Installed)
        {
            _message = "Updates come to the installed copy; this is a development build.";
            return State;
        }

        try
        {
            var update = await _manager.CheckForUpdatesAsync();
            if (update is null)
            {
                _message = "ALDREN is up to date.";
            }
            else
            {
                await _manager.DownloadUpdatesAsync(update, cancelToken: ct);
                _ready = update;
                var version = update.TargetFullRelease.Version;
                _message = $"ALDREN {version} is downloaded. Restart to install it.";
                log.LogInformation("Update {Version} downloaded", version);
                if (connections.Current is { } app)
                {
                    await app.App.NotifyAsync("Update ready", $"ALDREN {version} is ready to install: Settings > About.", app.Disconnected);
                }
            }

            await RecordAsync(ToolOutcomeStatus.Succeeded, _message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "The update check failed");
            _message = "Couldn't check for updates: " + ex.Message;
            await RecordAsync(ToolOutcomeStatus.Failed, _message);
        }

        return State;
    }

    /// <summary>Hands the downloaded update to Velopack's updater, which waits for Core to exit, installs it and starts ALDREN again.</summary>
    public bool Apply()
    {
        if (_ready is null)
        {
            return false;
        }

        _manager.WaitExitThenApplyUpdates(_ready.TargetFullRelease, silent: true, restart: true);
        return true;
    }

    private Task RecordAsync(ToolOutcomeStatus outcome, string detail) =>
        audit.AppendAsync(
            new AuditRecord(
                time.GetUtcNow(), Guid.NewGuid().ToString("N"), "check_for_updates", RiskTier.Read, CallOrigin.User, """{"host":"github.com"}""",
                AuditStage.Finished, outcome, detail, TimeSpan.Zero, Confirmed: false, Tainted: false),
            CancellationToken.None);
}
