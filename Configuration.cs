using System.Collections.Generic;
using Dalamud.Configuration;

namespace IAmAway;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool Enabled { get; set; }
    public bool OnlyWhenAfk { get; set; }
    public bool RandomMessage { get; set; }
    public int SelectedMessage { get; set; }
    public int CooldownMinutes { get; set; } = 10;
    // Filled on first run; a default item here would be duplicated on every load.
    public List<string> Messages { get; set; } = new();
}
