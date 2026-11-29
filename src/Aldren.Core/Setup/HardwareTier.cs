using System.Runtime.InteropServices;
using Aldren.Inference;

namespace Aldren.Core.Setup;

/// <param name="Tier">"gpu" or "cpu".</param>
/// <param name="Reason">One sentence for setup and Settings: why this tier.</param>
/// <param name="CpuModelFile">The CPU model under the model folder: the 2B on a CPU-tier PC with enough RAM, otherwise the 0.8B.</param>
public sealed record HardwareReport(string Tier, string Reason, string CpuModelFile);

/// <summary>Which llama.cpp build and models suit this PC (Phase 10): NVIDIA with 6 GB and a recent driver, or the CPU.</summary>
public static partial class HardwareTier
{
    public const string SmallCpuModel = @"models\qwen3.5-0.8b\Qwen3.5-0.8B-Q4_K_M.gguf";
    public const string LargeCpuModel = @"models\qwen3.5-2b\Qwen3.5-2B-Q4_K_M.gguf";

    /// <summary>A 6 GB card reports about 6,144 MiB; the 4B with its projector needs about 3.9 GB of it.</summary>
    public const long MinVramMiB = 5800;

    /// <summary>The GPU build is CUDA 13.4, so the driver must support 13.4 or later.</summary>
    public const int MinCudaDriver = 13040;

    /// <summary>12 GB of RAM shows as a little less once Windows reserves its share.</summary>
    public const long LargeCpuModelRamMiB = 11 * 1024;

    /// <summary>For trying the CPU tier on an NVIDIA PC: <c>ALDREN_FORCE_TIER=cpu</c>.</summary>
    public const string ForceVariable = "ALDREN_FORCE_TIER";

    public static HardwareReport Choose(string? gpuName, long? vramMiB, int? cudaDriver, long ramMiB, string? forced = null)
    {
        var cpuModel = ramMiB >= LargeCpuModelRamMiB ? LargeCpuModel : SmallCpuModel;
        var processor = ramMiB >= LargeCpuModelRamMiB ? "a smaller model (2B) runs on the processor" : "a small model (0.8B) runs on the processor";
        if (forced == "cpu")
        {
            return new HardwareReport("cpu", $"The CPU tier was chosen for testing: {processor}.", cpuModel);
        }

        if (vramMiB is not { } vram || gpuName is null)
        {
            return new HardwareReport("cpu", $"No NVIDIA graphics card found, so {processor}.", cpuModel);
        }

        var gigabytes = Math.Round(vram / 1024.0);
        if (vram < MinVramMiB)
        {
            return new HardwareReport("cpu", $"{gpuName} has {gigabytes} GB; the full model needs 6 GB, so {processor}.", cpuModel);
        }

        if (cudaDriver is not { } driver || driver < MinCudaDriver)
        {
            var supported = cudaDriver is { } d ? $"{d / 1000}.{d % 1000 / 10}" : "an unknown version";
            return new HardwareReport(
                "cpu",
                $"{gpuName}'s driver supports CUDA {supported} and ALDREN's GPU build needs 13.4. Update the NVIDIA driver and run setup again; until then {processor}.",
                cpuModel);
        }

        return new HardwareReport("gpu", $"{gpuName} with {gigabytes} GB: the full model (Qwen3.5 4B) runs on the graphics card.", SmallCpuModel);
    }

    public static HardwareReport Detect() =>
        Choose(Nvml.Name(), Nvml.TotalMiB(), Nvml.CudaDriverVersion(), TotalRamMiB(), Environment.GetEnvironmentVariable(ForceVariable));

    public static long TotalRamMiB()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? (long)(status.TotalPhys / (1024 * 1024)) : 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
