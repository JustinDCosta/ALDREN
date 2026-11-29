using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Aldren.Contracts;
using Aldren.Security.Audit;
using Aldren.Security.Gateway;
using Aldren.Security.Tools;
using Microsoft.Extensions.Logging;

namespace Aldren.Core.Setup;

/// <summary>
/// Downloads first-run setup's files (Phase 10). A named exception to the egress rule (SECURITY.md, ADR-0015): only the
/// URLs in <see cref="ModelAssets"/>, plain GETs with no cookies or credentials, every file checked against its size and
/// pinned SHA-256 before it's unpacked, only after a click on Download, and every file recorded in Activity history.
/// Interrupted downloads resume where they stopped.
/// </summary>
public sealed class ModelDownloader : IDisposable
{
    private readonly HttpClient _http;
    private readonly IAuditLog _audit;
    private readonly TimeProvider _time;
    private readonly ILogger<ModelDownloader> _log;
    private readonly IReadOnlySet<string> _allowed;
    private readonly Lock _lock = new();
    private CancellationTokenSource? _cancel;
    private Task _run = Task.CompletedTask;
    private DownloadProgress _progress = new(false, false, null, "", 0, 0, 0, 0);

    /// <param name="handler">For tests; normally a handler with no cookies and no credentials.</param>
    /// <param name="allowed">For tests; normally exactly the URLs in <see cref="ModelAssets"/>.</param>
    public ModelDownloader(IAuditLog audit, TimeProvider time, ILogger<ModelDownloader> log, HttpMessageHandler? handler = null, IReadOnlySet<string>? allowed = null)
    {
        _audit = audit;
        _time = time;
        _log = log;
        _allowed = allowed ?? ModelAssets.All.Select(a => a.Url).ToHashSet();
        handler ??= new SocketsHttpHandler
        {
            UseCookies = false,
            Credentials = null,
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            ConnectTimeout = TimeSpan.FromSeconds(20),
        };
        _http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ALDREN-Setup/1.0");
    }

    public DownloadProgress Progress
    {
        get
        {
            lock (_lock)
            {
                return _progress;
            }
        }
    }

    /// <summary>Starts downloading whatever of <paramref name="assets"/> isn't in the folder yet; false if a download is already running.</summary>
    public bool Start(string folder, IReadOnlyList<ModelAsset> assets)
    {
        if (assets.FirstOrDefault(a => !_allowed.Contains(a.Url)) is { } stranger)
        {
            throw new InvalidOperationException($"{stranger.Url} isn't one of setup's downloads.");
        }

        lock (_lock)
        {
            if (!_run.IsCompleted)
            {
                return false;
            }

            _cancel?.Dispose();
            _cancel = new CancellationTokenSource();
            var token = _cancel.Token;
            _progress = new DownloadProgress(true, false, null, "Starting…", 0, assets.Count, 0, 0);
            _run = Task.Run(() => RunAsync(folder, assets, token));
            return true;
        }
    }

    public void Cancel()
    {
        lock (_lock)
        {
            _cancel?.Cancel();
        }
    }

    /// <summary>Completes when the current download stops, for tests.</summary>
    public Task WaitAsync()
    {
        lock (_lock)
        {
            return _run;
        }
    }

    public void Dispose()
    {
        _cancel?.Dispose();
        _http.Dispose();
    }

    private async Task RunAsync(string folder, IReadOnlyList<ModelAsset> assets, CancellationToken ct)
    {
        var missing = assets.Where(a => !File.Exists(Path.Combine(folder, a.Check))).ToList();
        var total = missing.Sum(a => a.Bytes);
        long done = 0;
        try
        {
            var staging = Path.Combine(folder, ".downloads");
            Directory.CreateDirectory(staging);
            for (var i = 0; i < missing.Count; i++)
            {
                var asset = missing[i];
                var index = i + 1;
                var clock = Stopwatch.StartNew();
                var part = Path.Combine(staging, asset.Id + ".part");
                var before = done;
                await DownloadAsync(asset, part, received => Report(asset.Title, index, missing.Count, before + received, total), ct);
                Report($"Checking {asset.Title}", index, missing.Count, before + asset.Bytes, total);
                await VerifyAsync(asset, part, ct);
                Report($"Unpacking {asset.Title}", index, missing.Count, before + asset.Bytes, total);
                await InstallAsync(asset, part, folder, ct);
                File.Delete(part);
                done += asset.Bytes;
                await RecordAsync(asset, clock.Elapsed);
                _log.LogInformation("Downloaded {Asset} ({Size}) in {Seconds:0.0} s", asset.Id, SizeText(asset.Bytes), clock.Elapsed.TotalSeconds);
            }

            if (!Directory.EnumerateFileSystemEntries(staging).Any())
            {
                Directory.Delete(staging);
            }

            Finish(null, missing.Count, done, total);
        }
        catch (OperationCanceledException)
        {
            Finish("Stopped. Finished files are kept, and Download picks up where it left off.", missing.Count, done, total);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            _log.LogWarning(ex, "The model download stopped");
            Finish(Explain(ex), missing.Count, done, total);
        }
    }

    private async Task DownloadAsync(ModelAsset asset, string part, Action<long> progress, CancellationToken ct)
    {
        var existing = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (existing > asset.Bytes)
        {
            File.Delete(part);
            existing = 0;
        }

        if (existing == asset.Bytes)
        {
            progress(existing);
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, asset.Url);
        if (existing > 0)
        {
            request.Headers.Range = new RangeHeaderValue(existing, null);
        }

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (existing > 0 && response.StatusCode == HttpStatusCode.OK)
        {
            // The server sent the whole file instead of the rest: start the file again.
            existing = 0;
        }

        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        await using var target = new FileStream(part, existing > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);
        var buffer = new byte[1 << 20];
        var received = existing;
        progress(received);
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            received += read;
            if (received > asset.Bytes)
            {
                throw new InvalidDataException($"{asset.Title} is bigger than its published size.");
            }

            await target.WriteAsync(buffer.AsMemory(0, read), ct);
            progress(received);
        }
    }

    private static async Task VerifyAsync(ModelAsset asset, string part, CancellationToken ct)
    {
        var length = new FileInfo(part).Length;
        if (length != asset.Bytes)
        {
            File.Delete(part);
            throw new InvalidDataException($"{asset.Title} arrived incomplete ({length:N0} of {asset.Bytes:N0} bytes) and was deleted. Click Download to try again.");
        }

        string hash;
        await using (var stream = File.OpenRead(part))
        {
            hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
        }

        if (hash != asset.Sha256)
        {
            File.Delete(part);
            throw new InvalidDataException(
                $"{asset.Title} didn't match its published checksum, so it was deleted and nothing was unpacked. Click Download to try again.");
        }
    }

    private static async Task InstallAsync(ModelAsset asset, string part, string folder, CancellationToken ct)
    {
        var target = Path.Combine(folder, asset.Target);
        switch (asset.Kind)
        {
            case AssetKind.File:
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(part, target, overwrite: true);
                break;
            case AssetKind.Zip:
                Directory.CreateDirectory(target);
                // ExtractToDirectory refuses any entry that would land outside the target folder.
                await Task.Run(() => ZipFile.ExtractToDirectory(part, target, overwriteFiles: true), ct);
                break;
            case AssetKind.TarBz2:
                Directory.CreateDirectory(target);
                await UntarAsync(part, target, ct);
                break;
        }

        if (!File.Exists(Path.Combine(folder, asset.Check)))
        {
            throw new InvalidDataException($"{asset.Title} unpacked without the file ALDREN needs ({asset.Check}).");
        }
    }

    /// <summary>Windows' own tar.exe with fixed arguments (no shell): .NET has no bzip2 reader.</summary>
    private static async Task UntarAsync(string archive, string target, CancellationToken ct)
    {
        var tar = Path.Combine(Environment.SystemDirectory, "tar.exe");
        if (!File.Exists(tar))
        {
            throw new IOException("Windows' tar.exe is missing, so the voice models can't be unpacked.");
        }

        // tar (bsdtar) refuses entries with ".." or an absolute path unless asked otherwise.
        var start = new ProcessStartInfo(tar)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        foreach (var argument in new[] { "-xjf", archive, "-C", target })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new IOException("tar.exe didn't start.");
        var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
        _ = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        if (process.ExitCode != 0)
        {
            throw new IOException($"Unpacking failed: {(await errors).Trim()}");
        }
    }

    private Task RecordAsync(ModelAsset asset, TimeSpan elapsed)
    {
        var host = new Uri(asset.Url).Host;
        return _audit.AppendAsync(
            new AuditRecord(
                _time.GetUtcNow(), Guid.NewGuid().ToString("N"), "download_model", RiskTier.Reversible, CallOrigin.User,
                $$"""{"asset":"{{asset.Id}}","host":"{{host}}"}""", AuditStage.Finished, ToolOutcomeStatus.Succeeded,
                $"Downloaded {asset.Title} ({SizeText(asset.Bytes)}) from {host}; checksum verified", elapsed, Confirmed: false, Tainted: false),
            CancellationToken.None);
    }

    private void Report(string current, int index, int count, long received, long total)
    {
        lock (_lock)
        {
            _progress = new DownloadProgress(true, false, null, current, index, count, received, total);
        }
    }

    private void Finish(string? error, int count, long done, long total)
    {
        lock (_lock)
        {
            _progress = new DownloadProgress(false, error is null, error, error is null ? "Done" : "", count, count, done, total);
        }
    }

    private static string SizeText(long bytes) => bytes >= 1_000_000 ? $"{bytes / 1e6:N0} MB" : $"{bytes / 1e3:N0} KB";

    private static string Explain(Exception ex) => ex switch
    {
        HttpRequestException http => $"The download couldn't continue ({http.Message}). Check the internet connection and click Download again; finished files are kept.",
        InvalidDataException data => data.Message,
        UnauthorizedAccessException => "ALDREN isn't allowed to write to that folder. Choose another one.",
        _ => $"The download stopped: {ex.Message}",
    };
}
