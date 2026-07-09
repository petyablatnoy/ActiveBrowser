# ActiveBrowser

ActiveBrowser is a lightweight Windows tray app that opens external links in the browser you used last.

It is useful when you work with multiple browsers or browser profiles and want links from messengers, documents, apps, and other external sources to follow your current browser context.

## Supported Browsers

- Google Chrome
- Microsoft Edge
- Mozilla Firefox
- Brave
- AdsPower / SunBrowser

AdsPower/SunBrowser support uses the active profile's Chromium DevTools port when available, with an executable fallback for cases where DevTools is not exposed.

## Features

- Routes `http` and `https` links to the last active supported browser.
- Tracks browser focus using Windows foreground-window events, without polling.
- Runs as a single-instance tray app.
- Can hide the tray icon and restore it later from Start Menu.
- Supports English and Russian UI.
- Includes diagnostics for browser detection, Windows default-app status, and AdsPower/SunBrowser profile details.
- Installs per user without administrator rights.
- Supports updates over an existing installation.

## Installation

Download and run:

```text
ActiveBrowserSetup-0.1.0.exe
```

The installer is self-contained for Windows x64. It does not require a preinstalled .NET Runtime.

The installer:

- installs ActiveBrowser to `%LocalAppData%\ActiveBrowser`;
- registers ActiveBrowser as a browser option in Windows;
- enables startup with Windows for the current user;
- creates Start Menu shortcuts;
- opens Windows Default Apps settings at the end, if you keep the checkbox enabled.

The install path is fixed intentionally. This keeps updates, startup registration, and Windows URL-handler registration predictable.

## Set as Default Browser

Windows requires one manual step after installation:

1. Open Windows Default Apps settings.
2. Search for `ActiveBrowser`.
3. Assign ActiveBrowser to both `http` and `https`.

After that, external links will be routed to the last active supported browser.

## Restore the Tray Icon

If you hide the tray icon:

1. Open Start Menu.
2. Go to `ActiveBrowser`.
3. Run `Show ActiveBrowser`.
4. Click `Show tray icon`.

ActiveBrowser will not start a second copy. It will open a small restore window for the already running instance.

## Diagnostics

Open diagnostics from the tray menu or Start Menu shortcut.

Diagnostics show:

- current Windows default-app handler status;
- runtime mode;
- tray/autostart/single-instance status;
- last active browser;
- detected browser windows;
- AdsPower/SunBrowser process details, including profile ID, user data directory, DevTools port, window class, command line, and parent PID.

## Build from Source

Requirements:

- Windows
- .NET SDK 9
- NSIS, for building the installer

Build and test:

```powershell
dotnet build
dotnet test
```

Build the installer:

```powershell
.\build-installer.ps1
```

The installer is created at:

```text
dist\ActiveBrowserSetup-0.1.0.exe
```

The build script creates a self-contained `win-x64` installer by default.

## Useful Developer Commands

From the publish folder:

```powershell
.\ActiveBrowser.exe --diagnostics
.\ActiveBrowser.exe --dry-run "https://example.com"
.\ActiveBrowser.exe --quit
```

## Data Locations

- Config: `%AppData%\ActiveBrowser\config.json`
- State: `%AppData%\ActiveBrowser\state.json`
- Logs: `%AppData%\ActiveBrowser\logs`
- Install directory: `%LocalAppData%\ActiveBrowser`

---

# ActiveBrowser на русском

ActiveBrowser — лёгкая программа для Windows, которая живёт в трее и открывает внешние ссылки в последнем использованном браузере.

Она полезна, если вы работаете с несколькими браузерами или профилями и хотите, чтобы ссылки из мессенджеров, документов, приложений и других внешних источников открывались в текущем браузерном контексте.

## Поддерживаемые браузеры

- Google Chrome
- Microsoft Edge
- Mozilla Firefox
- Brave
- AdsPower / SunBrowser

Для AdsPower/SunBrowser используется Chromium DevTools порт активного профиля, если он доступен. Если DevTools недоступен, используется запасной способ через запуск исполняемого файла.

## Возможности

- Открывает `http` и `https` ссылки в последнем активном поддерживаемом браузере.
- Отслеживает активный браузер через события активного окна Windows, без постоянного опроса.
- Работает как одноэкземплярное приложение в трее.
- Позволяет скрыть иконку в трее и вернуть её позже через меню Пуск.
- Поддерживает английский и русский интерфейс.
- Имеет диагностику для браузеров, статуса Windows Default Apps и профилей AdsPower/SunBrowser.
- Устанавливается для текущего пользователя без прав администратора.
- Поддерживает обновление поверх существующей установки.

## Установка

Скачайте и запустите:

```text
ActiveBrowserSetup-0.1.0.exe
```

Установщик самодостаточный для Windows x64. Предварительно установленный .NET Runtime не требуется.

Установщик:

- устанавливает ActiveBrowser в `%LocalAppData%\ActiveBrowser`;
- регистрирует ActiveBrowser как вариант браузера в Windows;
- включает автозапуск для текущего пользователя;
- создаёт ярлыки в меню Пуск;
- в конце открывает настройки приложений по умолчанию, если оставить включённой соответствующую галочку.

Путь установки фиксированный специально. Так обновления, автозапуск и регистрация обработчика ссылок Windows работают предсказуемо.

## Назначение браузером по умолчанию

После установки нужен один ручной шаг в Windows:

1. Откройте настройки приложений по умолчанию.
2. Найдите `ActiveBrowser`.
3. Назначьте ActiveBrowser для `http` и `https`.

После этого внешние ссылки будут открываться в последнем активном поддерживаемом браузере.

## Как вернуть иконку в трее

Если вы скрыли иконку в трее:

1. Откройте меню Пуск.
2. Перейдите в `ActiveBrowser`.
3. Запустите `Show ActiveBrowser`.
4. Нажмите `Show tray icon` / `Показать иконку в трее`.

Вторая копия программы не запустится. ActiveBrowser откроет небольшое окно восстановления для уже работающего экземпляра.

## Диагностика

Диагностику можно открыть из меню в трее или через ярлык в меню Пуск.

Диагностика показывает:

- статус обработчика ссылок в Windows Default Apps;
- режим работы;
- статус трея, автозапуска и single-instance;
- последний активный браузер;
- найденные окна браузеров;
- детали AdsPower/SunBrowser: ID профиля, user data directory, DevTools port, window class, command line и parent PID.

## Сборка из исходников

Требования:

- Windows
- .NET SDK 9
- NSIS для сборки установщика

Сборка и тесты:

```powershell
dotnet build
dotnet test
```

Сборка установщика:

```powershell
.\build-installer.ps1
```

Установщик будет создан здесь:

```text
dist\ActiveBrowserSetup-0.1.0.exe
```

По умолчанию скрипт создаёт самодостаточный установщик `win-x64`.

## Полезные команды для разработки

Из папки publish:

```powershell
.\ActiveBrowser.exe --diagnostics
.\ActiveBrowser.exe --dry-run "https://example.com"
.\ActiveBrowser.exe --quit
```

## Расположение данных

- Конфиг: `%AppData%\ActiveBrowser\config.json`
- Состояние: `%AppData%\ActiveBrowser\state.json`
- Логи: `%AppData%\ActiveBrowser\logs`
- Папка установки: `%LocalAppData%\ActiveBrowser`
