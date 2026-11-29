# Dependencies

Direct packages of the Phase 1 solution (`src/` and its tests). Versions for `src/` are set in `src/Directory.Packages.props`; test projects pin theirs in their project files. Every project under `src/` and `tests/` commits a `packages.lock.json` and restores in locked mode, so the exact version and SHA-512 of every package, transitive ones included, are in those lock files.

| Package | Version | Licence | Used by | Purpose |
|---|---|---|---|---|
| Microsoft.Extensions.Hosting | 10.0.14 | MIT | Core, App | Generic host, DI, configuration, logging |
| Microsoft.Win32.SystemEvents | 10.0.14 | MIT | Core | Logoff and shutdown notifications |
| Serilog | 4.4.0 | Apache-2.0 | Common | Structured logging |
| Serilog.Extensions.Hosting | 10.0.0 | Apache-2.0 | Common | Serilog in the generic host |
| Serilog.Sinks.File | 7.0.0 | Apache-2.0 | Common | Rolling log files |
| Serilog.Formatting.Compact | 3.0.0 | Apache-2.0 | Common | Compact JSON log format |
| StreamJsonRpc | 2.26.150 | MIT | Contracts | IPC between Core and the App (ADR-0003) |
| Microsoft.Data.Sqlite | 10.0.14 | MIT | Security | Audit log in `aldren.db` |
| Microsoft.Extensions.Logging.Abstractions | 10.0.14 | MIT | Security | Logging from the Tool Gateway |
| Microsoft.Windows.CsWin32 | 0.3.367 | MIT | Security, Core, App (build only) | Generated Win32 declarations |
| Microsoft.WindowsAppSDK | 2.6.4 | MIT | App | WinUI 3 (self-contained) |
| Microsoft.Windows.SDK.BuildTools | 10.0.28000.2957 | MIT | App | Windows SDK build tools |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.0 | MIT | tests | Fake clock |
| xunit | 2.9.3 | Apache-2.0 | tests | Test framework |
| xunit.runner.visualstudio | 3.1.4 | Apache-2.0 | tests | Test runner |
| Microsoft.NET.Test.Sdk | 17.14.1 | MIT | tests | Test host |
| coverlet.collector | 6.0.4 | MIT | tests | Coverage |
| NAudio | 3.3.0 | MIT | Voice | Microphone capture (WASAPI), playback, audio-session ducking |
| org.k2fsa.sherpa.onnx | 2.0.1 | Apache-2.0 | Voice | Silero VAD, Parakeet speech recognition, Supertonic speech; ships onnxruntime.dll 1.28.2 |
| Microsoft.ML.OnnxRuntime.Managed | 1.28.0 | MIT | Voice | Wake-word feature models (openWakeWord); uses the onnxruntime.dll above. Added 2026-11-08 with your approval; lock hash `4ecKjwAS…1UlA==` |
| FlaUI.UIA3 | 5.0.0 | MIT | Perception | UI Automation snapshots and control actions (Phase 5; lock hash `s1Yy1RsRJ0OX…`) |
| PdfPig | 0.1.16 | Apache-2.0 | Windows (files) | Reading PDFs locally (`qQcbsNMYVY+K…`) |
| DocumentFormat.OpenXml | 3.5.1 | MIT | Windows (files) | Reading DOCX locally (`zxdOf5VVCe/u…`) |
| System.Data.OleDb | 10.0.14 | MIT | Windows (files) | Read-only queries to the Windows Search index (`xYI6L1KwgZMk…`) |
| AngleSharp | 1.10.0 | MIT | Research | Extracting the main text of fetched web pages (Phase 6; `jibGB16fKOT+…`) |
| Google.Apis.Auth | 1.78.0 | Apache-2.0 | Integrations.Google | OAuth for your own Google client; token kept in Credential Manager (Phase 7; `C+Jzd1tTqZ3/…`, nupkg SHA-256 `e37ffa5aac6fe4fcea3348f2833a16cb35bb8353b875adc01056524a1c37b6ee`) |
| Google.Apis.Calendar.v3 | 1.78.0.4285 | Apache-2.0 | Integrations.Google | Calendar agenda, create, delete (Phase 7; `6OzXfEYUzZz7…`, SHA-256 `2fa670248dc1a1bc7355ac8de96c0e1b8b2904bc3f786064ebf3a1d5d22bda1a`) |
| Google.Apis.Drive.v3 | 1.78.0.4313 | Apache-2.0 | Integrations.Google | Drive search, download, upload, rename (Phase 7; `aQ6ZvjFdEKQH…`, SHA-256 `1616cf52cbd034433e0eb193ee6ff3fba2a6889bfdb2965530d676b2f10ef535`) |
| Velopack | 1.2.161 | MIT | Core | Install, update and uninstall hooks (Phase 9; `OpHNacIumnkh…`, SHA-256 `d57275692b299751a12ee3e18283b5f7fe3e55339f96b1623345da095dc484ed`) |

Outside NuGet (Phase 6): portable Node.js 24.22.2 LTS for win-x64 in `E:\AldrenData\gateway\node-v24.22.2-win-x64`, SHA-256 `ca1bff5d8ead13c9f2ea404a176db46bd430704d5b5113734049fa365e7799e2` (nodejs.org SHASUMS256.txt), running the pinned FreeLLMAPI 0.16.14 in `E:\AldrenData\gateway\freellmapi-0.16.14`.

Outside the solution (Phase 9): the Velopack CLI `vpk` 1.2.161, a .NET tool in `E:\AldrenData\tools\vpk` (nupkg SHA-256 `ac9be73846d9a7a76483f8684abd1503cd50703b992727429dcdc045589c5e08`), used only by `tools\release\pack.ps1`. The Chrome extension in `extensions/chrome` has no third-party code.

## Downloaded by first-run setup (Phase 10)

Fetched on the user's PC only after a click on Download, from the URLs in `src/Aldren.Core/Setup/ModelAssets.cs`, and checked against these sizes and SHA-256 values (published by GitHub and Hugging Face) before anything is unpacked ([ADR-0015](decisions/0015-release-and-first-run-setup.md)). They're the files this laptop runs, except Parakeet: upstream re-uploaded that archive after Phase 0 (this laptop's copy has SHA-256 `5793d0fd397c5778d2cf2126994d58e9d56b1be7c04d13c7a15bb1b4eafb16bf`). Its model files differ, but on 2026-11-29 both gave the same transcripts on the archive's four test recordings.

| Asset | Version | Bytes | SHA-256 | Source | Licence | Tier |
|---|---|---|---|---|---|---|
| llama.cpp, CUDA 13.4 build | b12023 | 165,156,949 | `394ca33a4e7636dc732076c0ecef312761984df0bf9594b1076cfd5808d4df66` | github.com/ggml-org/llama.cpp releases | MIT | GPU |
| CUDA runtime for llama.cpp | b12023 (CUDA 13.4) | 423,535,356 | `738f8c251ac22b70c3ae6f83a10cf222725df0395246a2cf58f32bdb85fbe668` | same release | NVIDIA CUDA runtime redistributable, as shipped by llama.cpp | GPU |
| llama.cpp, CPU build | b12023 | 24,575,073 | `d0cc4b92c204a08e2511a2a54857b693044cee6082a3953b90f089f721a799e9` | same release | MIT | CPU |
| Qwen3.5-4B Q4_K_M | unsloth/Qwen3.5-4B-GGUF @ `e87f1764` | 2,740,937,888 | `00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4` | Hugging Face | Apache-2.0 | GPU |
| Qwen3.5-4B vision projector (F16) | same commit | 672,423,616 | `cd88edcf8d031894960bb0c9c5b9b7e1fea6ebee02b9f7ce925a00d12891f864` | Hugging Face | Apache-2.0 | GPU |
| Qwen3.5-0.8B Q4_K_M | unsloth/Qwen3.5-0.8B-GGUF @ `6ab46149` | 532,517,120 | `bd258782e35f7f458f8aced1adc053e6e92e89bc735ba3be89d38a06121dc517` | Hugging Face | Apache-2.0 | GPU (fallback); CPU below 12 GB RAM |
| Qwen3.5-2B Q4_K_M | unsloth/Qwen3.5-2B-GGUF @ `f6d5376b` | 1,280,835,840 | `aaf42c8b7c3cab2bf3d69c355048d4a0ee9973d48f16c731c0520ee914699223` | Hugging Face | Apache-2.0 | CPU, 12 GB RAM or more |
| Parakeet TDT 0.6B v3 int8 (speech recognition) | sherpa-onnx asr-models | 487,211,443 | `1495e91b59d7fc53ddca91f3431758ec99f8fa253fdb0e1e851be0f72b14b0f9` | github.com/k2-fsa/sherpa-onnx releases | CC-BY-4.0 (NVIDIA) | all |
| Supertonic 3 int8 (voice) | sherpa-onnx tts-models, 2026-05-11 | 128,774,318 | `82fa96f91c4ef8abaae3a14a3f4153facf88bed821d1f7331cec2700f432c427` | github.com/k2-fsa/sherpa-onnx releases | Model OpenRAIL-M, code MIT (Supertone) | all |
| Silero VAD | sherpa-onnx asr-models | 643,854 | `9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6` | github.com/k2-fsa/sherpa-onnx releases | MIT | all |

Not downloaded: the wake-word model (trained with the developer's recordings), the 9B model and the cloud gateway.

Notable transitive packages: the Microsoft.Extensions 10.0.14 family, Serilog.Extensions.Logging 10.0.0, SQLitePCLRaw 2.1.13 (native SQLite), MessagePack, Nerdbank.MessagePack, Nerdbank.Streams, Newtonsoft.Json, Microsoft.VisualStudio.Threading and Microsoft.VisualStudio.Validation (via StreamJsonRpc), and CsWin32's Win32 metadata packages (build only).

After changing a reference, run `dotnet restore ALDREN.sln --force-evaluate` and commit the updated lock files.
