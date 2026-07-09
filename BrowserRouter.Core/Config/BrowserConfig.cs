using BrowserRouter.Core.Browsers;

namespace BrowserRouter.Core.Config;

public sealed class BrowserConfig
{
    public BrowserId Id { get; set; }

    public string DisplayName { get; set; } = "";

    public string ProcessName { get; set; } = "";

    public bool SupportsDirectLaunch { get; set; }

    public string? ExecutablePath { get; set; }

    public static BrowserConfig FromDefinition(BrowserDefinition definition)
    {
        return new BrowserConfig
        {
            Id = definition.Id,
            DisplayName = definition.DisplayName,
            ProcessName = definition.ProcessName,
            SupportsDirectLaunch = definition.SupportsDirectLaunch,
            ExecutablePath = definition.ExecutablePath
        };
    }

    public BrowserDefinition ToDefinition()
    {
        return new BrowserDefinition(Id, DisplayName, ProcessName, SupportsDirectLaunch, ExecutablePath);
    }
}
