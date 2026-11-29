namespace Aldren.Core.Setup;

public enum AssetKind
{
    File,
    Zip,
    TarBz2,
}

/// <param name="Target">A file's path under the model folder, or the folder an archive unpacks into.</param>
/// <param name="Check">A file under the model folder that exists once the asset is in place.</param>
/// <param name="Tiers">"gpu", "cpu" and "all" for everyone; "cpu-model" assets are picked by <see cref="HardwareReport.CpuModelFile"/>.</param>
public sealed record ModelAsset(string Id, string Title, string Url, long Bytes, string Sha256, AssetKind Kind, string Target, string Check, string[] Tiers);

/// <summary>
/// The only files first-run setup downloads (Phase 10, ADR-0015): the versions this laptop runs, from their upstream
/// releases, at fixed URLs (Hugging Face pinned to a commit) with sizes and SHA-256 published by GitHub and Hugging Face.
/// Recorded in docs/DEPENDENCIES.md. The wake-word model isn't here: it was trained on the developer's voice.
/// </summary>
public static class ModelAssets
{
    public static IReadOnlyList<ModelAsset> All { get; } =
    [
        new(
            "llama-cuda", "llama.cpp b12023 (GPU build)",
            "https://github.com/ggml-org/llama.cpp/releases/download/b12023/llama-b12023-bin-win-cuda-13.4-x64.zip",
            165_156_949, "394ca33a4e7636dc732076c0ecef312761984df0bf9594b1076cfd5808d4df66",
            AssetKind.Zip, @"tools\llama.cpp\b12023", @"tools\llama.cpp\b12023\llama-server.exe", ["gpu"]),
        new(
            "llama-cudart", "CUDA runtime for llama.cpp",
            "https://github.com/ggml-org/llama.cpp/releases/download/b12023/cudart-llama-bin-win-cuda-13.4-x64.zip",
            423_535_356, "738f8c251ac22b70c3ae6f83a10cf222725df0395246a2cf58f32bdb85fbe668",
            AssetKind.Zip, @"tools\llama.cpp\b12023", @"tools\llama.cpp\b12023\cudart64_13.dll", ["gpu"]),
        new(
            "llama-cpu", "llama.cpp b12023 (CPU build)",
            "https://github.com/ggml-org/llama.cpp/releases/download/b12023/llama-b12023-bin-win-cpu-x64.zip",
            24_575_073, "d0cc4b92c204a08e2511a2a54857b693044cee6082a3953b90f089f721a799e9",
            AssetKind.Zip, @"tools\llama.cpp\b12023-cpu", @"tools\llama.cpp\b12023-cpu\llama-server.exe", ["cpu"]),
        new(
            "qwen-4b", "Qwen3.5 4B (the main model)",
            "https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/Qwen3.5-4B-Q4_K_M.gguf",
            2_740_937_888, "00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4",
            AssetKind.File, @"models\qwen3.5-4b\Qwen3.5-4B-Q4_K_M.gguf", @"models\qwen3.5-4b\Qwen3.5-4B-Q4_K_M.gguf", ["gpu"]),
        new(
            "qwen-4b-vision", "Qwen3.5 4B vision (reads the screen)",
            "https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/e87f176479d0855a907a41277aca2f8ee7a09523/mmproj-F16.gguf",
            672_423_616, "cd88edcf8d031894960bb0c9c5b9b7e1fea6ebee02b9f7ce925a00d12891f864",
            AssetKind.File, @"models\qwen3.5-4b\mmproj-F16.gguf", @"models\qwen3.5-4b\mmproj-F16.gguf", ["gpu"]),
        new(
            "qwen-0.8b", "Qwen3.5 0.8B (the small model)",
            "https://huggingface.co/unsloth/Qwen3.5-0.8B-GGUF/resolve/6ab461498e2023f6e3c1baea90a8f0fe38ab64d0/Qwen3.5-0.8B-Q4_K_M.gguf",
            532_517_120, "bd258782e35f7f458f8aced1adc053e6e92e89bc735ba3be89d38a06121dc517",
            AssetKind.File, HardwareTier.SmallCpuModel, HardwareTier.SmallCpuModel, ["cpu-model"]),
        new(
            "qwen-2b", "Qwen3.5 2B (the processor model)",
            "https://huggingface.co/unsloth/Qwen3.5-2B-GGUF/resolve/f6d5376be1edb4d416d56da11e5397a961aca8ae/Qwen3.5-2B-Q4_K_M.gguf",
            1_280_835_840, "aaf42c8b7c3cab2bf3d69c355048d4a0ee9973d48f16c731c0520ee914699223",
            AssetKind.File, HardwareTier.LargeCpuModel, HardwareTier.LargeCpuModel, ["cpu-model"]),
        new(
            "parakeet", "Parakeet (speech recognition)",
            "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2",
            487_211_443, "1495e91b59d7fc53ddca91f3431758ec99f8fa253fdb0e1e851be0f72b14b0f9",
            AssetKind.TarBz2, @"voice\models", @"voice\models\sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8\encoder.int8.onnx", ["all"]),
        new(
            "supertonic", "Supertonic (ALDREN's voice)",
            "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/sherpa-onnx-supertonic-3-tts-int8-2026-05-11.tar.bz2",
            128_774_318, "82fa96f91c4ef8abaae3a14a3f4153facf88bed821d1f7331cec2700f432c427",
            AssetKind.TarBz2, @"voice\models", @"voice\models\sherpa-onnx-supertonic-3-tts-int8-2026-05-11\vocoder.int8.onnx", ["all"]),
        new(
            "silero", "Silero VAD (hears when you stop talking)",
            "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx",
            643_854, "9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6",
            AssetKind.File, @"voice\models\silero_vad.onnx", @"voice\models\silero_vad.onnx", ["all"]),
    ];

    /// <summary>What a PC of this tier needs: the tier's build and models, the CPU model it uses, and the voice models.</summary>
    public static IReadOnlyList<ModelAsset> For(string tier, string cpuModelFile) =>
        All.Where(a => a.Tiers.Contains(tier) || a.Tiers.Contains("all") || (a.Tiers.Contains("cpu-model") && a.Check == cpuModelFile)).ToList();

    public static bool IsListed(string url) => All.Any(a => a.Url == url);
}
