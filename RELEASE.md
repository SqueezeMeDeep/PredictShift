## PredictShift 0.2.3 beta for OBS Studio

Run Twitch predictions from your OBS dock. Start a saved question with a click or push-to-talk, follow the live Channel Points split, and settle the round without leaving your game.

### [Download PredictShift for Windows](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.2.3/PredictShift-0.2.3-Setup-x64.exe)

**Most people only need the Setup EXE.** This unsigned beta targets OBS Studio 33.0.3 on 64-bit Windows with OBS Browser and .NET Framework 4.8. Only run a download you trust. The manual ZIP and SHA-256 checksums are optional.

1. Close OBS and run the installer. You can install over the earlier practice or Twitch version.
2. Reopen OBS. If the dock is hidden, choose **Docks → PredictShift**.
3. Click **Sign in with Twitch** above the presets. Approve as the broadcaster and verify the @username in the dock.
4. Start a preset, or hold **F8**, say **“win game”**, and release. Look for **Open on Twitch**. Change the key in the gear menu.

**Practice first** by opening Settings while signed out and selecting **Practice offline with sample points**. Demo rounds stay local.

> Saying **“resolve yes”** or **“resolve no”** while holding push-to-talk immediately settles the round on release. For a confirmation step, use the dock buttons. Refunds always need confirmation.

### What's included

- Editable Yes/No presets with a custom voice phrase and voting timer.
- Live Channel Points split, viewer count, early lock, refunds, history and optional auto-repeat.
- Local English voice recognition, configurable push-to-talk and optional action hotkeys for Stream Deck.
- Sign-in directly above the presets. Once connected, the dock shows the verified Twitch username. A shortcut can no longer start a demo while signed out unless you choose practice.

### Verification and limits

A streamer confirmed the end-to-end flow on Twitch. Automated checks covered simulated Twitch requests, voice commands, sign-in, practice, shortcut conflicts and dock layout. The managed DLL rebuilt from this source matched the tested installer byte for byte. The Windows ZIP contains the same plugin DLLs as the installer.

This beta supports one Yes/No prediction at a time. Live rounds require a Twitch channel with Channel Points Predictions enabled. Use Twitch Stream Manager to finish a round if the dock disconnects. The manual installation path has not been tested in a second Windows environment.

[Setup and screenshots](https://github.com/SqueezeMeDeep/PredictShift#install) · [Voice commands](https://github.com/SqueezeMeDeep/PredictShift#run-a-prediction) · [Troubleshooting](https://github.com/SqueezeMeDeep/PredictShift#troubleshooting) · [Report a problem](https://github.com/SqueezeMeDeep/PredictShift/issues/new/choose)

**Installer SHA-256**

```text
6069aa29adca51c8525b46dac852a9d03abc26125a168f00dd4d7d7e1b8a62ac
```

[GPL-2.0-or-later](https://github.com/SqueezeMeDeep/PredictShift/blob/v0.2.3/LICENSE) · [Corresponding source](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.2.3)
