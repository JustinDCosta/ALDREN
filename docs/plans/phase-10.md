# Phase 10 plan: Release package and first-run setup

Status: approved 2026-11-29 with these choices: any Windows 11 PC (the NVIDIA tier first, then the CPU tier); the wake-word model left out of the public package; releases on GitHub Releases with in-app updates, each upload with your OK.

Goal: a Setup.exe that anyone with Windows 11 (x64) can run without admin rights. On first launch, ALDREN walks through a short setup (your name, where models go, the downloads, voice and hotkeys), then offers a few how-tos you can skip.

Build order: the NVIDIA tier first (installer, data folder, setup, tour), then the CPU tier if you want other PCs supported.

## What changes

| Item | Download | Notes |
|---|---|---|
| Installer | none (Velopack 1.2.161 is already pinned) | Per-user Setup.exe for Windows 11 x64 (no ARM build), no admin, Start menu shortcut, uninstall from Windows Settings > Apps. .NET 10 is bundled (self-contained), so Setup never installs a runtime and never shows a UAC prompt. About 150 MB instead of 78 MB. Unsigned: SmartScreen shows "Windows protected your PC" (More info > Run anyway) until there's a code-signing certificate |
| Install folder | none | Velopack installs to `%LOCALAPPDATA%\{package ID}` and deletes that whole folder on uninstall ([docs](https://docs.velopack.io/integrating/uninstalling)). Today's ID `Aldren` would put the app in `%LOCALAPPDATA%\Aldren`, where ALDREN keeps its database and logs, so uninstalling would delete them. New ID: `AldrenApp` |
| Uninstall | none | Removes the app, its shortcut and its uninstall entry. Settings (`%APPDATA%\Aldren`), the database and logs (`%LOCALAPPDATA%\Aldren`) and the models (the chosen folder) stay. Settings > About lists the three folders for anyone who wants them gone |
| Data folder | none | No hard-coded `E:\AldrenData` any more. Order: `ALDREN_DATA_ROOT`, then the folder chosen in setup (saved in settings), then `%LOCALAPPDATA%\Aldren\Models`. This laptop keeps `E:\AldrenData`: existing settings migrate with it |
| Missing models | none | Core and the App already start without models (checked: with an empty model folder, Core started and the App connected, and nothing was logged about the missing files). New: Core reports which models are missing; until they're downloaded, chat and voice answer that setup hasn't finished, and fast commands keep working |
| First-run setup | none | A setup window in ALDREN's style that opens when there are no settings yet. Steps: (1) welcome: what ALDREN is and what stays on the PC; (2) your name and how ALDREN talks; (3) where models go, with free space and what's needed; (4) hardware check and downloads, with progress, resume and SHA-256 checks, or "Later"; (5) voice: push-to-talk hotkey, speak replies, and a "Try it" button that runs one push-to-talk turn (Windows' default microphone, as now; no microphone picker); (6) text hotkey, and Start with Windows, off unless you tick it; (7) optional connections: browser companion, Google and cloud, each "set up later in Settings". Settings > About > "Run setup again" (your copy already has settings, so it would never see setup otherwise) |
| How-tos | none | Six short cards after setup: summon ALDREN, talk to it, the conversation window, reminders and tasks, focus mode, and confirmations for risky actions. Next, Back and Skip all on every card; Settings > About > "Show the tour again" |
| Hardware tiers | none | NVIDIA with 6 GB VRAM or more: CUDA build, Qwen3.5-4B with its vision projector (as on this laptop). Second step, if you choose it: everything else gets the CPU build and Qwen3.5-2B (0.8B below 12 GB RAM), and screen understanding falls back to Windows OCR (new work: today it needs the vision model). Setup shows which tier it picked and why |
| Release script | none | `tools/release/pack.ps1`: self-contained publish, new package ID, icon, version and release notes, into `E:\AldrenData\releases`. Uploading anywhere is a separate step that needs your OK each time |

Not in this phase: downloading the 9B model or the cloud gateway from Settings (both stay as they are), a microphone picker, a Vulkan build for AMD and Intel GPUs.

## Downloads on the user's PC (only after they click Download in setup)

The files and versions this laptop uses (sources from the Phase 0 plan). Each gets its URL, size and SHA-256 recorded in DEPENDENCIES.md before the release and checked after download. Licences marked "to confirm" are checked against the model card before release:

| Asset | Download | Source | Licence | Who gets it |
|---|---|---|---|---|
| llama.cpp b12023, CUDA 13.4 build + CUDA runtime | 158 + 404 MB | github.com/ggml-org/llama.cpp releases | MIT | NVIDIA tier |
| Qwen3.5-4B Q4_K_M + vision projector (F16) | 2.55 + 0.63 GB | huggingface.co/unsloth/Qwen3.5-4B-GGUF | Apache-2.0 (to confirm) | NVIDIA tier |
| Qwen3.5-0.8B Q4_K_M (answers while a game holds the GPU) | 0.50 GB | huggingface.co/unsloth/Qwen3.5-0.8B-GGUF | Apache-2.0 (to confirm) | everyone |
| Parakeet TDT 0.6B v3 int8 (speech recognition) | 465 MB | sherpa-onnx releases (asr-models) | CC-BY-4.0 (to confirm) | everyone |
| Supertonic 3 int8 (ALDREN's voice) | ~140 MB | sherpa-onnx releases (tts-models) | to confirm | everyone |
| Silero VAD | 0.6 MB | sherpa-onnx releases (asr-models) | MIT | everyone |
| CPU tier only: llama.cpp b12023 CPU build, Qwen3.5-2B Q4_K_M | ~30 MB + 1.19 GB | the same release; huggingface.co/unsloth/Qwen3.5-2B-GGUF | MIT; Apache-2.0 (to confirm) | CPU tier |

Totals: about 5.2 GB on the NVIDIA tier, about 1.9 GB on the CPU tier (1.2 GB with the 0.8B).

## Downloads and the egress rule

Nothing leaves the PC except through the Cloud Policy Layer. The model downloader is a named exception, written into SECURITY.md and ARCHITECTURE:

- it only fetches URLs from a list compiled into the app;
- it only makes plain GETs, with no cookies, account or identifiers;
- every file is checked against its pinned SHA-256;
- it runs only after a click on Download;
- each download is listed in Activity history.

If you pick GitHub Releases, the update check follows the same rules, from one fixed URL, and can be switched off in Settings.

## System changes

On a user's PC, files only, all per user:

- the app in `%LOCALAPPDATA%\AldrenApp`, a Start menu shortcut and an uninstall entry under HKCU;
- settings in `%APPDATA%\Aldren`, the database and logs in `%LOCALAPPDATA%\Aldren`, models in the chosen folder;
- a Run entry under HKCU only if Start with Windows is ticked;
- browser native-messaging keys only on Settings > Browser > Connect, as now.

No admin rights, no firewall rules, nothing machine-wide.

On this laptop:

- the release build goes to `E:\AldrenData\releases`;
- for acceptance, Setup.exe is run once from your own terminal (my tool processes write to redirected folders). That adds `%LOCALAPPDATA%\AldrenApp`, a Start menu shortcut and an uninstall entry. Your development copy in `E:\AldrenData\dev\aldren` and your settings, database and models are untouched. Uninstalling afterwards removes the three again;
- the test setup copies the big files from `E:\AldrenData` into a test folder instead of downloading 5 GB again, and downloads one small real file (Silero VAD, 0.6 MB) to prove the download path.

## Decisions for you

1. **Who it's for:** any Windows 11 PC (NVIDIA first, then the CPU tier; the CPU tier can only be tried here in a forced test mode, not on real hardware), or only NVIDIA PCs like this one.
2. **Wake word in the public package:** leave it out (recommended: model 4 was trained with your 54 recordings and your background audio, and it's tuned to your voice), or include it. Push-to-talk works for everyone either way.
3. **Where it's published:** a local build only, which you share yourself (recommended for now), or GitHub Releases with in-app updates (each upload needs your OK).
4. Not blocking: the repository has no licence (installing is fine; reusing the code isn't allowed), and the installer is unsigned.

## Architecture and docs

ADR-0015 (release packaging, data folder, download exception, first-run setup), ARCHITECTURE (packaging and egress), SECURITY (the download exception), STATUS, DEPENDENCIES (asset pins), README (how to install), and an acceptance list (docs/acceptance/phase-10.md).

## Tests and acceptance

- Unit tests: data-folder order and settings migration (this laptop keeps `E:\AldrenData`), download checks (wrong SHA-256 refused, partial file resumed, only listed URLs), the missing-model state, tier choice from GPU, VRAM and RAM, and setup running once with Skip all ending the tour.
- On this laptop: build Setup.exe, install it from your terminal, start the installed copy with a test home so first-run setup appears without touching your settings, go through setup and the tour, and start your own copy normally to confirm nothing changed for you.
- Not testable here: other GPUs and a truly clean PC (Windows 11 Home has no Windows Sandbox).
