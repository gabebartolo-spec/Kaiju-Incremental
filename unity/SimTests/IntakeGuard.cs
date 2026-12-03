// The intake safety guard (intake:testing-setup): runs first in Program.Main, before any check, and stops the run
// unless every place the checks could write or reach is local and scratch. It reads the values the run actually
// uses, and fails closed: an empty or unknown value is a problem.
//   UserDir.Root              a fresh folder under the temp folder; never "" (the working folder, the repo),
//                             never the player's own folder, never inside the repo
//   Kaiju.Sim.FileAccess.Root the repo that holds data/tuning.json (read only)
//   SIM_LOG_TEXT              unset, or an existing folder that holds no tracked file of the repo
//   URL and file openers      DemoEndScreen and FeedbackKeys (Application.OpenURL) are not in this assembly
// The game opens no network connection (docs/architecture/external-integrations.md), so there is no host to check.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Kaiju.Game;

static class IntakeGuard
{
    // The types that open a browser or a folder in the Unity game; SimTests must never compile them in.
    public static readonly string[] Openers = { "DemoEndScreen", "FeedbackKeys" };
    // Where Unity keeps the player's own folder: LocalLow/<companyName>/<productName> (SliceBuild.SetupPlayer).
    const string Company = "Kaiju Incremental", Product = "Kaiju Unity Slice";
    const int GitTimeoutMs = 20000;

    // The player's real save folder on this PC.
    public static string PlayerFolder() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", Company, Product);

    // What is wrong with these targets; empty when every one is local. `holdsTracked` says whether a folder holds
    // a file git tracks; `openers` names the opener types present in the test assembly.
    public static List<string> Problems(string userRoot, string dataRoot, string simLogText, string repoRoot,
        string tempRoot, string playerFolder, Func<string, bool> holdsTracked, IEnumerable<string> openers)
    {
        var problems = new List<string>();
        UserRootProblems(userRoot, repoRoot, tempRoot, playerFolder, problems);
        if (string.IsNullOrEmpty(dataRoot) || !Same(dataRoot, repoRoot) || !File.Exists(Path.Combine(dataRoot, "data", "tuning.json")))
            problems.Add($"data root '{dataRoot}' is not the repo at '{repoRoot}'");
        if (!string.IsNullOrEmpty(simLogText))
        {
            if (!Directory.Exists(simLogText)) problems.Add($"SIM_LOG_TEXT '{simLogText}' is not an existing folder");
            else if (holdsTracked(simLogText)) problems.Add($"SIM_LOG_TEXT '{simLogText}' holds files the repo tracks");
        }
        foreach (string name in openers) problems.Add($"opener {name} is compiled into the tests");
        return problems;
    }

    static void UserRootProblems(string userRoot, string repoRoot, string tempRoot, string playerFolder, List<string> problems)
    {
        if (string.IsNullOrEmpty(userRoot))
        {
            problems.Add("UserDir.Root is empty: saves would land in the working folder");
            return;
        }
        if (Under(userRoot, playerFolder)) problems.Add($"UserDir.Root '{userRoot}' is the player's own folder");
        if (!Under(userRoot, tempRoot)) problems.Add($"UserDir.Root '{userRoot}' is outside the temp folder");
        if (Under(userRoot, repoRoot)) problems.Add($"UserDir.Root '{userRoot}' is inside the repo");
    }

    // The opener types this assembly holds (none, when the project file is right).
    public static List<string> OpenersIn(Assembly assembly)
    {
        var found = new List<string>();
        foreach (string name in Openers)
            if (assembly.GetType(name) != null) found.Add(name);
        return found;
    }

    // True when git lists a tracked file under `dir`; a folder outside the repo holds none. Fails closed: no git,
    // a timeout or an error count as tracked.
    public static bool GitTracks(string repoRoot, string dir)
    {
        if (!Under(dir, repoRoot)) return false;
        try
        {
            var info = new ProcessStartInfo("git", $"-C \"{repoRoot}\" ls-files -- \"{Path.GetFullPath(dir)}\"")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            using Process git = Process.Start(info);
            System.Threading.Tasks.Task<string> listed = git.StandardOutput.ReadToEndAsync();
            if (!git.WaitForExit(GitTimeoutMs))
            {
                git.Kill();
                return true;
            }
            return git.ExitCode != 0 || listed.Result.Trim().Length > 0;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
        {
            return true;
        }
    }

    // Points the player's folder at a fresh scratch folder and checks every target as the run will use it.
    // Returns the problems (empty: go on); prints each one.
    public static List<string> Begin(string repoRoot)
    {
        UserDir.Root = Intake.NewScratchDir("session");
        Kaiju.Sim.FileAccess.Root = repoRoot;
        return Report(repoRoot, "start");
    }

    // The same check again, `when` naming the moment (after the checks: every one put UserDir.Root back).
    public static List<string> Report(string repoRoot, string when)
    {
        List<string> problems = Problems(UserDir.Root, Kaiju.Sim.FileAccess.Root,
            Environment.GetEnvironmentVariable("SIM_LOG_TEXT"), repoRoot, Path.GetTempPath(), PlayerFolder(),
            dir => GitTracks(repoRoot, dir), OpenersIn(typeof(IntakeGuard).Assembly));
        foreach (string p in problems) Console.WriteLine($"intake guard ({when}) ABORT: {p}");
        if (problems.Count == 0) Console.WriteLine($"intake guard ({when}): every target is local (user folder {UserDir.Root})");
        return problems;
    }

    // Removes the session's scratch player folder.
    public static void End(string userRoot)
    {
        try { if (Directory.Exists(userRoot)) Directory.Delete(userRoot, true); } catch (IOException) { }
    }

    static string Full(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    static bool Same(string a, string b) => string.Equals(Full(a), Full(b), StringComparison.OrdinalIgnoreCase);

    // True when `path` is `root` or inside it.
    static bool Under(string path, string root)
    {
        if (string.IsNullOrEmpty(root)) return false;
        string p = Full(path), r = Full(root);
        return string.Equals(p, r, StringComparison.OrdinalIgnoreCase)
            || p.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
