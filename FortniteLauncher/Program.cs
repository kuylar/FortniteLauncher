using System.Collections;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using FortniteLauncher;

try
{
	string legendaryPath = args[^1];
	string[] arguments = args[..^1];
	ProcessStartInfo info = new(legendaryPath,
	[
		"launch", "Fortnite", "--json", "--no-wine",
		"--wrapper",
		// TODO: Make configurable
		"gamemoderun",
	])
	{
		EnvironmentVariables =
		{
			// TODO: Make configurable
			{ "LEGENDARY_CONFIG_PATH", "/home/kuylar/.config/heroic/legendaryConfig/legendary" }
		},
		RedirectStandardOutput = true
	};
	Process p = Process.Start(info)!;
	p.WaitForExit();
	string output = p.StandardOutput.ReadToEnd();
	LegendaryLaunchInfo launchData = JsonSerializer.Deserialize<LegendaryLaunchInfo>(output)!;
	Console.WriteLine($"====\n{output}----\n{JsonSerializer.Serialize(launchData)}\n====");
	List<string> fnArgs = [];
	fnArgs.AddRange(launchData.LaunchCommand[1..]);
	fnArgs.AddRange(arguments);
	fnArgs.Add(launchData.GameDirectory + "/" + launchData.GameExecutable);
	fnArgs.AddRange(launchData.GameParameters);
	fnArgs.AddRange(launchData.EglParameters);
	ProcessStartInfo fnInfo = new(launchData.LaunchCommand[0], fnArgs.ToArray())
	{
		EnvironmentVariables =
		{
			// TODO: Fail safely
			{ "WINEPREFIX", Environment.GetEnvironmentVariable("STEAM_COMPAT_DATA_PATH")! + "/pfx" },
		},
		WorkingDirectory = launchData.WorkingDirectory,
	};
	StringBuilder debug = new();
	debug.AppendLine("===================");
	debug.AppendLine($"Our args: ({args.Length})");
	foreach (string a in args)
		debug.AppendLine($"- {a}");
	debug.AppendLine("===================");
	debug.AppendLine($"Our environment:");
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
	debug.AppendLine($"Our environment:");
	foreach (DictionaryEntry var in Environment.GetEnvironmentVariables())
		debug.AppendLine($"- {var.Key}={var.Value}");
	debug.AppendLine("===================");
	debug.AppendLine($"Crash: {e.Message}");
	debug.AppendLine(e.StackTrace);
	Console.WriteLine(debug.ToString());
	File.WriteAllText("/tmp/fnl.txt", debug.ToString());
}