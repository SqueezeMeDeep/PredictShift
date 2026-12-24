# Windows acceptance checks

Run on a test PC with the standard build of OBS Studio 33.0.3 x64, OBS Browser enabled and .NET Framework 4.8. The basic live flow has been reported working. Repeat the checklist below for a fresh Windows build. Use these steps to track which checks pass on your PC.

## Practice installer

- With OBS open, run setup and verify it asks you to close OBS. Cancel and check that no files were replaced.
- Close OBS and the legacy 0.1 app. Run the installer. Reopen OBS normally. Verify a single PredictShift dock appears on the right. Confirm the Demo badge, four initial presets on a clean profile and no sign-in prompt or new tray app.
- Disable the Internet connection. Start a sample round, lock, choose No and confirm. Review the result. Try refund, confirmation timeout, auto-repeat and stopping a repeat. Verify that other OBS docks, profiles, scenes and DelayShift remain available.
- Change a preset and a shortcut. Move the dock, relaunch OBS, check settings and placement. Hide the dock and reopen it through Docks. Open a second instance and verify it cannot control the first.
- Test F8 in a game using the default input and an installed English recognizer. Release between phrases. Say “resolve yes” while voting is open and “resolve no” in another locked round. Each round should settle once with no second prompt. Check the history, a conflicting manual choice, an expired refund, a missing microphone, disabled voice, silence and a hold longer than eight seconds. Check action keys separately.
- Close OBS during a key hold and during a countdown. Verify clean shutdown, no lingering listener and a fresh session on relaunch.
- Reinstall, then uninstall through Installed apps. Check that only PredictShift files were removed and saved preferences remain.

## Twitch installer and shortcut checks

- Upgrade over 0.2.1 and 0.2.2 in separate tests. Confirm the saved preset and current push-to-talk binding remain. On a signed-out profile, check for Sign in with Twitch above the presets. Play buttons should be disabled. Try a start shortcut and voice command. Neither should start a practice round.
- Open Settings and select Practice offline with sample points. Confirm the Demo badge appears. Exercise the shortcuts below. Restart OBS while signed out and verify practice is off.
- Record a letter, Ctrl+V, a modifier by itself and Mouse 4. Select Mouse 5 from the list. Save, restart OBS and verify the footer reflects the most recent binding. Test held input in a game. Releasing any required part should end capture. Verify the old key no longer starts the microphone.
- Test Esc, Cancel and Reset to F8. Enable action hotkeys and try using an occupied function key for push-to-talk. Confirm the conflict is reported. Check that editing a preset or recording a shortcut does not trigger another prediction.
- Test sign-in using an eligible broadcaster. Confirm the only requested scope is channel:manage:predictions. Test canceled approval, re-opening the browser and fallback device code. No streamer should be asked for a client ID. After approval, verify the button is replaced with Signed in on Twitch and the right @username. Verify this also happens when restarting OBS. Disconnect and check the button returns.
- Check channel identity and totals against Twitch. Verify an external settlement invalidates any pending confirmation. Test connection loss, reconnect, token renewal and sign-out. Test real payouts only with informed participants and an agreed outcome.

## Language and multiple answers

- Install over 0.2.3. Check custom presets and push-to-talk. Switch through each language, restart OBS and inspect the saved selection.
- Match the installed speech recognizer to each supported language. In practice, try the third answer of four, the tenth answer of ten and the two-step refund. Try an out-of-range number. Check the history after each action.
- Remove or disable the speech recognizer on a test profile and verify the missing-pack notice and manual controls.
- Start a custom round through Twitch. Compare the dock order, percentages and point counts. Confirm that a completed round cannot be settled a second time.
