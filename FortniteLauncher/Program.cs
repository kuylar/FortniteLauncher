using System.Collections;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FortniteLauncher;

string[] sensitiveEnvironmentVariables = ["SteamAppUser"];
string[] sensitiveRegexes =
[
	"(-AUTH_PASSWORD=)[a-f0-9]+",
	"(-epicuserid=)[a-f0-9]+",
	"(-epicusername=).+?[\\s\\\"]",
	// Doubt this one is sensitive but whatever, just in case
	"(-obfuscationid=)[A-Za-z0-9-_]+"
];
Regex progressRegex = UpdateProgressRegex();

LegendaryLaunchInfo? launchData = null;

string? winePrefix = Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH");
if (winePrefix == null)
{
	ShowZenity("error", "WINEPREFIX couldn't be set. Please launch the game from Steam.");
	return 1;
}

try
{
	string legendaryPath = args[^1];
	string[] arguments = args[..^1];

	LegendaryGameInfo gameInfo = GetLegendaryJson<LegendaryGameInfo>(legendaryPath, "info", "Fortnite", "--json");
	if (gameInfo.Install == null)
	{
		// TODO: Ability to install the game
		CollectDebugText(args, Environment.GetEnvironmentVariables(), launchData, null, null);
		ShowZenity("error", "Game is not installed.");
		return 1;
	}

	Console.WriteLine("Installed version: " + gameInfo.Install.Version);
	Console.WriteLine("Latest version: " + gameInfo.Game.Version);
	if (gameInfo.Install.Version != gameInfo.Game.Version)
	{
		int resp = ShowZenity("question", "Game out of date. Update?");
		if (resp == 1)
		{
			CollectDebugText(args, Environment.GetEnvironmentVariables(), launchData, null, null);
			return 1;
		}

		UpdateGame("Fortnite", "Fortnite", legendaryPath);
		if (Environment.GetEnvironmentVariable("FNLAUNCHER_STW_ENABLED")?.Equals("true", StringComparison.InvariantCultureIgnoreCase) == true)
			UpdateGame("Save the World", "aa31f9e94e844b299ca757d1d0b97a09", legendaryPath);
	}

	launchData = GetLegendaryJson<LegendaryLaunchInfo>(legendaryPath, "launch", "Fortnite", "--json", "--no-wine",
		"--skip-version-check"); // we check the version ourselves
	List<string> fnArgs = [];
	if (launchData.LaunchCommand.Length > 0)
	{
		fnArgs.AddRange(launchData.LaunchCommand[0]);
		if (launchData.LaunchCommand.Length > 1)
			fnArgs.AddRange(launchData.LaunchCommand[1..]);
	}

	fnArgs.AddRange(arguments);
	fnArgs.Add(launchData.GameDirectory + "/" + launchData.GameExecutable);
	fnArgs.AddRange(launchData.GameParameters);
	fnArgs.AddRange(launchData.EglParameters);
	ProcessStartInfo fnInfo = new(fnArgs[0], fnArgs[1..].ToArray())
	{
		EnvironmentVariables =
		{
			{ "WINEPREFIX", winePrefix + "/pfx" },
		},
		WorkingDirectory = launchData.WorkingDirectory,
	};
	CollectDebugText(args, Environment.GetEnvironmentVariables(), launchData, fnInfo, null);
	Process fn = Process.Start(fnInfo)!;
	fn.WaitForExit();
}
catch (Exception e)
{
	CollectDebugText(args, Environment.GetEnvironmentVariables(), launchData, null, e);
}

return 0;

T GetLegendaryJson<T>(string executable, params string[] args)
{
	ProcessStartInfo info = new(executable, args)
	{
		RedirectStandardOutput = true
	};

	Process p = Process.Start(info)!;
	p.WaitForExit();
	string output = p.StandardOutput.ReadToEnd();
	return JsonSerializer.Deserialize<T>(output)!;
}

void UpdateGame(string appTitle, string appId, string executable)
{
	Process zenity = Process.Start(
		new ProcessStartInfo("zenity",
			["--progress", "--title", $"Updating {appTitle}", "--text", "Updating game, please wait...", "--auto-kill"])
		{
			RedirectStandardInput = true,
		})!;
	Process legendary = Process.Start(new ProcessStartInfo(executable, ["update", appId, "-y"])
	{
		RedirectStandardInput = true,
		RedirectStandardOutput = true,
		RedirectStandardError = true
	})!;
	legendary.OutputDataReceived += (sender, args) =>
	{
		if (string.IsNullOrWhiteSpace(args.Data)) return;
		string line = args.Data;
		if (line.StartsWith("Verification progress"))
		{
			string progress = line.Split('(')[1].Split(')')[0].TrimEnd('%');
			string speed = line.Split('[')[1].Split(']')[0];
			Console.WriteLine($"Verification progress: {progress} | {line}");
			zenity.StandardInput.WriteLine($"# Verifying game files [{speed}]");
			zenity.StandardInput.WriteLine(progress == "100.00" ? "99.99" : progress);
		}
		else if (line.StartsWith("=> Verifying large file"))
		{
			string name = line.Split('"', 3)[1];
			string progress = line.Split("\": ")[1].Split('%')[0];
			string speed = line.Split('[')[1].Split(']')[0];
			zenity.StandardInput.WriteLine($"# Verifying large file \"{name}\" ({progress}%) [{speed}]");
		}
		else if (line.Contains("Leave blank to use defaults"))
		{
			Task.Delay(1000).Wait();
			Console.WriteLine("Got request, using defaults.");
			legendary.StandardInput.WriteLine("");
		}
		else Console.WriteLine($"[legendary/stdout] {line.Trim()}");
	};
	legendary.ErrorDataReceived += (sender, args) =>
	{
		if (string.IsNullOrWhiteSpace(args.Data)) return;
		string line = args.Data;
		if (!line.StartsWith("[DLManager]"))
		{
			Console.Error.WriteLine(line);
			return;
		}

		if (line.Contains("= Progress: "))
		{
			Match match = progressRegex.Match(line);
			if (!match.Success)
			{
				Console.Error.WriteLine(line);
				return;
			}

			string progressPercentage = match.Groups[1].Value;
			int progress = int.Parse(match.Groups[2].Value);
			int progressMax = int.Parse(match.Groups[3].Value);
			string runningFor = match.Groups[4].Value;
			string eta = match.Groups[5].Value;
			zenity.StandardInput.WriteLine(
				$"# [{progressPercentage}%] Updating game ({progress}/{progressMax}) | Running for: {runningFor} | ETA: {eta}");
			// Send 99% instead of 100% so the OK button doesn't show up until legendary exits
			zenity.StandardInput.WriteLine(progressPercentage == "100.00" ? "99.99" : progressPercentage);
		}
		else if (line.Contains("Downloaded:") || line.Contains("Cache usage:") || line.Contains("+ Download") ||
		         line.Contains("+ Disk"))
		{
			// hide these lines from output
		}
		else Console.Error.WriteLine($"[legendary/stderr] {line.Trim()}");
	};
	legendary.BeginErrorReadLine();
	legendary.BeginOutputReadLine();
	legendary.WaitForExit();
	zenity.StandardInput.WriteLine("# Update complete. Press OK to launch game.");
	zenity.StandardInput.WriteLine("100");
	zenity.WaitForExit();
}

void CollectDebugText(string[] args, IDictionary environment, LegendaryLaunchInfo? launchData,
	ProcessStartInfo? info, Exception? e)
{
	StringBuilder sb = new();
	sb.AppendLine("FortniteLauncher Debug Info");
	if (args.Length > 0)
	{
		sb.AppendLine("===========================");
		sb.AppendLine($"Arguments: ({args.Length})");
		foreach (string a in args)
			sb.AppendLine($"- {a}");
	}

	if (environment.Count > 0)
	{
		Dictionary<string, string> env = [];
		foreach (DictionaryEntry entry in environment)
		{
			if (sensitiveEnvironmentVariables.Contains((string)entry.Key, StringComparer.InvariantCultureIgnoreCase))
				env[(string)entry.Key] = "[redacted]";
			else
				env[(string)entry.Key] = (string)entry.Value!;
		}

		sb.AppendLine("===========================");
		sb.AppendLine("Environment:");
		foreach ((string key, string value) in env.OrderBy(x => x.Key, StringComparer.InvariantCultureIgnoreCase))
			sb.AppendLine($"- {key}={value}");
	}

	if (launchData != null)
	{
		sb.AppendLine("===========================");
		sb.AppendLine("Launch data:");
		sb.AppendLine(JsonSerializer.Serialize(launchData));
	}

	if (info != null)
	{
		sb.AppendLine("===========================");
		sb.AppendLine($"Executable: {info.FileName}");
		sb.AppendLine($"Arguments: ({info.ArgumentList.Count})");
		foreach (string a in info.ArgumentList)
			sb.AppendLine($"\t{a} \\");
	}

	if (e != null)
	{
		sb.AppendLine("===========================");
		sb.AppendLine($"Crash: {e.Message}");
		sb.AppendLine(e.StackTrace);
	}

	string final = sb.ToString();
	foreach (string pattern in sensitiveRegexes)
		final = Regex.Replace(final, pattern, "$1[redacted]");
	Console.WriteLine(final);
	File.WriteAllText("/tmp/fnl.txt", final);
}

int ShowZenity(string type, string message)
{
	Process? p =
		Process.Start(new ProcessStartInfo("zenity", [$"--{type}", "--title", "FortniteLauncher", "--text", message]));
	p?.WaitForExit();
	return p?.ExitCode ?? 0;
}

partial class Program
{
	[GeneratedRegex(@"= Progress: ([\d\.]+)% \((\d+)/(\d+)\), Running for ([0-9:]+), ETA: ([0-9:]+)")]
	private static partial Regex UpdateProgressRegex();
}