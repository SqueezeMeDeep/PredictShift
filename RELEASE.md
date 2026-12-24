[**Download PredictShift 0.3.0 for Windows**](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.3.0/PredictShift-0.3.0-Setup-x64.exe) · OBS Studio 33 · Windows x64 · Unsigned beta

## ✨ What's New

- **Give chat up to 10 choices.** Open **New preset → Add answer** to create a prediction with 2–10 answers. You can also manage a prediction a mod started on Twitch.
- **Say “resolve option three”** to pay out the third answer. The numbers stay in the same order as votes come in.
- **Choose your language** in **Settings → Language**. Spanish, French, German and Brazilian Portuguese join English for the dock, starter presets and voice commands.

## 🐛 Bug Fixes

- If Twitch changes the answers or their order, PredictShift clears any pending winner so you can review the new choices before paying out.
- The dock can open and accept clicks and hotkeys even when the Windows speech component is missing.

## ⚡ Improvements

- Each custom answer shows its share of Channel Points and its point total. Yes/No rounds keep the blue and pink bar.
- Custom voice shortcuts accept accented letters. Your own questions and answers stay as written when you switch languages.
- Upgrading from 0.2.3 keeps your saved presets and push-to-talk key.

## ⚠️ Known Issues

- Voice commands require a compatible Windows speech recognizer for the selected language. If it’s missing, use the dock buttons or install the recognizer and restart OBS.
- Auto-repeat only works for predictions started in PredictShift. The dock handles one active prediction at a time.
- Automated tests used simulated Twitch responses. Live payouts and microphone recognition in Windows OBS still need testing.

## 📥 Installation Instructions

1. Close OBS and run the [Windows installer](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.3.0/PredictShift-0.3.0-Setup-x64.exe) over any previous version. This build targets OBS 33.0.3 with OBS Browser and .NET Framework 4.8.
2. Reopen OBS. If the dock is hidden, select **Docks → PredictShift**. To try it while signed out, choose **Settings → Practice offline with sample points**.
3. Click **Sign in with Twitch** above the presets and verify your broadcaster username. Start a preset and look for **Open on Twitch**.

> **Voice payouts are immediate.** Hold your push-to-talk key (default **F8**), say **“resolve yes”**, **“resolve no”** or **“resolve option three”** and release. Use the dock buttons to review a winner before confirming. Refunds always require confirmation.

[Setup guide](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.0#install) · [Voice commands](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.0#custom-predictions-and-languages) · [Troubleshooting](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.0#troubleshooting) · [Report a bug](https://github.com/SqueezeMeDeep/PredictShift/issues/new/choose) · [Source](https://github.com/SqueezeMeDeep/PredictShift/tree/v0.3.0) · [GPL-2.0-or-later](https://github.com/SqueezeMeDeep/PredictShift/blob/v0.3.0/LICENSE)
