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
        var migrated = false;
        if (!File.Exists(_path) && Runtime.AppPaths.ConfigPath == _path && File.Exists(Runtime.AppPaths.LegacyConfigPath))
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.Copy(Runtime.AppPaths.LegacyConfigPath, _path, overwrite: false);
            migrated = true;
        }

        if (!File.Exists(_path))
        {
            var created = new RouterConfig();
            Save(created);
            return created;
        }

        RouterConfig config;
        var needsSave = migrated;

        try
        {
            var json = File.ReadAllText(_path);
            var parsed = JsonSerializer.Deserialize<RouterConfig>(json, _options);
            if (parsed is null)
            {
                config = new RouterConfig();
                needsSave = true;
            }
            else
            {
                config = parsed;
            }
        }
        catch
        {
            config = new RouterConfig();
            needsSave = true;
        }

        if (EnsureDefaults(config))
        {
            needsSave = true;
        }

        if (needsSave)
        {
            Save(config);
        }

        return config;
    }

    public void Save(RouterConfig config)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = $"{_path}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(config, _options));
        File.Move(tempPath, _path, overwrite: true);
    }

    private static bool EnsureDefaults(RouterConfig config)
    {
        var modified = false;
        config.EnabledBrowsers ??= [];

        foreach (var definition in Browsers.BrowserCatalog.Defaults)
        {
            if (config.EnabledBrowsers.All(browser => browser.Id != definition.Id))
            {
                config.EnabledBrowsers.Add(BrowserConfig.FromDefinition(definition));
                modified = true;
            }
        }

        return modified;
    }
}
