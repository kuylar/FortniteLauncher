using System.Text.Json.Serialization;

namespace FortniteLauncher;

public class LegendaryGameInfo
{
	[JsonPropertyName("game")] public LegendaryGame Game { get; set; }
	[JsonPropertyName("install")] public LegendaryGameInstall? Install { get; set; }
}

public class LegendaryGame
{
	[JsonPropertyName("app_name")] public string AppName { get; set; }
	[JsonPropertyName("grant_date")] public DateTimeOffset GrantDate { get; set; }
	[JsonPropertyName("title")] public string Title { get; set; }
	[JsonPropertyName("version")] public string Version { get; set; }
}

public class LegendaryGameInstall
{
	[JsonPropertyName("disk_size")] public long DiskSize { get; set; }
	[JsonPropertyName("install_path")] public string InstallPath { get; set; }
	[JsonPropertyName("platform")] public string Platform { get; set; }
	[JsonPropertyName("version")] public string Version { get; set; }
}