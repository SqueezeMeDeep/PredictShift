## PredictShift 0.3.0 beta for OBS Studio

Run Twitch predictions from your OBS dock. Start a saved question with a click or push-to-talk, follow the live Channel Points split, and settle the round without leaving your game.

### [Download PredictShift for Windows](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.3.0/PredictShift-0.3.0-Setup-x64.exe)

**Most people only need the Setup EXE.** This unsigned beta targets OBS Studio 33.0.3 on 64-bit Windows with OBS Browser and .NET Framework 4.8. Only run a download you trust. The manual ZIP and SHA-256 checksums are optional.

1. Close OBS and run the installer. You can install over the earlier practice or Twitch version.
2. Reopen OBS. If the dock is hidden, choose **Docks → PredictShift**.
3. Click **Sign in with Twitch** above the presets. Approve as the broadcaster and verify the @username in the dock.
4. Start a preset, or hold **F8**, say **“win game”**, and release. Look for **Open on Twitch**. Change the key in the gear menu.

**Practice first** by opening Settings while signed out and selecting **Practice offline with sample points**. Demo rounds stay local.

> Saying **“resolve yes”**, **“resolve no”** or **“resolve option three”** while holding push-to-talk immediately settles the round on release. For a confirmation step, use the dock buttons. Refunds always need confirmation.

### New in 0.3.0

- Create presets with 2–10 custom answers. The dock displays each option’s number, percentage and Channel Points in a fixed order.
- Pick up an active prediction from Twitch, including one started by a moderator. Click a winner to review the payout or hold push-to-talk and say the option number in a full command.
- Choose English, Spanish, French, German or Brazilian Portuguese in Settings. The microphone button shows the phrases. Voice requires a compatible Windows speech recognizer. Buttons stay available without it.
- Keep your saved presets and push-to-talk binding when updating. A change to the round or answer order invalidates unconfirmed selections.

### Verification and limits

Automated checks use simulated Twitch responses, recognized command text and browser interactions. The upgrade check exercises the packaged managed plugin with a saved 0.2.3 profile. Test the installer in Windows OBS with a real microphone and a test channel before using live payouts. This build supports one active prediction per channel.

[Setup and screenshots](https://github.com/SqueezeMeDeep/PredictShift#install) · [Voice commands](https://github.com/SqueezeMeDeep/PredictShift#run-a-prediction) · [Troubleshooting](https://github.com/SqueezeMeDeep/PredictShift#troubleshooting) · [Report a problem](https://github.com/SqueezeMeDeep/PredictShift/issues/new/choose)

[GPL-2.0-or-later](https://github.com/SqueezeMeDeep/PredictShift/blob/v0.3.0/LICENSE) · [Corresponding source](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.0)
