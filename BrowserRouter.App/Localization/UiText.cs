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
