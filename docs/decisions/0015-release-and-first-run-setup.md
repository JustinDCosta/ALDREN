# ADR-0015: Release package, model folder and first-run setup

**Status:** Accepted (2026-11-29), with the Phase 10 plan ([plans/phase-10.md](../plans/phase-10.md)).

**Context.** Until Phase 10, ALDREN ran only on this laptop: models in a hard-coded `E:\AldrenData`, the .NET runtime installed by hand, and every model put in place by hand. The goal is a package anyone with Windows 11 can install and set up without admin rights.

**Decision.**
- **Installer:** Velopack, per user, package ID `AldrenApp`. Velopack installs to `%LOCALAPPDATA%\<ID>` and deletes that folder on uninstall, so the earlier ID `Aldren` would have deleted ALDREN's database and logs in `%LOCALAPPDATA%\Aldren`. Settings, database, logs and models live outside the install folder, so they survive uninstalling.
- **Self-contained .NET:** the package bundles the runtime (about 150 MB instead of 78 MB), so Setup never installs one and never shows a UAC prompt, in line with "ALDREN never asks for admin rights".
- **Model folder:** `ALDREN_DATA_ROOT`, then the folder chosen in setup (`setup.modelFolder` in settings), then `%LOCALAPPDATA%\Aldren\Models`. Settings schema 5. Migrating from schema 4 marks setup as done and keeps `E:\AldrenData` when it exists, so this laptop carries on unchanged.
- **Hardware tiers:** NVIDIA with at least 6 GB and a driver supporting CUDA 13.4 gets the CUDA build and the 4B with vision. Every other PC gets the CPU build and the 2B (the 0.8B below 12 GB of RAM). `ALDREN_FORCE_TIER=cpu` forces the CPU tier for testing.
- **Downloads:** first-run setup downloads the files this laptop runs, from their upstream releases: llama.cpp from GitHub, Qwen from Hugging Face pinned to a commit, and the voice models from sherpa-onnx releases. This is a named exception to the egress rule:
  - only URLs compiled into `ModelAssets`;
  - plain GETs with no cookies or credentials;
  - each file checked against its published size and SHA-256 before it's unpacked;
  - only after a click;
  - every file listed in Activity history.

  The `.tar.bz2` voice archives are unpacked by Windows' own `tar.exe` with fixed arguments (no shell; .NET has no bzip2 reader). It refuses entries with `..` or absolute paths.
- **Wake word:** not in the download. Model 4 was trained with the developer's recordings and is tuned to that voice, so a fresh install offers push-to-talk, and the wake-word switch explains why it's off.
- **Updates:** Velopack's GitHub source reads the releases of the public repository, two minutes after start, only in an installed copy, and only while "check for updates" is on. This is another named egress exception: one address, nothing personal sent, and recorded in Activity history. A downloaded update installs when you choose "Restart to install"; the App quits first so its files can be replaced. Uploading a release is a separate script, run only with the developer's OK.
- **Restart after setup:** a new model folder and new models take effect by restarting Core. The App stays open, relaunches Core and is adopted by it, so the setup window carries on.

**Consequences.** ALDREN can be installed on other PCs, and new installs get the files that were tested here. One exception: upstream re-uploaded the Parakeet archive after Phase 0, so new installs get that newer upload; on its four test recordings it gives the same transcripts as the earlier one. The installer is unsigned until there's a code-signing certificate, so SmartScreen warns on first run. The CPU tier ran here in the forced test mode, not on real non-NVIDIA hardware, and its screen reading still needs a fallback for the missing vision model.
