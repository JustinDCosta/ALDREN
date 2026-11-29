using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Aldren.Common;
using Aldren.Contracts;
using Aldren.Core.Settings;
using Aldren.Core.Setup;
using Aldren.Security.Audit;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aldren.Core.Tests;

public sealed class SetupSettingsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("aldren-setup-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void An_existing_install_counts_as_set_up_and_keeps_its_model_folder()
    {
        var legacy = Directory.CreateDirectory(Path.Combine(_dir, "AldrenData")).FullName;
        var migrated = SettingsMigrator.Create(legacy).Migrate(new JsonObject { ["schemaVersion"] = 4 }, 4);
        Assert.True((bool)migrated["setup"]!["completed"]!);
        Assert.True((bool)migrated["setup"]!["tourShown"]!);
        Assert.Equal(legacy, (string)migrated["setup"]!["modelFolder"]!);
        Assert.Equal(AldrenSettings.CurrentSchemaVersion, (int)migrated["schemaVersion"]!);
    }

    [Fact]
    public void Without_the_old_folder_the_default_applies()
    {
        var migrated = SettingsMigrator.Create(Path.Combine(_dir, "missing")).Migrate(new JsonObject { ["schemaVersion"] = 4 }, 4);
        Assert.Null(migrated["setup"]!["modelFolder"]);
    }

    [Fact]
    public void A_new_install_starts_with_setup()
    {
        Assert.False(AldrenSettings.Default.Setup.Completed);
        Assert.False(AldrenSettings.Default.Setup.TourShown);
        Assert.Empty(SettingsValidator.Validate(AldrenSettings.Default));
    }

    [Fact]
    public void The_model_folder_comes_from_the_environment_then_settings_then_the_default()
    {
        var paths = new AldrenPaths(Path.Combine(_dir, "settings"), Path.Combine(_dir, "data"));
        var chosen = AldrenSettings.Default with { Setup = new SetupSettings(ModelFolder: @"D:\Models") };
        Assert.Equal(@"X:\FromEnvironment", ModelFolder.Resolve(chosen, paths, @"X:\FromEnvironment"));
        Assert.Equal(@"D:\Models", ModelFolder.Resolve(chosen, paths, ""));
        Assert.Equal(Path.Combine(_dir, "data", "Models"), ModelFolder.Resolve(AldrenSettings.Default, paths, ""));
    }

    [Fact]
    public void A_relative_model_folder_or_an_unknown_tier_is_refused()
    {
        Assert.NotEmpty(SettingsValidator.Validate(AldrenSettings.Default with { Setup = new SetupSettings(ModelFolder: "Models") }));
        Assert.NotEmpty(SettingsValidator.Validate(AldrenSettings.Default with { Setup = new SetupSettings(Tier: "tpu") }));
    }
}

public sealed class HardwareTierTests
{
    [Fact]
    public void Six_gigabytes_of_nvidia_with_a_recent_driver_gets_the_gpu_tier()
    {
        var report = HardwareTier.Choose("NVIDIA GeForce RTX 3060 Laptop GPU", 6144, 13040, 16 * 1024);
        Assert.Equal("gpu", report.Tier);
        Assert.Equal(HardwareTier.SmallCpuModel, report.CpuModelFile);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("NVIDIA GeForce GTX 1650", 4096L, 13040)]
    [InlineData("NVIDIA GeForce RTX 3060", 6144L, 12080)]
    public void Everything_else_gets_the_cpu_tier(string? gpu, long? vram, int? driver) =>
        Assert.Equal("cpu", HardwareTier.Choose(gpu, vram, driver, 16 * 1024).Tier);

    [Fact]
    public void Less_memory_means_the_smaller_processor_model()
    {
        Assert.Equal(HardwareTier.LargeCpuModel, HardwareTier.Choose(null, null, null, 16 * 1024).CpuModelFile);
        Assert.Equal(HardwareTier.SmallCpuModel, HardwareTier.Choose(null, null, null, 8 * 1024).CpuModelFile);
    }

    [Fact]
    public void The_cpu_tier_can_be_forced_for_testing() =>
        Assert.Equal("cpu", HardwareTier.Choose("NVIDIA GeForce RTX 4090", 24564, 13040, 64 * 1024, "cpu").Tier);
}

public sealed class ModelAssetTests
{
    [Fact]
    public void Every_download_is_https_from_github_or_hugging_face_with_a_size_and_sha256()
    {
        foreach (var asset in ModelAssets.All)
        {
            var uri = new Uri(asset.Url);
            Assert.Equal("https", uri.Scheme);
            Assert.Contains(uri.Host, new[] { "github.com", "huggingface.co" });
            Assert.Matches("^[0-9a-f]{64}$", asset.Sha256);
            Assert.True(asset.Bytes > 0);
            Assert.DoesNotContain("..", asset.Target, StringComparison.Ordinal);
            Assert.False(Path.IsPathRooted(asset.Check));
        }
    }

    [Fact]
    public void Hugging_face_files_are_pinned_to_a_commit() =>
        Assert.All(ModelAssets.All.Where(a => a.Url.Contains("huggingface.co", StringComparison.Ordinal)), a => Assert.Matches("/resolve/[0-9a-f]{40}/", a.Url));

    [Fact]
    public void Each_tier_gets_its_own_build_and_models_and_everyone_gets_the_voice()
    {
        var gpu = ModelAssets.For("gpu", HardwareTier.SmallCpuModel).Select(a => a.Id).ToList();
        Assert.Contains("qwen-4b", gpu);
        Assert.Contains("qwen-0.8b", gpu);
        Assert.Contains("llama-cudart", gpu);
        Assert.DoesNotContain("llama-cpu", gpu);
        Assert.DoesNotContain("qwen-2b", gpu);

        var cpu = ModelAssets.For("cpu", HardwareTier.LargeCpuModel).Select(a => a.Id).ToList();
        Assert.Contains("llama-cpu", cpu);
        Assert.Contains("qwen-2b", cpu);
        Assert.DoesNotContain("qwen-4b", cpu);
        Assert.DoesNotContain("qwen-0.8b", cpu);

        foreach (var voice in new[] { "parakeet", "supertonic", "silero" })
        {
            Assert.Contains(voice, gpu);
            Assert.Contains(voice, cpu);
        }
    }

    [Fact]
    public void The_wake_word_model_is_not_downloaded() =>
        Assert.DoesNotContain(ModelAssets.All, a => a.Url.Contains("wakeword", StringComparison.OrdinalIgnoreCase));
}

public sealed class ModelDownloaderTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("aldren-download-").FullName;
    private readonly RecordingAudit _audit = new();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public async Task A_file_matching_its_checksum_is_installed_and_recorded()
    {
        var content = RandomNumberGenerator.GetBytes(3_000_000);
        var asset = FileAsset(content, Sha(content));
        var server = new FakeServer(content);
        using var downloader = Downloader(server, asset);

        Assert.True(downloader.Start(_dir, [asset]));
        await downloader.WaitAsync();

        Assert.True(downloader.Progress.Done, downloader.Progress.Error);
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_dir, asset.Target)));
        Assert.Equal("download_model", Assert.Single(_audit.Records).Tool);
        Assert.False(Directory.Exists(Path.Combine(_dir, ".downloads")));
    }

    [Fact]
    public async Task A_file_with_the_wrong_checksum_is_deleted_and_not_installed()
    {
        var content = RandomNumberGenerator.GetBytes(100_000);
        var asset = FileAsset(content, Sha([1, 2, 3]));
        using var downloader = Downloader(new FakeServer(content), asset);

        downloader.Start(_dir, [asset]);
        await downloader.WaitAsync();

        Assert.False(downloader.Progress.Done);
        Assert.Contains("checksum", downloader.Progress.Error, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(_dir, asset.Target)));
        Assert.False(File.Exists(Path.Combine(_dir, ".downloads", asset.Id + ".part")));
        Assert.Empty(_audit.Records);
    }

    [Fact]
    public async Task An_interrupted_download_carries_on_where_it_stopped()
    {
        var content = RandomNumberGenerator.GetBytes(2_500_000);
        var asset = FileAsset(content, Sha(content));
        Directory.CreateDirectory(Path.Combine(_dir, ".downloads"));
        await File.WriteAllBytesAsync(Path.Combine(_dir, ".downloads", asset.Id + ".part"), content[..1_000_000]);
        var server = new FakeServer(content);
        using var downloader = Downloader(server, asset);

        downloader.Start(_dir, [asset]);
        await downloader.WaitAsync();

        Assert.True(downloader.Progress.Done, downloader.Progress.Error);
        Assert.Equal(1_000_000, server.RangeFrom);
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_dir, asset.Target)));
    }

    [Fact]
    public async Task A_zip_unpacks_into_its_folder()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            await using var entry = zip.CreateEntry("llama-server.exe").Open();
            await entry.WriteAsync("not really a program"u8.ToArray());
        }

        var content = buffer.ToArray();
        var asset = new ModelAsset("test-zip", "Test build", "https://github.com/test/build.zip", content.Length, Sha(content),
            AssetKind.Zip, @"tools\test", @"tools\test\llama-server.exe", ["all"]);
        using var downloader = Downloader(new FakeServer(content), asset);

        downloader.Start(_dir, [asset]);
        await downloader.WaitAsync();

        Assert.True(downloader.Progress.Done, downloader.Progress.Error);
        Assert.True(File.Exists(Path.Combine(_dir, asset.Check)));
    }

    [Fact]
    public void Only_setups_own_addresses_are_fetched()
    {
        var asset = FileAsset([1], Sha([1]));
        using var downloader = new ModelDownloader(_audit, TimeProvider.System, NullLogger<ModelDownloader>.Instance, new FakeServer([1]));
        Assert.Throws<InvalidOperationException>(() => downloader.Start(_dir, [asset]));
    }

    [Fact]
    public async Task What_is_already_there_is_not_downloaded_again()
    {
        var content = RandomNumberGenerator.GetBytes(1000);
        var asset = FileAsset(content, Sha(content));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_dir, asset.Check))!);
        await File.WriteAllBytesAsync(Path.Combine(_dir, asset.Check), content);
        var server = new FakeServer(content);
        using var downloader = Downloader(server, asset);

        downloader.Start(_dir, [asset]);
        await downloader.WaitAsync();

        Assert.True(downloader.Progress.Done);
        Assert.Equal(0, server.Requests);
    }

    private ModelDownloader Downloader(HttpMessageHandler server, ModelAsset asset) =>
        new(_audit, TimeProvider.System, NullLogger<ModelDownloader>.Instance, server, new HashSet<string> { asset.Url });

    private static ModelAsset FileAsset(byte[] content, string sha) =>
        new("test-file", "Test model", "https://huggingface.co/test/model.gguf", content.Length, sha, AssetKind.File,
            @"models\test\model.gguf", @"models\test\model.gguf", ["all"]);

    private static string Sha(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>Serves one file, honouring a Range request the way GitHub and Hugging Face do.</summary>
    private sealed class FakeServer(byte[] content) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        public long? RangeFrom { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            RangeFrom = request.Headers.Range?.Ranges.First().From;
            var from = (int)(RangeFrom ?? 0);
            return Task.FromResult(new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(content, from, content.Length - from),
            });
        }
    }

    private sealed class RecordingAudit : IAuditLog
    {
        public List<AuditRecord> Records { get; } = [];

        public Task<long> AppendAsync(AuditRecord record, CancellationToken ct)
        {
            Records.Add(record);
            return Task.FromResult((long)Records.Count);
        }

        public Task<IReadOnlyList<AuditEntry>> QueryAsync(AuditQuery query, CancellationToken ct) => Task.FromResult<IReadOnlyList<AuditEntry>>([]);

        public Task<int> PruneAsync(DateTimeOffset olderThan, CancellationToken ct) => Task.FromResult(0);
    }
}
