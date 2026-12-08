// intake:testing-features: parity between sources of truth that are kept apart today, read at test time:
// the stats data/upgrades.json grants against the code that reads them (F-021), the run's end reasons against the
// results headlines, the Unity-only rampage tuning file against its C# defaults (F-029), and the first-load mark's
// key against the build's version (F-028). The last three scan source and settings text, read-only.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kaiju.Game;
using Kaiju.Sim;

static class IntakeFeatureParityCheck
{
    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        StatReaders(repoRoot);
        Headlines();
        RampageTuning(repoRoot);
        FirstLoadKey(repoRoot);
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake features parity: {ran} checks, {failed} failed");
        return failed;
    }

    static void Check(bool ok, string what) => Intake.Check(ok, "features parity: " + what);

    static string Read(string repoRoot, string rel) => File.ReadAllText(Path.Combine(repoRoot, rel));

    // Every stat an upgrade grants (effects and species_effects) against the quoted names in unity/Assets/Scripts.
    static void StatReaders(string repoRoot)
    {
        SortedSet<string> granted = new SortedSet<string>();
        foreach (GDict def in Content.Upgrades())
        {
            foreach (string stat in (GDict)def.Get("effects", new GDict())) granted.Add(stat);
            GDict perSpecies = def.Get("species_effects", new GDict());
            foreach (string sp in perSpecies)
                foreach (string stat in (GDict)perSpecies[sp]) granted.Add(stat);
        }
        string scripts = Path.Combine(repoRoot, "unity", "Assets", "Scripts");
        string code = string.Join("\n", Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        List<string> unread = granted.Where(s => !code.Contains("\"" + s + "\"")).ToList();
        Check(granted.Count == 29, $"the tree grants 29 distinct stats: {granted.Count}");
        // F-021 characterization (current): eat_heal (the Gorge node) is the one granted stat no code names.
        Check(string.Join(",", unread) == "eat_heal", $"F-021 current: the only granted stat with no reader is eat_heal: [{string.Join(",", unread)}]");
        // F-021 intended: every stat the tree sells has a reader in the game's code.
        Intake.ExpectFail("F-021", unread.Count > 0, "F-021 intended: every granted stat is read by the game");
    }

    // Each way a run ends (tuning death.reasons, plus the city's fall) has its own results headline.
    static void Headlines()
    {
        GArray<Variant> reasons = Content.Section("death")["reasons"];
        List<string> ends = new List<string>();
        foreach (Variant r in reasons) ends.Add(Gd.Str(r));
        ends.Add("city_fallen");
        HashSet<string> seen = new HashSet<string>();
        bool own = true;
        foreach (string reason in ends)
        {
            string h = ResultsRows.Headline(reason);
            own &= h != "" && h != ResultsRows.DEFAULT_HEADLINE;
            seen.Add(h);
        }
        Check(own && seen.Count == ends.Count, $"defeated, time, ended and city_fallen each have their own headline ({seen.Count} of {ends.Count})");
        Check(ResultsRows.Headline("no_such_reason") == ResultsRows.DEFAULT_HEADLINE, "an unknown reason falls back to RAMPAGE REPORT");
    }

    // unity/Assets/StreamingAssets/tuning.json against the field initializers of SliceData.cs's Tuning class.
    static void RampageTuning(string repoRoot)
    {
        string src = Read(repoRoot, "unity/Assets/Scripts/SliceData.cs");
        int start = src.IndexOf("public sealed class Tuning", StringComparison.Ordinal);
        string body = src.Substring(start);
        body = body.Substring(0, body.IndexOf("\n}", StringComparison.Ordinal));
        Dictionary<string, string> defaults = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(body, @"public (?:float|int|bool|string) (\w+) = ([^;]+);"))
            defaults[m.Groups[1].Value] = m.Groups[2].Value.Trim();
        using JsonDocument doc = JsonDocument.Parse(Read(repoRoot, "unity/Assets/StreamingAssets/tuning.json"));
        JsonElement file = doc.RootElement;
        List<string> differ = new List<string>(), missing = new List<string>();
        foreach (KeyValuePair<string, string> d in defaults)
        {
            if (!file.TryGetProperty(d.Key, out JsonElement v))
            {
                missing.Add(d.Key);
                continue;
            }
            bool same;
            if (d.Value.StartsWith("\"")) same = v.ValueKind == JsonValueKind.String && v.GetString() == d.Value.Trim('"');
            else if (d.Value == "true" || d.Value == "false") same = (v.ValueKind == JsonValueKind.True) == (d.Value == "true");
            else same = v.ValueKind == JsonValueKind.Number
                && Math.Abs(double.Parse(d.Value.TrimEnd('f'), CultureInfo.InvariantCulture) - v.GetDouble()) < 1e-6;
            if (!same) differ.Add(d.Key);
        }
        differ.Sort(StringComparer.Ordinal);
        int keys = file.EnumerateObject().Count();
        Check(keys == 84 && defaults.Count > 70, $"the file has 84 keys and the class {defaults.Count} scalar defaults: {keys}");
        // F-029 characterization (current): six defaults disagree with the file, and settle_per_tick is not in it.
        Check(string.Join(",", differ) == "debris_burst,debris_keep_every,debris_scatter,debris_size,debris_tint_mix,debris_up",
            $"F-029 current: the defaults that disagree with the file: [{string.Join(",", differ)}]");
        Check(string.Join(",", missing) == "settle_per_tick", $"F-029 current: the only default the file lacks is settle_per_tick: [{string.Join(",", missing)}]");
        string others = string.Join("\n", Directory.GetFiles(Path.Combine(repoRoot, "unity", "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories)
            .Where(p => Path.GetFileName(p) != "SliceData.cs").Select(File.ReadAllText));
        Check(!others.Contains("settle_per_tick") && Regex.Matches(src, @"\bsettle_per_tick\b").Count == 1,
            "F-029 current: settle_per_tick is declared once and read nowhere");
        // F-029 intended: no C# default disagrees with the file it falls back from.
        Intake.ExpectFail("F-029", differ.Count > 0, "F-029 intended: every Tuning default matches StreamingAssets/tuning.json");
    }

    // The first-load note's mark is keyed on Application.version, which every build leaves at bundleVersion 1.0.
    static void FirstLoadKey(string repoRoot)
    {
        string loading = Read(repoRoot, "unity/Assets/Scripts/Game/Screens/Loading.cs");
        string settings = Read(repoRoot, "unity/ProjectSettings/ProjectSettings.asset");
        string build = Read(repoRoot, "unity/Assets/Editor/SliceBuild.cs");
        bool keyedOnApp = loading.Contains("FirstLoad.Pending(Application.version)") && loading.Contains("FirstLoad.Done(Application.version)");
        Match version = Regex.Match(settings, @"^\s*bundleVersion:\s*(\S+)\s*$", RegexOptions.Multiline);
        bool fixedVersion = version.Success && version.Groups[1].Value == "1.0";
        bool buildSets = build.Contains("bundleVersion");
        // F-028 characterization (current): the mark's key is Application.version, committed as 1.0, never set by the build.
        Check(keyedOnApp && fixedVersion && !buildSets,
            $"F-028 current: Loading keys the mark on Application.version ({keyedOnApp}), bundleVersion {version.Groups[1].Value}, the build sets it: {buildSets}");
        // F-028 intended: the key the built player passes follows the release version.
        Intake.ExpectFail("F-028", keyedOnApp && fixedVersion && !buildSets, "F-028 intended: a new build's first-load key differs from the last build's");
    }
}
