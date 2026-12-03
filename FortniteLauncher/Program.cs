using System.Collections;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FortniteLauncher;

string[] sensitiveEnvironmentVariables = ["SteamAppUser"];
string[] sensitiveRegexes = [
	"(-AUTH_PASSWORD=)[a-f0-9]+",
	"(-epicuserid=)[a-f0-9]+",
	"(-epicusername=).+?[\\s\\\"]",
	// Doubt this one is sensitive but whatever, just in case
	"(-obfuscationid=)[A-Za-z0-9-_]+"
];
LegendaryLaunchInfo? launchData = null;

string? winePrefix = Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH");
if (winePrefix == null)
{
	ShowZenity("error", "WINEPREFIX couldn't be set. Are you launching the game from Steam?");
	return 1;
}

try
{
	string legendaryPath = args[^1];
	string[] arguments = args[..^1];
	ProcessStartInfo info = new(legendaryPath, ["launch", "Fortnite", "--json", "--no-wine"])
	{
		RedirectStandardOutput = true
	};

	Process p = Process.Start(info)!;
	p.WaitForExit();
	string output = p.StandardOutput.ReadToEnd();
	launchData = JsonSerializer.Deserialize<LegendaryLaunchInfo>(output)!;

	Console.WriteLine($"====\n{output}----\n{JsonSerializer.Serialize(launchData)}\n====");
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

void ShowZenity(string type, string message)
{
	Process.Start(new ProcessStartInfo("zenity", [$"--{type}", "--title", "FortniteLauncher", "--text", message]));
}