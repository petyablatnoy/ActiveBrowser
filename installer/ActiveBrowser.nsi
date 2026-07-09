Unicode true
ManifestSupportedOS all
RequestExecutionLevel user
SetCompressor /SOLID lzma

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
!define MUI_ICON "..\ico.ico"
!define MUI_UNICON "..\ico.ico"
!define MUI_ABORTWARNING
!define MUI_LANGDLL_ALLLANGUAGES
!define MUI_LANGDLL_ALWAYSSHOW
!define MUI_WELCOMEPAGE_TITLE "$(WelcomeTitle)"
!define MUI_WELCOMEPAGE_TEXT "$(WelcomeText)"
!define MUI_FINISHPAGE_TITLE "$(FinishTitle)"
!define MUI_FINISHPAGE_TEXT "$(FinishText)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "$(FinishRunText)"
!define MUI_FINISHPAGE_SHOWREADME "ms-settings:defaultapps"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(FinishDefaultAppsText)"
!define MUI_FINISHPAGE_SHOWREADME_FUNCTION OpenDefaultAppsSettings

!include "MUI2.nsh"
!include "LogicLib.nsh"

Name "${APP_NAME}"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\ActiveBrowser"
InstallDirRegKey HKCU "${UNINSTALL_KEY}" "InstallLocation"
BrandingText "${APP_NAME} ${VERSION}"
Icon "..\ico.ico"
UninstallIcon "..\ico.ico"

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

!insertmacro MUI_PAGE_WELCOME
Page custom ConfirmInstallPage ConfirmInstallPageLeave
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
UninstPage uninstConfirm
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Russian"

Var ConfirmText

Function .onInit
  SetShellVarContext current
  !insertmacro MUI_LANGDLL_DISPLAY
FunctionEnd

Function ConfirmInstallPage
  nsDialogs::Create 1018
  Pop $0
  ${If} $0 == error
    Abort
  ${EndIf}

  ${NSD_CreateLabel} 0 0 100% 100% "$(ConfirmInstallText)"
  Pop $ConfirmText

  nsDialogs::Show
FunctionEnd

Function ConfirmInstallPageLeave
FunctionEnd

Function OpenDefaultAppsSettings
  ExecShell "open" "ms-settings:defaultapps"
FunctionEnd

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
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\Show ${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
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
SectionEnd

LangString WelcomeTitle ${LANG_ENGLISH} "Install ActiveBrowser ${VERSION}"
LangString WelcomeTitle ${LANG_RUSSIAN} "Установка ActiveBrowser ${VERSION}"

LangString WelcomeText ${LANG_ENGLISH} "ActiveBrowser is a lightweight Windows tray app that opens external links in the browser you used last.$\r$\n$\r$\nSupported browsers: Chrome, Edge, Firefox, Brave, and AdsPower/SunBrowser.$\r$\n$\r$\nThe installer will install ActiveBrowser for the current Windows user to a fixed path, enable startup with Windows, and register it as a browser option. Windows will still ask you to choose ActiveBrowser for http and https links manually."
LangString WelcomeText ${LANG_RUSSIAN} "ActiveBrowser — лёгкая программа в трее Windows, которая открывает внешние ссылки в последнем использованном браузере.$\r$\n$\r$\nПоддерживаются: Chrome, Edge, Firefox, Brave и AdsPower/SunBrowser.$\r$\n$\r$\nУстановщик поставит ActiveBrowser для текущего пользователя в фиксированную папку, включит автозапуск и зарегистрирует программу как вариант браузера. Windows всё равно попросит вручную выбрать ActiveBrowser для ссылок http и https."

LangString ConfirmInstallText ${LANG_ENGLISH} "Ready to install ActiveBrowser.$\r$\n$\r$\nFixed install location:$\r$\n$INSTDIR$\r$\n$\r$\nThis setup will:$\r$\n- stop the currently running ActiveBrowser, if any;$\r$\n- install or update files in the location above;$\r$\n- enable startup with Windows for the current user;$\r$\n- register ActiveBrowser as a browser option;$\r$\n- keep your config and logs in %AppData%\ActiveBrowser.$\r$\n$\r$\nAfter installation, keep the Default Apps checkbox enabled, then choose ActiveBrowser for http and https in Windows settings."
LangString ConfirmInstallText ${LANG_RUSSIAN} "ActiveBrowser готов к установке.$\r$\n$\r$\nФиксированная папка установки:$\r$\n$INSTDIR$\r$\n$\r$\nУстановщик выполнит:$\r$\n- остановит запущенный ActiveBrowser, если он открыт;$\r$\n- установит или обновит файлы в папке выше;$\r$\n- включит автозапуск для текущего пользователя;$\r$\n- зарегистрирует ActiveBrowser как вариант браузера;$\r$\n- сохранит настройки и логи в %AppData%\ActiveBrowser.$\r$\n$\r$\nПосле установки оставь галочку Default Apps включённой, затем выбери ActiveBrowser для http и https в настройках Windows."

LangString FinishTitle ${LANG_ENGLISH} "ActiveBrowser is installed"
LangString FinishTitle ${LANG_RUSSIAN} "ActiveBrowser установлен"

LangString FinishText ${LANG_ENGLISH} "One manual Windows step remains:$\r$\n$\r$\n1. Keep 'Open Windows Default Apps settings' checked and click Finish.$\r$\n2. In Windows settings, find ActiveBrowser.$\r$\n3. Assign ActiveBrowser to both http and https.$\r$\n$\r$\nAfter that, external links will be routed to the last active supported browser."
LangString FinishText ${LANG_RUSSIAN} "Остался один ручной шаг в Windows:$\r$\n$\r$\n1. Оставь галочку 'Открыть настройки приложений по умолчанию' и нажми Finish.$\r$\n2. В настройках Windows найди ActiveBrowser.$\r$\n3. Назначь ActiveBrowser для http и https.$\r$\n$\r$\nПосле этого внешние ссылки будут открываться в последнем активном поддерживаемом браузере."

LangString FinishRunText ${LANG_ENGLISH} "Start ActiveBrowser now"
LangString FinishRunText ${LANG_RUSSIAN} "Запустить ActiveBrowser сейчас"

LangString FinishDefaultAppsText ${LANG_ENGLISH} "Open Windows Default Apps settings"
LangString FinishDefaultAppsText ${LANG_RUSSIAN} "Открыть настройки приложений по умолчанию"

Section "Uninstall"
  SetShellVarContext current

  IfFileExists "$INSTDIR\${APP_EXE}" 0 +3
    ExecWait '"$INSTDIR\${APP_EXE}" --quit'
    Sleep 800

  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APP_NAME}"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"

  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\Show ${APP_NAME}.lnk"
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
