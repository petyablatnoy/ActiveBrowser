using System.Text.Json;
using System.Text.Json.Serialization;

namespace BrowserRouter.Core.Config;

public sealed class ConfigRepository
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options;

    public ConfigRepository(string path)
    {
        _path = path;
        _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    public RouterConfig LoadOrCreate()
    {
        if (!File.Exists(_path) && Runtime.AppPaths.ConfigPath == _path && File.Exists(Runtime.AppPaths.LegacyConfigPath))
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.Copy(Runtime.AppPaths.LegacyConfigPath, _path, overwrite: false);
        }

        if (!File.Exists(_path))
        {
            var created = new RouterConfig();
            Save(created);
            return created;
        }

        var json = File.ReadAllText(_path);
        var config = JsonSerializer.Deserialize<RouterConfig>(json, _options) ?? new RouterConfig();
        EnsureDefaults(config);
        Save(config);
        return config;
    }

    public void Save(RouterConfig config)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(config, _options));
    }

    private static void EnsureDefaults(RouterConfig config)
    {
        foreach (var definition in Browsers.BrowserCatalog.Defaults)
        {
            if (config.EnabledBrowsers.All(browser => browser.Id != definition.Id))
            {
                config.EnabledBrowsers.Add(BrowserConfig.FromDefinition(definition));
            }
        }
    }
}
