// The access matrix's ratchet (intake:testing-authorization): a new entry point or slot writer that the matrix
// doesn't name fails here, so it gets a row before it ships. It scans the source for every surface the operation
// inventory (docs/architecture/api-reference.md) lists, maps each to its OP id (or to the doc's Server-only
// list), and checks that AuthorizationMatrixCheck has three cells, one per principal column, for every
// inventory row. Plain file reads only; no git, no Godot, no Unity.
//   slot writers:  SaveGame( / DeleteSave( / FirstLoad.Done( under unity/Assets/Scripts, by enclosing method
//   flags:         "-name" strings under unity/Assets/Scripts (the "-rampage-" prefix test and "-inf" excepted)
//   C exports:     KC_API functions in unity/native/*.cpp
//   editor:        public static methods of unity/Assets/Editor/SliceBuild.cs and SliceShot.cs
//   Godot:         GDREGISTER_CLASS in native/src/register_types.cpp, signals in autoload/event_bus.gd,
//                  "--name" cmdline strings in scenes/, autoload/ and sim/ .gd files
//   sim:           RampageSim's five calls (OP-026 to OP-030); every event "type" is the stream, OP-031
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class AuthorizationRatchetCheck
{
    // Slot writers by file::method -> the rows that reach them. "server-only" = the doc's Server-only list.
    static readonly Dictionary<string, string> Writers = new Dictionary<string, string>
    {
        { "GameFlow.Paths.cs::SmokeBuy", "server-only" },
        { "GameFlow.cs::DeleteSlot", "OP-084" },
        { "GameFlow.cs::OnSpeciesChosen", "OP-085" },
        { "GameFlow.cs::Continue", "OP-082" },
        { "GameFlow.cs::ShowGlobe", "OP-087" },
        { "GameFlow.cs::StartRampage", "OP-086 OP-088 OP-093 OP-094" },
        { "GameFlow.cs::OnFinished", "OP-090 OP-091" },
        { "GameFlow.Quit.cs::BankUnfinished", "OP-090" },
        { "Loading.cs::HideWhenDrawn", "OP-096" },
        { "TreeScreen.cs::Bought", "OP-092" },
        { "SaveFile.Legacy.cs::AdoptLegacy", "OP-095" },
        { "SaveFile.cs::Wipe", "server-only" },
    };

    static readonly Regex WriterCall = new Regex(@"\b(SaveGame|DeleteSave)\(|FirstLoad\.Done\(");
    static readonly Regex MethodHead = new Regex(
        @"^\s+(?:(?:public|private|internal|protected|static|override|virtual|async|sealed|unsafe)\s+)*[\w<>\[\],.]+\s+(\w+)\s*\([^;]*$");
    static readonly string[] NotHeads = { "return", "new", "if", "else", "await", "throw", "var", "using", "foreach", "while", "for" };
    static readonly Regex FlagString = new Regex("\"(-[a-z][a-z-]*)\"");
    static readonly Regex GodotFlag = new Regex("\"(--[a-z][a-z-]*)\"");
    static readonly Regex KcApi = new Regex(@"KC_API\s+[\w\s\*]+?\b(kc_\w+)\s*\(");
    static readonly Regex EditorMethod = new Regex(@"public static [a-z]+ ([A-Z]\w*)\(");
    static readonly Regex GodotClass = new Regex(@"GDREGISTER_CLASS\((\w+)\)");
    static readonly Regex Signal = new Regex(@"^signal (\w+)");
    static readonly Regex InventoryRow = new Regex(@"^\| (OP-\d{3}) \|");
    static readonly Regex EventType = new Regex("\"type\", \"(\\w+)\"");

    public static int Run(string repoRoot)
    {
        int failedBefore = Intake.Failed;
        string scripts = Path.Combine(repoRoot, "unity", "Assets", "Scripts");
        int writers = SlotWriters(scripts);
        int flags = Mapped("flag", AllMatches(CsFiles(scripts), FlagString).Where(f => f != "-rampage-" && f != "-inf"),
            AuthorizationMatrixCheck.Flags, 32);
        int exports = Mapped("C export", AllMatches(Directory.GetFiles(Path.Combine(repoRoot, "unity", "native"), "*.cpp"), KcApi),
            AuthorizationMatrixCheck.Exports, 1);
        string editorDir = Path.Combine(repoRoot, "unity", "Assets", "Editor");
        var editor = AllMatches(new[] { Path.Combine(editorDir, "SliceBuild.cs") }, EditorMethod).Select(m => "SliceBuild." + m)
            .Concat(AllMatches(new[] { Path.Combine(editorDir, "SliceShot.cs") }, EditorMethod).Select(m => "SliceShot." + m));
        int editors = Mapped("editor entry point", editor, AuthorizationMatrixCheck.Editor, 64);
        var godot = AllMatches(new[] { Path.Combine(repoRoot, "native", "src", "register_types.cpp") }, GodotClass)
            .Concat(new[] { "scenes", "autoload", "sim" }.SelectMany(d => GdFiles(Path.Combine(repoRoot, d))).SelectMany(f => Matches(f, GodotFlag)))
            .Concat(Matches(Path.Combine(repoRoot, "autoload", "event_bus.gd"), Signal));
        int godots = Mapped("Godot surface", godot, AuthorizationMatrixCheck.Godot, 70);
        string simFile = File.ReadAllText(Path.Combine(scripts, "Sim", "Game", "RampageSim.cs"));
        string[] simCalls =
        {
            "public RampageSim(GDict pStats, GDict tuning, GArray<GDict> layout, RandomNumberGenerator rng)",
            "public GArray<GDict> Step(double dt, Vector2 move, bool signaturePressed, long buttons = 0)",
            "public void End(string reason, bool now = false)", "public GDict Result()", "public void Dispose()",
        };
        foreach (string call in simCalls) Fail(simFile.Contains(call), "RampageSim still has " + call + " (OP-026 to OP-030)");
        int events = AllMatches(CsFiles(Path.Combine(scripts, "Sim")), EventType).Distinct().Count();
        Fail(events > 0, "the sim raises typed events (OP-031)");
        int rows = Coverage(repoRoot);
        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake authz ratchet: {writers} slot-writer calls, {flags} flags, {exports} C exports, {editors} editor "
            + $"entry points, {godots} Godot surfaces, {simCalls.Length} sim calls, {events} event types (OP-031), "
            + $"{rows} inventory rows x 3 cells: {(failed == 0 ? "ok" : failed + " failed")}");
        return failed;
    }

    static void Fail(bool ok, string what) => Intake.Check(ok, "authz ratchet: " + what);

    static IEnumerable<string> CsFiles(string dir) => Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);

    static IEnumerable<string> GdFiles(string dir) =>
        Directory.Exists(dir) ? Directory.GetFiles(dir, "*.gd", SearchOption.AllDirectories) : Array.Empty<string>();

    static IEnumerable<string> Matches(string file, Regex re) =>
        File.ReadAllLines(file).SelectMany(l => re.Matches(l).Cast<Match>()).Select(m => m.Groups[1].Value);

    static IEnumerable<string> AllMatches(IEnumerable<string> files, Regex re) => files.SelectMany(f => Matches(f, re));

    // Every surface found is one the matrix names; every name the matrix holds is still in the source.
    static int Mapped(string kind, IEnumerable<string> found, string[] known, int firstOp)
    {
        var seen = new HashSet<string>(found);
        foreach (string name in seen)
            Fail(known.Contains(name), $"{kind} {name} has no row in the access matrix: add it to the inventory and the matrix");
        for (int i = 0; i < known.Length; i++)
            Fail(seen.Contains(known[i]), $"{kind} {known[i]} (OP-{firstOp + i:000}) is gone from the source: retire its row");
        return seen.Count;
    }

    // Each SaveGame / DeleteSave / FirstLoad.Done call maps, by the method around it, to a row or to Server-only.
    static int SlotWriters(string scripts)
    {
        int calls = 0;
        foreach (string file in CsFiles(scripts))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!WriterCall.IsMatch(lines[i]) || lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal)) continue;
                if (lines[i].Contains("public static")) continue; // the writers' own definitions
                calls++;
                string where = Path.GetFileName(file) + "::" + Enclosing(lines, i);
                Fail(Writers.ContainsKey(where), $"slot writer at {where} (line {i + 1}) maps to no matrix row: add its row or list it as Server-only");
            }
        }
        return calls;
    }

    static string Enclosing(string[] lines, int at)
    {
        for (int i = at; i >= 0; i--)
        {
            Match m = MethodHead.Match(lines[i]);
            if (!m.Success) continue;
            string first = lines[i].Trim().Split(' ')[0];
            if (NotHeads.Contains(first) || lines[i].Contains(" = ")) continue;
            return m.Groups[1].Value;
        }
        return "?";
    }

    // The inventory's OP rows and the matrix check's cells agree: three cells (one per column) per row.
    static int Coverage(string repoRoot)
    {
        var inventory = File.ReadAllLines(Path.Combine(repoRoot, "docs", "architecture", "api-reference.md"))
            .Select(l => InventoryRow.Match(l)).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToList();
        var matrix = File.ReadAllLines(Path.Combine(repoRoot, "docs", "security", "authorization.md"))
            .Select(l => InventoryRow.Match(l)).Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToList();
        var cells = AuthorizationMatrixCheck.Cells(false);
        Fail(inventory.Count > 0, "the inventory lists operations");
        Fail(inventory.SequenceEqual(matrix), $"the matrix doc has a row for each of the {inventory.Count} inventory rows ({matrix.Count})");
        foreach (string op in inventory)
        {
            var columns = cells.Where(c => c.Op == op).Select(c => c.Column).ToList();
            Fail(columns.Count == 3 && AuthorizationMatrixCheck.Columns.All(columns.Contains), $"{op} has one cell per principal column: {string.Join(", ", columns)}");
        }
        foreach (string op in cells.Select(c => c.Op).Distinct())
            Fail(inventory.Contains(op), $"{op} is tested but isn't in the inventory");
        return inventory.Count;
    }
}
