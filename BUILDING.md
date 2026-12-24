# PredictShift 0.3.1 build guide

The Windows plugin has two DLLs. PredictShift.dll registers the Qt dock, requests a panel from OBS Browser, and hosts .NET Framework 4.8 inside OBS. PredictShift.Runtime.dll contains the embedded HTML, local server, speech capture, prediction controller and Twitch client. The installer uses the standard OBS 33 plugin layout under %ProgramData%\obs-studio\plugins\PredictShift. The runtime lives in its data subdirectory.

## Before you build

The repository and GitHub source archives contain source only. Streamers can use the [release installer](https://github.com/SqueezeMeDeep/PredictShift/releases/tag/v0.3.1) without registering an app. Generated DLLs and the public app ID are excluded from Git. The native bridge logs its own version 0.2.0. The dock's Settings panel reports the complete product version.

To try the UI locally with sample data, run `python pack.py` and open `out/PredictShift-Preview.html`. The preview simulates phrases and has no Twitch connection. The additional PredictShift-0.3.1-Preview.html walkthrough opens on a four-answer example. The speech commands and starter language data in web/speech.json are shared between the UI and the managed DLL. Dock translations are in web/strings.json.

## Rebuild the DLLs

Install [NSIS 3](https://nsis.sourceforge.io/Download) for packaging. Use Python 3, the .NET 8 SDK, the .NET Framework 4.8 Developer Pack, Visual Studio 2022 C++ x64 tools and the Windows SDK. For the native build supply the [OBS Studio 33.0.3 source](https://github.com/obsproject/obs-studio/tree/33.0.3), the Windows installation of the same release, the matching x64 MSVC [Qt 6.11.1 development bundle](https://github.com/obsproject/obs-deps/releases/tag/2026-10-23) and the directory containing [browser-panel.hpp](https://github.com/obsproject/obs-browser/blob/08a0ada1d77b7003735823ff07cf1be1fb427ac1/browser-panel.hpp) for OBS Browser panel ABI 3. Use an x64 Visual Studio Developer PowerShell.

~~~powershell
.\build.ps1
.\build-native.ps1 -ObsSource C:\src\obs-studio-33.0.3 -Qt C:\deps\qt -BrowserHeaders C:\src\obs-browser
.\make-installer.ps1
~~~

Use -ObsInstall or -NetHeaders to override the default OBS installation and .NET Framework SDK header paths. The native build generates import libraries from the installed OBS binaries. The default setup is the offline practice build. Use a separate test profile to keep any existing sign-in.

The release native DLL was cross-compiled using Clang/LLD 19 with MSVC 14.44 headers and runtime libraries, Windows SDK 10.0.26100 and the matching OBS 33.0.3 Qt and browser headers. The Runtime DLL was built with the .NET 8 SDK and [4.8 reference assemblies](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3) via build.sh. For that script, set NET48_REF to the package's build/.NETFramework/v4.8 directory. The Windows PowerShell build path remains to be tested.

## Package a Twitch-enabled build

The official installer is already configured. Build both DLLs first. The repository omits publisher credentials and the public ID. For a separate distribution, the maintainer registers their application once as its own **Public** application in the [Twitch Developer Console](https://dev.twitch.tv/console/apps). Choose an available name and an appropriate category. If a redirect URL is required, register a localhost URL. The [device code flow](https://dev.twitch.tv/docs/authentication/getting-tokens-oauth/#device-code-grant-flow) uses Twitch's activation page. It requests only channel:manage:predictions.

~~~powershell
$publicId = Read-Host 'PredictShift public Twitch Client ID'
.\make-installer.ps1 -PublicClientId $publicId -EmbedId
~~~

Use only a public Client ID here. Never package a secret or token. The release setup includes the public ID inside the runtime and in the plugin data folder. The -EmbedId switch requires Python 3, the .NET 8 SDK and the .NET Framework 4.8 Developer Pack. Omitting the switch uses only the separate publisher.id file with the prebuilt runtime. To embed the registration with the shell build, put the public ID in out/publisher.id without a newline, run `bash build.sh --publisher` and then `makensis -DPUBLISH -DEMBED_ID installer/PredictShift.nsi`. Users select Sign in with Twitch and approve in their browser. Validate a release against the Windows checklist before publishing. Do not distribute a test client ID or reuse an ID assigned to another project.

## Checks

Use Python Playwright with Chromium and pefile. If necessary, set CHROME to the Chromium executable location. For the portable tests you only need Python 3, Playwright with Chromium, and the .NET 8 SDK. The final import check also needs both compiled DLLs, pefile and the unpacked OBS installation. Run from this directory.

~~~powershell
python -m pip install playwright pefile
python -m playwright install chromium
python pack.py
dotnet run --project tests/Tests.csproj
python tests/host.py
python tests/keys.py
python tests/preview.py
python tests/languages.py
python tests/updates.py
python tests/check_plugin.py "C:\Program Files\obs-studio"
~~~

The automated tests simulate GitHub releases, Helix, login and recognized phrases. The browser tests exercise both the live dock code on a local test service and the standalone sample preview. The import check compares native symbols with the installed OBS libraries. Run [Windows checks](tests/WINDOWS.md) for real OBS startup, device capture and removal.

## Package the manual ZIP and checksums

After building a Twitch-enabled installer with the embedded ID, extract it using 7-Zip. Run the packaging script with the setup path, extracted directory and destination. The script compares the embedded managed runtime against the publisher build and checks the native bridge and bundled assets. It includes only the selected installation files and documentation. Keep the setup and the resulting ZIP and checksum file together.

~~~powershell
7z x out/PredictShift-0.3.1-Setup-x64.exe -oout/extracted
python tools/package.py out/PredictShift-0.3.1-Setup-x64.exe out/extracted dist
~~~

For a new version, update the release references and installer and runtime version numbers together. Run the tests before tagging. Review the source tree for personal settings, tokens, local logs and generated files.

## Release note template

For every release, update [RELEASE.md](RELEASE.md) and use its contents as the GitHub release description. Keep these five headings in order. Start with a direct installer link, the version, supported OBS and Windows versions, and signing status. Replace the prompts below with changes since the previous tag. If a section has no changes, say so in one line.

~~~markdown
## ✨ What's New

- Describe a new feature and where streamers can find it.

## 🐛 Bug Fixes

- Describe the symptom, when it happened and what changed. Include only verified fixes.

## ⚡ Improvements

- Explain what works better for existing users and which settings carry over.

## ⚠️ Known Issues

- List remaining limitations, workarounds and anything that still needs live testing.

## 📥 Installation Instructions

1. Link the installer for this tag and explain how to upgrade.
2. Give first-time setup steps and a quick way to check the installation.
~~~

Before publishing, preview the Markdown, verify that each download matches the tag and check all uploaded files against the local SHA-256 checksums. Keep existing release tags and downloads intact when correcting notes.
