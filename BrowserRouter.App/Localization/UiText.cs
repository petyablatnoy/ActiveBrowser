using BrowserRouter.Core.Config;

namespace BrowserRouter.App.Localization;

public sealed class UiText
{
    private readonly AppLanguage _language;

    public UiText(AppLanguage language)
    {
        _language = language;
    }

    public string this[string key] => Translate(key);

    private string Translate(string key)
    {
        return _language == AppLanguage.Russian
            ? Russian(key)
            : English(key);
    }

    private static string English(string key)
    {
        return key switch
        {
            "LastBrowserNone" => "Last browser: none",
            "LastBrowser" => "Last browser",
            "FallbackBrowser" => "Fallback browser",
            "StartWithWindows" => "Start with Windows",
            "RegisterDefault" => "Register as default browser...",
            "ShowStatus" => "Show status",
            "ShowDiagnostics" => "Show diagnostics",
            "ShowTrayIcon" => "Show tray icon",
            "Language" => "Language",
            "English" => "English",
            "Russian" => "Russian",
            "Exit" => "Exit",
            "StatusTitle" => "ActiveBrowser Status",
            "DiagnosticsTitle" => "ActiveBrowser Diagnostics",
            "Close" => "Close",
            "RestoreTitle" => "ActiveBrowser",
            "RestoreIntro" => "ActiveBrowser is already running.",
            "RestoreTrayHidden" => "The tray icon is hidden. You can restore it here.",
            "RestoreTrayVisible" => "The tray icon is currently visible.",
            "RestoreTrayButton" => "Show tray icon",
            "OpenDiagnostics" => "Diagnostics",
            "OpenDefaultApps" => "Default Apps",
            "Fallback" => "Fallback",
            "TrayIcon" => "Tray icon",
            "Autostart" => "Autostart",
            "Visible" => "visible",
            "Hidden" => "hidden",
            "Enabled" => "enabled",
            "Disabled" => "disabled",
            "RegisteredAsBrowser" => "Registered as browser",
            "HttpHandler" => "HTTP handler",
            "HttpsHandler" => "HTTPS handler",
            "AvailableBrowsers" => "Available browsers",
            "NotFound" => "not found",
            _ => key
        };
    }

    private static string Russian(string key)
    {
        return key switch
        {
            "LastBrowserNone" => "Последний браузер: нет",
            "LastBrowser" => "Последний браузер",
            "FallbackBrowser" => "Запасной браузер",
            "StartWithWindows" => "Запускать вместе с Windows",
            "RegisterDefault" => "Зарегистрировать как браузер по умолчанию...",
            "ShowStatus" => "Показать статус",
            "ShowDiagnostics" => "Показать диагностику",
            "ShowTrayIcon" => "Показывать иконку в трее",
            "Language" => "Язык",
            "English" => "Английский",
            "Russian" => "Русский",
            "Exit" => "Выход",
            "StatusTitle" => "Статус ActiveBrowser",
            "DiagnosticsTitle" => "Диагностика ActiveBrowser",
            "Close" => "Закрыть",
            "RestoreTitle" => "ActiveBrowser",
            "RestoreIntro" => "ActiveBrowser уже запущен.",
            "RestoreTrayHidden" => "Иконка в трее скрыта. Её можно вернуть здесь.",
            "RestoreTrayVisible" => "Иконка в трее сейчас показана.",
            "RestoreTrayButton" => "Показать иконку в трее",
            "OpenDiagnostics" => "Диагностика",
            "OpenDefaultApps" => "Приложения по умолчанию",
            "Fallback" => "Запасной браузер",
            "TrayIcon" => "Иконка в трее",
            "Autostart" => "Автозапуск",
            "Visible" => "показана",
            "Hidden" => "скрыта",
            "Enabled" => "включен",
            "Disabled" => "выключен",
            "RegisteredAsBrowser" => "Зарегистрирован как браузер",
            "HttpHandler" => "Обработчик HTTP",
            "HttpsHandler" => "Обработчик HTTPS",
            "AvailableBrowsers" => "Доступные браузеры",
            "NotFound" => "не найден",
            _ => key
        };
    }
}
