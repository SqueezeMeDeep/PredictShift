# PredictShift for OBS Studio

Run Twitch Channel Points predictions without leaving your game or waiting for a mod. Hold **F8**, say **“win game”**, and release. Chat can vote on **“Will we win this game?”** for two minutes. When the match ends, say **“resolve yes”** or **“resolve no”** to pay out.

**Windows x64 · OBS Studio 33.0.3 · v0.2.3 beta**

### [Download PredictShift for Windows](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.2.3/PredictShift-0.2.3-Setup-x64.exe)

The **Setup EXE** is all you need. It adds the dock to OBS and includes the Twitch app registration. No extra app, custom dock URL or developer account is required. This beta is unsigned. Only run a copy you trust from the [official release](https://github.com/SqueezeMeDeep/PredictShift/releases/tag/v0.2.3).

<img src="docs/SignIn.png" width="31%" alt="Sign in with Twitch above the presets"> <img src="docs/Connected.png" width="31%" alt="Signed in on Twitch with four playable presets"> <img src="docs/Voting.png" width="31%" alt="Voting open with 68 percent of Channel Points on Yes and 32 percent on No">

*Sign in, pick a preset, and follow the vote. The screenshots use a sample channel and simulated totals.*

## Install

1. **Close OBS completely.** Use the standard 64-bit Windows installation of OBS Studio 33 with OBS Browser enabled and .NET Framework 4.8 or later. This build targets OBS 33.0.3.
2. **Run the installer** and approve the Windows administrator prompt. If you already use the earlier practice or Twitch plugin, install over it. Your presets and shortcuts carry over.
3. **Reopen OBS.** The dock appears automatically on first use. If hidden, select **Docks → PredictShift**.
4. **Click Sign in with Twitch** above the presets. Approve prediction management in your browser using the broadcaster account. If needed, enter the displayed code at [twitch.tv/activate](https://www.twitch.tv/activate). Keep that code off stream.
5. **Look for Signed in on Twitch** and check the @username. The play buttons now start real predictions on that channel.

Live predictions require a channel with [Twitch Channel Points Predictions](https://help.twitch.tv/s/article/channel-points-predictions?language=en_US) enabled. Signing in to OBS alone does not connect PredictShift.

**Want a dry run?** Before signing in, click the gear and choose **Practice offline with sample points**. If the dock says **Demo**, the numbers are simulated and nothing appears on Twitch. Signing in ends practice. Start a fresh prediction once your channel name appears.

<details>
<summary>Manual installation and file verification</summary>

Download the [Windows ZIP](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.2.3/PredictShift-0.2.3-Windows-x64.zip), extract it, then follow [MANUAL.txt](MANUAL.txt). Use just one installation method. GitHub's automatic source archives contain code only.

In PowerShell, run `Get-FileHash .\PredictShift-0.2.3-Setup-x64.exe -Algorithm SHA256` in the download folder and compare the result with [SHA256SUMS.txt](https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.2.3/SHA256SUMS.txt). Skip installation if the values differ.

</details>

## Run a prediction

Click **▶** next to a preset or hold your push-to-talk key for one phrase. Look for **Twitch accepted the prediction** and **Open on Twitch**. The blue and pink bar shows the share of **points** on each side. Viewer count is shown separately.

**Lock voting** closes entries early. Otherwise, the timer closes voting. You choose the winner when the outcome is known.

> **A spoken winner pays out immediately.** Releasing the key after a recognized “resolve yes” or “resolve no” closes voting if needed and settles that outcome. There is no second prompt. Use the dock buttons if you want a confirmation step.

| Hold the key and say | What happens |
| --- | --- |
| “Win game”, “ten kills”, “top five” or “survive spawn” | Starts the matching default preset |
| “Lock prediction” | Closes voting without picking a winner |
| “Resolve yes” or “resolve no” | Pays out the named outcome |
| “Refund prediction”, then “confirm refund” | Returns points to everyone. Use two separate presses within 15 seconds. |
| “Go back” | Cancels a pending manual choice or refund |
| “Stop repeat” | Stops automatic replays |

**Prefer clicks?** Click **Lock voting**, pick **Yes wins** or **No wins**, then **Confirm**. A refund also requires confirmation. **Auto-repeat** starts the same preset ten seconds after a win. A refund or connection error stops it.

## Make it yours

- **Presets** · Click a question to edit it or use **New preset**. Give it a question up to 45 characters, a voting window from 1 to 1,800 seconds and a unique English phrase up to 28 characters. Spell out numbers. Outcomes are Yes and No.
- **Push-to-talk** · Open the gear, select **Change key**, press a key or combination, then **Save settings**. Try **Ctrl+V**, **Mouse 4** or **Mouse 5**. Press **Esc** to cancel recording. Pick a shortcut you won't hit accidentally during a match.
- **Stream Deck** · In Settings, enable action hotkeys and expand **Keyboard and Stream Deck**. Map the same function keys to Hotkey actions in Stream Deck. The start action runs the first preset.
- **Two PCs** · Use the default Windows microphone and the push-to-talk key on the PC running OBS. Shortcuts work while the dock is hidden. The microphone icon shows available commands.

<details>
<summary>See the push-to-talk settings</summary>

<img src="docs/Bindings.png" width="320" alt="The push-to-talk key selector in Settings">

</details>

## Troubleshooting

| What you see | What to check |
| --- | --- |
| The dock is missing | Reopen OBS normally with third-party plugins and OBS Browser enabled. Choose **Docks → PredictShift**. Search the current OBS log for `[PredictShift]`. |
| Demo or 382 sample viewers | Choose **Sign in with Twitch** above the presets. If absent, check the gear for **0.2.3 · Twitch edition**. Install the release EXE over the offline build with OBS closed. |
| The wrong @username | Choose **Settings → Disconnect Twitch**. Switch accounts in your browser, then reconnect. |
| Nothing appears for viewers | Check the @username, the dock response and **Stream Manager → Manage Predictions**. Verify Channel Points are enabled before retrying. Only one prediction can run at a time. |
| A different prediction is running | Finish it on Twitch. This version controls two-outcome Yes/No predictions. |
| Voice commands are missed | Check the default Windows input, microphone access and the installed English speech pack. Hold the key for the full phrase, then release. Try a different key if another app uses it. |
| The connection dropped | Check Twitch before retrying a payout. You can finish an existing prediction in Stream Manager even if OBS is closed. |

[Report a problem](https://github.com/SqueezeMeDeep/PredictShift/issues/new/choose) with your OBS version, plugin version and the exact dock message. Leave out activation codes, tokens, private URLs, stream keys and personal information.

## Privacy and removal

PredictShift requests only `channel:manage:predictions`. It talks to Twitch for authorization and predictions. The dock connects to a local service on `127.0.0.1` with a random port and per-launch key. Windows recognizes English phrases locally. Each press captures up to eight seconds in memory. PredictShift does not save or upload recordings.

Windows protects settings, presets and Twitch tokens with DPAPI under `%LOCALAPPDATA%\PredictShift\plugin.dat`. History stays in memory for the session. The dock remembers its initial visibility separately. You can disconnect in Settings or remove access from [Twitch Connections](https://www.twitch.tv/settings/connections).

To uninstall, disconnect Twitch, close OBS and remove **PredictShift for OBS** from **Windows Settings → Apps → Installed apps**. Your local preferences remain for reinstalling. For a clean reset, delete the saved `plugin.dat` after closing OBS.

## Development

[Build and test](BUILDING.md) · [Release notes and checks](RELEASE.md) · [Windows test checklist](tests/WINDOWS.md) · [License](LICENSE)

PredictShift is an independent community plugin and is unaffiliated with Twitch or OBS Studio. The source is licensed under **GPL-2.0-or-later**. [Lucide and Feather icons](assets/Lucide-LICENSE.txt) retain their own licenses.
