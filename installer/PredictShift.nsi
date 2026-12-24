Unicode true
RequestExecutionLevel admin
ManifestDPIAware true
SetCompressor /SOLID lzma
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "StrFunc.nsh"
${StrStr}
${UnStrStr}
!define VERSION "0.2.3"
!define ARP "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PredictShift"
!ifdef PUBLISH
  !define FLAVOR ""
  !define USAGE "Select Sign in with Twitch in the new dock and approve access in your browser. Return to OBS to start a prediction."
!else
  !define FLAVOR "-Practice"
  !define USAGE "This practice build uses sample points. You can try the controls and push-to-talk offline. Live Twitch sign-in requires the release installer."
!endif
Name "PredictShift for OBS"
OutFile "../out/PredictShift-${VERSION}${FLAVOR}-Setup-x64.exe"
VIProductVersion "0.2.3.0"
VIAddVersionKey "ProductName" "PredictShift for OBS"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "PredictShift${FLAVOR} setup for OBS Studio 33 (x64)"
VIAddVersionKey "LegalCopyright" "PredictShift contributors"
!define MUI_ICON "..\assets\PredictShift.ico"
!define MUI_UNICON "..\assets\PredictShift.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Install PredictShift for OBS"
!define MUI_WELCOMEPAGE_TEXT "This adds a predictions dock to OBS Studio 33 on Windows x64. Use the standard installation of OBS with Browser enabled.$\r$\n$\r$\nClose OBS before installing. Open OBS again when setup is done.$\r$\n$\r$\n${USAGE}"
!define MUI_WELCOMEPAGE_BUTTON "Install"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "PredictShift is installed"
!define MUI_FINISHPAGE_TEXT "Open OBS Studio. PredictShift opens the first time. You can always find it in the Docks menu.$\r$\n$\r$\n${USAGE}$\r$\n$\r$\nHold F8 to speak, then release it. You can change the key in the dock."
!insertmacro MUI_PAGE_FINISH
!ifndef PUBLISH
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Remove the PredictShift practice dock from OBS? Your saved presets and shortcuts will stay in your Windows profile."
!else
!define MUI_UNCONFIRMPAGE_TEXT_TOP "Remove the PredictShift plugin from OBS? Presets and saved sign-in information stay in your Windows profile. To remove a connection, sign out in the dock before uninstalling."
!endif
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "English"

!macro CheckFolder PATH
  System::Call 'kernel32::GetFileAttributesW(w "${PATH}") i.r3'
  ${If} $3 != -1
    IntOp $3 $3 & 0x400
    ${If} $3 != 0
      MessageBox MB_ICONSTOP|MB_OK "The plugin path contains a redirected folder. Setup stopped without changing it." /SD IDOK
      Abort
    ${EndIf}
  ${EndIf}
!macroend

!macro Init
  SetShellVarContext all
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP|MB_OK "PredictShift needs Windows x64." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  StrCpy $INSTDIR "$APPDATA\obs-studio\plugins\PredictShift"
  !insertmacro CheckFolder "$APPDATA\obs-studio"
  !insertmacro CheckFolder "$APPDATA\obs-studio\plugins"
  !insertmacro CheckFolder "$INSTDIR"
  !insertmacro CheckFolder "$INSTDIR\data"
!macroend

Function .onInit
  !insertmacro Init
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP|MB_OK "Install Microsoft .NET Framework 4.8 or later, then run setup again." /SD IDOK
    Abort
  ${EndIf}
!ifndef PUBLISH
  IfFileExists "$INSTDIR\data\publisher.id" 0 +3
    MessageBox MB_ICONSTOP|MB_OK "A Twitch-enabled version is installed. Uninstall it before installing the practice build." /SD IDOK
    Abort
!endif
FunctionEnd
Function un.onInit
  !insertmacro Init
FunctionEnd

!macro CloseOBS FIND
  checkOBS:
  nsExec::ExecToStack /TIMEOUT=8000 '"$SYSDIR\tasklist.exe" /FI "IMAGENAME eq obs64.exe" /FO CSV /NH'
  Pop $0
  Pop $1
  ${${FIND}} $2 $1 "obs64.exe"
  ${If} $0 != 0
  ${OrIf} $2 != ""
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Setup needs OBS Studio to be closed. Exit OBS completely, then click Retry." /SD IDCANCEL IDRETRY checkOBS
    Abort
  ${EndIf}
!macroend
Section "PredictShift"
  !insertmacro CloseOBS StrStr
  SetOverwrite on
  SetOutPath "$INSTDIR\data"
!ifdef EMBED_ID
  !ifndef PUBLISH
    !error "Embedded app registration requires PUBLISH"
  !endif
  File "..\out\publish\PredictShift.Runtime.dll"
!else
  File "..\out\PredictShift.Runtime.dll"
!endif
  File "..\assets\Lucide-LICENSE.txt"
  File "..\assets\PredictShift.ico"
!ifdef PUBLISH
  File "..\out\publisher.id"
!endif
  WriteUninstaller "$INSTDIR\data\Uninstall.exe"
  SetOutPath "$INSTDIR"
  File "..\out\PredictShift.dll"
  WriteRegStr HKLM "${ARP}" "DisplayName" "PredictShift for OBS${FLAVOR}"
  WriteRegStr HKLM "${ARP}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${ARP}" "DisplayIcon" "$INSTDIR\data\PredictShift.ico"
  WriteRegStr HKLM "${ARP}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${ARP}" "UninstallString" '"$INSTDIR\data\Uninstall.exe"'
  WriteRegDWORD HKLM "${ARP}" "NoModify" 1
  WriteRegDWORD HKLM "${ARP}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  !insertmacro CloseOBS UnStrStr
  SetOutPath "$TEMP"
  ClearErrors
  Delete "$INSTDIR\PredictShift.dll"
  Delete "$INSTDIR\data\PredictShift.Runtime.dll"
  Delete "$INSTDIR\data\Lucide-LICENSE.txt"
  Delete "$INSTDIR\data\PredictShift.ico"
!ifdef PUBLISH
  Delete "$INSTDIR\data\publisher.id"
!endif
  IfErrors 0 +3
    MessageBox MB_ICONSTOP|MB_OK "Some plugin files could not be removed. Close OBS and try again." /SD IDOK
    Abort
  Delete "$INSTDIR\data\Uninstall.exe"
  RMDir "$INSTDIR\data"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${ARP}"
SectionEnd
