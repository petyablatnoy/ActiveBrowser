Unicode true
ManifestSupportedOS all
RequestExecutionLevel user

!ifndef VERSION
  !define VERSION "0.1.0"
!endif

!ifndef PUBLISH_DIR
  !define PUBLISH_DIR "..\publish"
!endif

!ifndef OUTPUT_FILE
  !define OUTPUT_FILE "..\dist\ActiveBrowserSetup-${VERSION}.exe"
!endif

!define APP_NAME "ActiveBrowser"
!define COMPANY_NAME "ActiveBrowser"
!define APP_EXE "ActiveBrowser.exe"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\ActiveBrowser"

Name "${APP_NAME}"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\ActiveBrowser"
InstallDirRegKey HKCU "${UNINSTALL_KEY}" "InstallLocation"
BrandingText "${APP_NAME} ${VERSION}"

VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APP_NAME}"
VIAddVersionKey "CompanyName" "${COMPANY_NAME}"
VIAddVersionKey "FileDescription" "${APP_NAME} installer"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "${COMPANY_NAME}"

ShowInstDetails show
ShowUninstDetails show
AutoCloseWindow false

Page instfiles
UninstPage uninstConfirm
UninstPage instfiles

Section "Install"
  SetShellVarContext current
  SetOutPath "$INSTDIR"

  DetailPrint "Stopping running ActiveBrowser..."
  IfFileExists "$INSTDIR\${APP_EXE}" 0 +3
    ExecWait '"$INSTDIR\${APP_EXE}" --quit'
    Sleep 800

  DetailPrint "Installing files to $INSTDIR..."
  Delete "$INSTDIR\ActiveBrowser.exe"
  Delete "$INSTDIR\ActiveBrowser.dll"
  Delete "$INSTDIR\ActiveBrowser.deps.json"
  Delete "$INSTDIR\ActiveBrowser.runtimeconfig.json"
  Delete "$INSTDIR\ActiveBrowser.pdb"
  Delete "$INSTDIR\BrowserRouter.Core.dll"
  Delete "$INSTDIR\BrowserRouter.Core.pdb"
  Delete "$INSTDIR\System.Management.dll"
  RMDir /r "$INSTDIR\runtimes"

  File /r "${PUBLISH_DIR}\*.*"

  WriteUninstaller "$INSTDIR\Uninstall.exe"

  DetailPrint "Registering ActiveBrowser..."
  ExecWait '"$INSTDIR\${APP_EXE}" --register-default-browser'

  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP_NAME}" '"$INSTDIR\${APP_EXE}"'
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "BrowserRouter"

  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Diagnostics.lnk" "$INSTDIR\${APP_EXE}" "--diagnostics"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Uninstall ${APP_NAME}.lnk" "$INSTDIR\Uninstall.exe"

  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${COMPANY_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1

  DetailPrint "Starting ActiveBrowser..."
  Exec '"$INSTDIR\${APP_EXE}"'

  DetailPrint "Opening Windows Default Apps settings..."
  ExecShell "open" "ms-settings:defaultapps"
SectionEnd

Section "Uninstall"
  SetShellVarContext current

  IfFileExists "$INSTDIR\${APP_EXE}" 0 +3
    ExecWait '"$INSTDIR\${APP_EXE}" --quit'
    Sleep 800

  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP_NAME}"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"

  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Diagnostics.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Uninstall ${APP_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"

  Delete "$INSTDIR\ActiveBrowser.exe"
  Delete "$INSTDIR\ActiveBrowser.dll"
  Delete "$INSTDIR\ActiveBrowser.deps.json"
  Delete "$INSTDIR\ActiveBrowser.runtimeconfig.json"
  Delete "$INSTDIR\ActiveBrowser.pdb"
  Delete "$INSTDIR\BrowserRouter.Core.dll"
  Delete "$INSTDIR\BrowserRouter.Core.pdb"
  Delete "$INSTDIR\System.Management.dll"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir /r "$INSTDIR\runtimes"
  RMDir "$INSTDIR"
SectionEnd
