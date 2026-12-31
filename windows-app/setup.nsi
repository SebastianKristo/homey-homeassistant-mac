Unicode true
RequestExecutionLevel user
!include "MUI2.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!define APPKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\MacBridge"
!define RUNKEY "Software\Microsoft\Windows\CurrentVersion\Run"
Name "MacBridge"
OutFile "publish\MacBridge-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\MacBridge"
SetCompress off
!define MUI_ICON "Resources\MacBridge.ico"
!define MUI_WELCOMEPAGE_TITLE "Installer MacBridge"
!define MUI_WELCOMEPAGE_TEXT "Styr PC-en fra Homey og Home Assistant.$\r$\n$\r$\nMacBridge installeres for deg og starter automatisk ved innlogging. Du kan endre dette i appen.$\r$\n$\r$\nTillat tilgang på private nettverk når Windows spør."
!define MUI_WELCOMEPAGE_TITLE_3LINES
!define MUI_WELCOMEPAGE_BUTTON "Installer"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\MacBridge-Windows.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Åpne MacBridge"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Norwegian"

Function .onInit
  ${IfNot} ${RunningX64}
  ${OrIf} ${AtMostBuild} 19040
    MessageBox MB_OK "Krever 64-bit Windows 10 (2004) eller nyere."
    Abort
  ${EndIf}
FunctionEnd

!macro StopBridge
  System::Call 'kernel32::OpenEventW(i 2, i 0, w "Local\MacBridge-Quit") p.r0'
  ${If} $0 != 0
    System::Call 'kernel32::SetEvent(p r0)'
    System::Call 'kernel32::CloseHandle(p r0)'
    System::Call 'kernel32::OpenMutexW(i 0x100001, i 0, w "Local\MacBridge-Running") p.r1'
    ${If} $1 != 0
      System::Call 'kernel32::WaitForSingleObject(p r1, i 10000) i.r2'
      System::Call 'kernel32::ReleaseMutex(p r1)'
      System::Call 'kernel32::CloseHandle(p r1)'
      ${If} $2 == 258
        MessageBox MB_OK "Avslutt MacBridge og prøv på nytt."
        Abort
      ${EndIf}
    ${EndIf}
    Sleep 500
  ${EndIf}
!macroend

Section
  !insertmacro StopBridge
  SetOutPath "$INSTDIR"
  File "publish\MacBridge-Windows.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\MacBridge.lnk" "$INSTDIR\MacBridge-Windows.exe"
  ReadRegStr $0 HKCU "${APPKEY}" "DisplayVersion"
  ReadRegStr $1 HKCU "${RUNKEY}" "MacBridge"
  ${If} $0 == ""
  ${OrIf} $1 != ""
    WriteRegStr HKCU "${RUNKEY}" "MacBridge" '"$INSTDIR\MacBridge-Windows.exe" --background'
  ${EndIf}
  WriteRegStr HKCU "${APPKEY}" "DisplayName" "MacBridge"
  WriteRegStr HKCU "${APPKEY}" "DisplayVersion" "1.4.0"
  WriteRegStr HKCU "${APPKEY}" "DisplayIcon" "$INSTDIR\MacBridge-Windows.exe"
  WriteRegStr HKCU "${APPKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd

Section "Uninstall"
  !insertmacro StopBridge
  Delete "$SMPROGRAMS\MacBridge.lnk"
  DeleteRegValue HKCU "${RUNKEY}" "MacBridge"
  DeleteRegKey HKCU "${APPKEY}"
  Delete "$INSTDIR\MacBridge-Windows.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
