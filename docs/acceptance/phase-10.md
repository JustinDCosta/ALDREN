# Phase 10 acceptance: release package and first-run setup

Each step says what to do and what you should see. Steps 1–4 use the installer on this laptop and leave your own copy alone. Run them from a normal PowerShell window (not from inside another app), so Windows uses your real folders.

1. **Install.** Run `E:\AldrenData\releases\AldrenApp-win-Setup.exe`. No admin prompt appears. SmartScreen may warn about an unknown publisher (More info > Run anyway). Afterwards there's an ALDREN entry in the Start menu and in Windows Settings > Apps, and the app lives in `%LOCALAPPDATA%\AldrenApp`.
2. **Your copy carries on.** The installed ALDREN starts with your settings: no setup window, the tray icon appears, and Settings > About shows "Version 1.0.0", the model folder `E:\AldrenData` and the Updates card.
3. **First-run setup on a fresh profile.** Quit ALDREN (tray > Quit). In PowerShell, run `$env:ALDREN_HOME = 'E:\AldrenData\dev\fresh-home'`, then `& "$env:LOCALAPPDATA\AldrenApp\current\Aldren.Core.exe"`. The setup window opens. Go through it:
   - welcome;
   - your name;
   - the model folder (choose an empty folder to see the full download, or `E:\AldrenData` to download nothing);
   - Download, or Later;
   - voice ("Try it now" once the models are there);
   - hotkeys;
   - extras, then Finish.

   The six how-to cards follow; Skip tour closes them. Settings > Memory shows your name.
4. **Uninstall.** Windows Settings > Apps > ALDREN > Uninstall. `%LOCALAPPDATA%\AldrenApp` and the Start menu entry are gone. `%APPDATA%\Aldren`, `%LOCALAPPDATA%\Aldren` and `E:\AldrenData` are still there. Delete `E:\AldrenData\dev\fresh-home` if you made it in step 3.
5. **Updates (after a release is on GitHub).** In an installed copy, Settings > About > Check now says "ALDREN is up to date", or downloads a newer release and offers Restart to install. Activity history lists each check.
6. **Without models.** In a fresh profile where you chose Later, typing a question gets "My language model isn't downloaded yet…", and push-to-talk says the voice models aren't downloaded. Quick commands such as "what time is it" still answer.
