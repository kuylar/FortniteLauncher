using System.Collections;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using FortniteLauncher;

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
	StringBuilder debug = new();
	debug.AppendLine("===================");
	debug.AppendLine($"Our args: ({args.Length})");
	foreach (string a in args)
		debug.AppendLine($"- {a}");
	debug.AppendLine("===================");
	debug.AppendLine("Our environment:");
	foreach (DictionaryEntry var in Environment.GetEnvironmentVariables())
		debug.AppendLine($"- {var.Key}={var.Value}");
	debug.AppendLine("===================");
	debug.AppendLine($"Executable: {fnInfo.FileName}");
	debug.AppendLine($"Arguments: ({fnInfo.ArgumentList.Count})");
	foreach (string a in fnInfo.ArgumentList)
		debug.AppendLine($"\t{a}\\");
	Console.WriteLine(debug.ToString());
	File.WriteAllText("/tmp/fnl.txt", debug.ToString());
	Process fn = Process.Start(fnInfo)!;
	fn.WaitForExit();
}
catch (Exception e)
{
	StringBuilder debug = new();
	debug.AppendLine("===================");
	debug.AppendLine($"Our args: ({args.Length})");
	foreach (string a in args)
		debug.AppendLine($"- {a}");
	debug.AppendLine("===================");
	debug.AppendLine("Our environment:");
	foreach (DictionaryEntry var in Environment.GetEnvironmentVariables())
		debug.AppendLine($"- {var.Key}={var.Value}");
	debug.AppendLine("===================");
	if (launchData != null)
	{
		debug.AppendLine("Launch data:");
		debug.AppendLine(JsonSerializer.Serialize(launchData));
		debug.AppendLine("===================");
	}

	debug.AppendLine($"Crash: {e.Message}");
	debug.AppendLine(e.StackTrace);
	Console.WriteLine(debug.ToString());
	File.WriteAllText("/tmp/fnl.txt", debug.ToString());
}

return 0;

void ShowZenity(string type, string message)
{
	Process.Start(new ProcessStartInfo("zenity", [$"--{type}", "--title", "FortniteLauncher", "--text", message]));
}