using System.Text.Json.Serialization;

namespace FortniteLauncher;

public class LegendaryLaunchInfo
{
	[JsonPropertyName("game_parameters")] public string[] GameParameters { get; set; }
	[JsonPropertyName("game_executable")] public string GameExecutable { get; set; }
	[JsonPropertyName("game_directory")] public string GameDirectory { get; set; }
	[JsonPropertyName("egl_parameters")] public string[] EglParameters { get; set; }
	[JsonPropertyName("launch_command")] public string[] LaunchCommand { get; set; }

	[JsonPropertyName("working_directory")]
	public string WorkingDirectory { get; set; }

	[JsonPropertyName("user_parameters")] public string[] UserParameters { get; set; }
	[JsonPropertyName("environment")] public Dictionary<string, string> Environment { get; set; }

	[JsonPropertyName("pre_launch_command")]
	public string PreLaunchCommand { get; set; }

	[JsonPropertyName("pre_launch_wait")] public bool PreLaunchWait { get; set; }
}