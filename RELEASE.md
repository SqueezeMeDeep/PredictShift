[**Download PredictShift 0.3.1 for Windows**](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.3.1/PredictShift-0.3.1-Setup-x64.exe) · OBS Studio 33 · Windows x64 · Unsigned beta

## ✨ What's New

- **Check for updates when OBS starts.** Open **Settings**, turn on **Notify me about new releases**, and click **Save settings**. PredictShift checks GitHub at most once a day while OBS is idle. Checks include betas and start off disabled.
- Use **Check for updates** any time, even with notifications off. Click **Download** to get the Windows installer, or dismiss the notice to skip just that version.

## 🐛 Bug Fixes

No separate bug fixes in this release.

## ⚡ Improvements

- Automatic notices wait until you finish streaming, recording or running a prediction. There are no pop-ups or automatic installs.
- All five dock languages include the update controls. Your existing presets and push-to-talk key carry over.
- The checker looks for a published Windows installer and keeps your Twitch credentials and prediction data out of the request.

## ⚠️ Known Issues

- Voice commands require a compatible Windows speech recognizer for the selected language. If it’s missing, use the dock buttons or install the recognizer and restart OBS.
- Auto-repeat only works for predictions started in PredictShift. The dock handles one active prediction at a time.
- Automated tests used simulated Twitch responses. Live payouts and microphone recognition in Windows OBS still need testing.

## 📥 Installation Instructions

1. Close OBS and run the [Windows installer](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.3.1/PredictShift-0.3.1-Setup-x64.exe) over any previous version. This build targets OBS 33.0.3 with OBS Browser and .NET Framework 4.8.
2. Reopen OBS. If the dock is hidden, select **Docks → PredictShift**. To try it while signed out, choose **Settings → Practice offline with sample points**.
3. Click **Sign in with Twitch** above the presets and verify your broadcaster username. Start a preset and look for **Open on Twitch**.
4. **Upgrading from 0.3.0 or earlier?** Install this beta manually once, then enable notifications in **Settings** to hear about future versions.

> **Voice payouts are immediate.** Hold your push-to-talk key (default **F8**), say **“resolve yes”**, **“resolve no”** or **“resolve option three”** and release. Use the dock buttons to review a winner before confirming. Refunds always require confirmation.

[Setup guide](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.1#install) · [Voice commands](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.1#custom-predictions-and-languages) · [Troubleshooting](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.1#troubleshooting) · [Report a bug](https://github.com/SqueezeMeDeep/PredictShift/issues/new/choose) · [Source](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.1) · [GPL-2.0-or-later](https://github.com/SqueezeMeDeep/PredictShift/blob/v0.3.1/LICENSE)
