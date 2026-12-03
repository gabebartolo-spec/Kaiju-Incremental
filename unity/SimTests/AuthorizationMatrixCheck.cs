// The access matrix (docs/security/authorization.md), one named row per cell (intake:testing-authorization):
// 96 operations x 3 principal columns (player, Unreadable, Not in this version) = 288 rows, then object-level
// (slot isolation), field-level (what each writer may change) and transition rows, the Open question rows the
// matrix raised, and F-027's characterization.
//
// What runs here: the game's own GameLogic and Sim code on the real file system, in a scratch player folder
// (ScratchUser); the native core through its C exports when the run loaded the DLL. What can't run here is a
// BLOCKED row, one per cell, with its reason: flags and editor entry points need a Unity player or editor run
// (F-030), the Godot rows are the reference, not the system under test (director ruling 2026-12-03), and the C
// exports need SIM_NATIVE=on. A cell the matrix calls n/a is listed with its row note and counted on its own.
//
// The flow handlers (GameFlow, TreeScreen, Loading) live in Game/, which SimTests doesn't build (F-030): those
// rows pin the GameLogic gates and writers the handler calls, in the handler's order, and re-read the slot file
// after every write or refusal. Every slot carries different ids (AuthorizationFixtures.cs), so a read of the
// wrong slot shows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Kaiju.Game;
using Kaiju.Sim;
using static AuthzFixtures;

static class AuthorizationMatrixCheck
{
    public const string Player = "player", Unreadable = "Unreadable", Niv = "Not in this version";
    public static readonly string[] Columns = { Player, Unreadable, Niv };

    // The kinds a cell ends as.
    public const string Test = "test", NotApplicable = "n/a", Blocked = "blocked";

    public sealed class Cell
    {
        public string Op, Column, Kind, Note;
        public Action Run;
        public string Id => Op + " " + Column;
    }

    // The C exports in api-reference.md heading order: OP-001 to OP-025.
    public static readonly string[] Exports =
    {
        "kc_version", "kc_carve_sphere", "kc_label", "kc_islands", "kc_topple", "kc_region_bbox", "kc_cells_bounds",
        "kc_cells_move", "kc_mesher_create", "kc_mesher_destroy", "kc_mesh_region", "kc_mesh_copy", "kc_debris",
        "kc_sim_version", "kc_floors", "kc_gather", "kc_land", "kc_chunk_counts", "kc_part_info", "kc_wear",
        "kc_wear_copy", "kc_beam_at", "kc_cells", "kc_cells_copy", "kc_water_step",
    };

    // The command-line flags in api-reference.md heading order: OP-032 to OP-062 (OP-063: Unity's own arguments).
    public static readonly string[] Flags =
    {
        "-flow-smoke", "-flow-continue", "-flow-still", "-ui-gallery", "-quiet-window", "-windowed", "-graphics",
        "-audio-log", "-rampage-auto", "-rampage-hud", "-rampage-audio", "-rampage-clip", "-rampage-own",
        "-rampage-scout", "-rampage-frames", "-rampage-skip", "-rampage-blasts", "-rampage-leap", "-rampage-stats",
        "-rampage-seconds", "-rampage-timeup", "-rampage-derail", "-rampage-eye", "-rampage-stage", "-rampage-seed",
        "-rampage-time", "-rampage-weather", "-rampage-heli-deaths", "-slice-auto", "-slice-shot", "-slice-shot-at",
    };

    // The editor entry points: OP-064 to OP-069.
    public static readonly string[] Editor =
        { "SliceBuild.Ping", "SliceBuild.Build", "SliceBuild.Setup", "SliceBuild.BuildRampage", "SliceShot.ShaderErrors", "SliceShot.Still" };

    // The Godot reference: OP-070 to OP-081.
    public static readonly string[] Godot =
    {
        "KaijuBuckets", "KaijuBuilding", "KaijuCarve", "KaijuMesher", "KaijuSettle", "KaijuWalk", "KaijuWater",
        "--fx-pool-report", "--kaiju-rigid", "run_started", "run_ended", "upgrade_bought",
    };

    public const string FlagBlock = "needs a Unity player run with the flag; CI runs no player (F-030)";
    public const string EditorBlock = "needs a Unity editor run; CI runs no editor (F-030)";
    public const string GodotBlock = "Godot reference, not the system under test (director ruling 2026-12-03)";
    public const string NativeBlock = "the C export needs the native DLL; this run has SIM_NATIVE=off";

    // The matrix's row notes the n/a cells cite.
    static readonly Dictionary<int, string> RowNotes = new Dictionary<int, string>
    {
        { 1, "touches no save slot" },
        { 4, "a slot in this state can't be in play" },
        { 5, "adoption writes only the first Empty slot" },
    };

    static string Op(int n) => "OP-" + n.ToString("000");

    // Every cell of the matrix, in row order. `native`: whether this run loaded kaiju_core.
    public static List<Cell> Cells(bool native)
    {
        var cells = new List<Cell>();
        void Add(int n, string column, string kind, string note, Action run = null) =>
            cells.Add(new Cell { Op = Op(n), Column = column, Kind = kind, Note = note, Run = run });
        void NotApp(int n, int note)
        {
            Add(n, Unreadable, NotApplicable, $"n/a, {RowNotes[note]} ({note})");
            Add(n, Niv, NotApplicable, $"n/a, {RowNotes[note]} ({note})");
        }
        for (int n = 1; n <= 25; n++)
        {
            string export = Exports[n - 1];
            int op = n;
            if (native) Add(n, Player, Test, export, () => NativeRow(Op(op), export));
            else Add(n, Player, Blocked, NativeBlock + " (" + export + ")");
            NotApp(n, 1);
        }
        string[] simOps = { "new RampageSim", "Step", "End", "Result", "Dispose", "the event stream" };
        for (int n = 26; n <= 31; n++)
        {
            int op = n;
            Add(n, Player, Test, simOps[n - 26], () => SimRow(op));
            NotApp(n, 1);
        }
        for (int n = 32; n <= 63; n++)
        {
            Add(n, Player, Blocked, FlagBlock + " (" + (n <= 62 ? Flags[n - 32] : "Unity player arguments") + ")");
            NotApp(n, 1);
        }
        for (int n = 64; n <= 69; n++)
        {
            Add(n, Player, Blocked, EditorBlock + " (" + Editor[n - 64] + ")");
            NotApp(n, 1);
        }
        for (int n = 70; n <= 81; n++)
        {
            Add(n, Player, Blocked, GodotBlock + " (" + Godot[n - 70] + ")");
            NotApp(n, 1);
        }
        Add(82, Player, Test, "CONTINUE GAME", Op082Player);
        Add(82, Unreadable, Test, "CONTINUE GAME", Op082Unreadable);
        Add(82, Niv, Test, "CONTINUE GAME", Op082Niv);
        Add(83, Player, Test, "NEW KAIJU on a plate", () => Op083(Player));
        Add(83, Unreadable, Test, "NEW KAIJU on a plate", () => Op083(Unreadable));
        Add(83, Niv, Test, "NEW KAIJU on a plate", () => Op083(Niv));
        Add(84, Player, Test, "DELETE", () => Op084(Player));
        Add(84, Unreadable, Test, "DELETE", () => Op084(Unreadable));
        Add(84, Niv, Test, "DELETE", () => Op084(Niv));
        Add(85, Player, Test, "a titan picked", Op085Player);
        Add(85, Unreadable, Test, "a titan picked", Op085Unreadable);
        Add(85, Niv, Test, "a titan picked", Op085Niv);
        Action[] flow = { Op086, Op087, Op088, Op089, Op090, Op091, Op092, Op093, Op094 };
        for (int n = 86; n <= 94; n++)
        {
            Add(n, Player, Test, "game flow", flow[n - 86]);
            NotApp(n, 4);
        }
        Add(95, Player, Test, "legacy save adopted", Op095);
        NotApp(95, 5);
        Add(96, Player, Test, "first-load mark", Op096);
        NotApp(96, 1);
        return cells;
    }

    public static int Run(string repoRoot, bool native)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int failedBefore = Intake.Failed, passedBefore = Intake.Passed, blockedBefore = Intake.Blocked;
        var naByNote = new SortedDictionary<string, int>();
        int tested = 0;
        try
        {
            foreach (Cell cell in Cells(native))
            {
                if (cell.Kind == Test)
                {
                    current = cell.Id;
                    cell.Run();
                    tested++;
                }
                else if (cell.Kind == Blocked) Intake.Block(cell.Id + ": " + cell.Note);
                else naByNote[cell.Note] = naByNote.GetValueOrDefault(cell.Note) + 1;
            }
            current = "object";
            ObjectRows();
            current = "field";
            FieldRows();
            current = "transition";
            TransitionRows();
            current = "open question";
            EndlessCarriesIntoNormalRun();
            current = "F-027";
            ForcedGraphicsIsSaved();
        }
        finally
        {
            sim?.Dispose();
            sim = null;
            PlayerSettings.ResetDefaults();
        }
        foreach (var pair in naByNote) Console.WriteLine($"intake authz: {pair.Value} cells {pair.Key}");
        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake authz matrix: {tested} cells tested, {Intake.Blocked - blockedBefore} blocked, "
            + $"{naByNote.Values.Sum()} n/a; {Intake.Passed - passedBefore} checks passed, {failed} failed (native {(native ? "on" : "off")})");
        return failed;
    }

    // ---- helpers ----

    static string current = "";

    static void Ok(bool ok, string what) => Intake.Check(ok, current + ": " + what);

    static string S(Variant v) => Json.Stringify(v, "");

    static long L(GDict d, string key, long fallback = 0) => Num.I(d.Get(key, fallback));

    // The keys whose values differ between `a` and `b` (added or removed count).
    static string Diff(GDict a, GDict b)
    {
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Variant k in a.Keys()) keys.Add(Gd.Str(k));
        foreach (Variant k in b.Keys()) keys.Add(Gd.Str(k));
        return string.Join(",", keys.Where(k => !a.Has(k) || !b.Has(k) || S(a[k]) != S(b[k])));
    }

    static string Keys(params string[] keys) => string.Join(",", keys.OrderBy(k => k, StringComparer.Ordinal));

    static bool HasUnlock(GDict save, string titan) =>
        save.Get(UnlockKey(), Gd.Arr()).Obj is GArray<Variant> list && list.Has(titan);

    // Puts slot `slot` in column `column`'s state by cause `kind` (one of UnreadableKinds or NivKinds; "" for
    // player); call inside the DemoBuild Build(column, kind) returns.
    static void Setup(int slot, string column, string kind)
    {
        if (column == Player) Active(slot);
        else if (column == Unreadable) AuthzFixtures.Unreadable(slot, kind);
        else AuthzFixtures.Niv(slot, kind);
    }

    static DemoBuild Build(string column, string kind) =>
        new DemoBuild(column == Niv ? NivNeedsDemo(kind) : true);

    static string[] KindsOf(string column) =>
        column == Unreadable ? UnreadableKinds : column == Niv ? NivKinds : new[] { "" };

    // ---- OP-001 to OP-025: the C exports, called with no slot and no credential ----

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int IntFn();

    static IntPtr lib;

    static void NativeRow(string op, string export)
    {
        if (lib == IntPtr.Zero && !NativeLibrary.TryLoad("kaiju_core", Assembly.GetExecutingAssembly(), null, out lib))
        {
            Ok(false, "kaiju_core loads");
            return;
        }
        bool found = NativeLibrary.TryGetExport(lib, export, out IntPtr fn);
        Ok(found, export + " is exported and resolves for the process owner");
        if (!found) return;
        if (export == "kc_version")
        {
            int v = Marshal.GetDelegateForFunctionPointer<IntFn>(fn)();
            Ok(v == 1, "kc_version answers 1 with no argument: " + v);
        }
        else if (export == "kc_sim_version")
        {
            Ok(KaijuNative.kc_sim_version() == 1, "kc_sim_version answers 1 with no argument");
        }
        else if (export == "kc_label")
        {
            // A 2x2x2 block of material 1 with no fixtures: one grounded part, every cell labelled 1.
            var cells = Enumerable.Repeat((byte)1, 8).ToArray();
            var lab = new int[8];
            int parts = KaijuNative.kc_label(cells, new byte[256], 0, 2, 2, 2, lab);
            Ok(parts == 1 && lab.All(x => x == 1), $"kc_label labels a 2x2x2 block as one part: {parts}");
        }
    }

    // ---- OP-026 to OP-031: the sim, run by the process owner with no slot ----

    static RampageSim sim;
    static GArray<GDict> stepEvents;
    static GDict result;

    // A young croc's run in its city as the game builds it (RunStart.Prepare, Stats, Layout), on run `runIndex`
    // of a fixed seed; no slot is read or written.
    static RampageSim NewRun(long runIndex)
    {
        GDict save = SaveFile.NewSave(Croc, 7);
        save["runs"] = runIndex;
        RunRequest request = RunStart.Prepare(save, null);
        GDict stats = RunStart.Stats(request);
        return new RampageSim(stats, CityGrowth.ForStats(stats), RunStart.Layout(request), Seeds.Make("army", runIndex));
    }

    static void SimRow(int op)
    {
        if (op == 26)
        {
            sim = NewRun(0);
            Ok(sim != null && !sim.over, "new RampageSim builds a run from stats, tuning, a city and a seed alone");
        }
        else if (op == 27)
        {
            stepEvents = sim.Step(1.0 / 60.0, new Vector2(0.0, 0.0), false);
            Ok(stepEvents != null && !sim.over && sim.elapsed > 0.0, $"Step advances the run and returns its events (over {sim.over} {sim.endReason})");
        }
        else if (op == 28)
        {
            sim.End("ended", true);
            Ok(sim.over && sim.endReason == "ended", "End(\"ended\", now) ends the run at once with its reason");
        }
        else if (op == 29)
        {
            result = sim.Result();
            Ok(Gd.Str(result.Get("reason", "")) == "ended" && result.Has("rubble"), "Result carries the end reason and the biomass to bank");
        }
        else if (op == 30)
        {
            sim.Dispose();
            sim = null;
            Ok(true, "Dispose lets go of the run");
        }
        else
        {
            bool over = false;
            foreach (GDict e in stepEvents)
            {
                Ok(e.Has("type"), "every event names its type: " + S(e));
                over |= Gd.Str(e.Get("type", "")) == "run_over" && Gd.Str(e.Get("reason", "")) == "ended";
            }
            Ok(over, "the event stream carries run_over with the reason End was given");
        }
    }

    // ---- OP-082: CONTINUE GAME ----

    static void Op082Player()
    {
        foreach (bool demo in new[] { true, false })
        {
            using (new ScratchUser("authz"))
            using (new DemoBuild(demo))
            {
                Active(1);
                Active(2);
                Stamp(1, 0);
                Stamp(2, 10);
                string raw = Raw(2);
                SlotInfo info = SaveFile.Info(2);
                Ok(info.Taken && info.Readable && info.Continues, $"an Active slot is taken, readable and continues (demo {demo})");
                Ok(!TitleMenu.PlateOff(SlotMode.Continue, info), $"its CONTINUE plate is on (demo {demo})");
                Ok(SaveFile.LatestSlot() == 2, $"CONTINUE GAME resumes the newest Active slot, 2 (demo {demo})");
                GDict back = SaveFile.LoadGame(2);
                Ok(L(back, "seed") == SeedOf(2) && L(back, "specimen") == SpecimenOf(2), $"slot 2 loads its own seed and specimen (demo {demo})");
                Ok(Raw(2) == raw, $"reading the slot leaves its file as it was (demo {demo})");
            }
        }
    }

    static void Op082Unreadable()
    {
        foreach (string kind in UnreadableKinds)
        {
            using (new ScratchUser("authz"))
            {
                Active(1);
                AuthzFixtures.Unreadable(2, kind);
                Stamp(1, 0);
                Stamp(2, 10);
                string raw = Raw(2);
                SlotInfo info = SaveFile.Info(2);
                Ok(info.Taken && !info.Readable && !info.Continues, $"{kind}: the slot is taken, unreadable, not continuable");
                Ok(TitleMenu.PlateOff(SlotMode.Continue, info), $"{kind}: CONTINUE refuses the plate");
                Ok(SaveFile.LatestSlot() == 1, $"{kind}: CONTINUE GAME skips it though it is newest, and resumes slot 1");
                Ok(SaveFile.LoadGame(2).IsEmpty(), $"{kind}: nothing from the file loads into play");
                Ok(Raw(2) == raw, $"{kind}: the refused file is left byte for byte");
            }
        }
    }

    static void Op082Niv()
    {
        foreach (string kind in NivKinds)
        {
            using (new ScratchUser("authz"))
            using (new DemoBuild(NivNeedsDemo(kind)))
            {
                Active(1);
                AuthzFixtures.Niv(2, kind);
                Stamp(1, 0);
                Stamp(2, 10);
                string raw = Raw(2);
                SlotInfo info = SaveFile.Info(2);
                Ok(info.Taken && info.Readable && !info.Continues, $"{kind}: the slot is taken and readable but doesn't continue");
                Ok(TitleMenu.PlateOff(SlotMode.Continue, info), $"{kind}: CONTINUE refuses the plate");
                Ok(SaveFile.LatestSlot() == 1, $"{kind}: CONTINUE GAME skips it though it is newest, and resumes slot 1");
                Ok(SaveFile.Summary(SaveFile.LoadGame(2)) == "", $"{kind}: the title has no CONTINUE summary for it");
                Ok(Raw(2) == raw, $"{kind}: the refused file is left byte for byte");
            }
        }
    }

    // ---- OP-083: NEW KAIJU on a plate (asks first on a taken slot; writes nothing until OP-085) ----

    static void Op083(string column)
    {
        foreach (string kind in KindsOf(column))
        {
            using (new ScratchUser("authz"))
            using (Build(column, kind))
            {
                Ok(TitleMenu.AllEmpty(SaveFile.Slots()), $"{kind}: with no slot taken, NEW KAIJU goes straight to slot 1");
                Setup(2, column, kind);
                Active(3);
                string raw2 = Raw(2), raw3 = Raw(3);
                SlotInfo taken = SaveFile.Info(2), empty = SaveFile.Info(1);
                Ok(!TitleMenu.PlateOff(SlotMode.New, taken), $"{kind}: the NEW KAIJU plate is on for the taken slot");
                Ok(TitleMenu.NeedsConfirm(SlotMode.New, taken), $"{kind}: picking it asks before replacing the kaiju");
                Ok(!TitleMenu.NeedsConfirm(SlotMode.New, empty) && !TitleMenu.PlateOff(SlotMode.New, empty), $"{kind}: an Empty slot is on and asks nothing");
                Ok(!TitleMenu.AllEmpty(SaveFile.Slots()), $"{kind}: with a slot taken the title shows the plates");
                Ok(Raw(2) == raw2 && Raw(3) == raw3 && Raw(1) == null, $"{kind}: picking writes nothing to any slot");
            }
        }
    }

    // ---- OP-084: DELETE (asks first; removes only that slot's file) ----

    static void Op084(string column)
    {
        foreach (string kind in KindsOf(column))
        {
            using (new ScratchUser("authz"))
            using (Build(column, kind))
            {
                Active(1);
                Setup(2, column, kind);
                Active(3);
                string raw1 = Raw(1), raw3 = Raw(3);
                Ok(TitleMenu.DeleteQuestion(SaveFile.Info(2)) != "", $"{kind}: DELETE has a question to ask first");
                SaveFile.DeleteSave(2);
                Ok(Raw(2) == null && !SaveFile.Info(2).Taken, $"{kind}: the slot's file is removed and the slot shows Empty");
                Ok(Raw(1) == raw1 && Raw(3) == raw3, $"{kind}: slots 1 and 3 are left byte for byte");
            }
        }
    }

    // ---- OP-085: a titan picked (GameFlow.OnSpeciesChosen: CarryUnlocks, NewSave, demo flag, SaveGame) ----

    // What OnSpeciesChosen writes into slot `slot` for `species`, as the handler composes it.
    static GDict StartOver(int slot, string species)
    {
        GDict old = SaveFile.LoadGame(slot);
        GDict fresh = Campaign.CarryUnlocks(old, SaveFile.NewSave(species, SeedOf(slot) + 100));
        fresh["demo"] = Demo.Enabled();
        SaveFile.SaveGame(fresh, slot);
        return SaveFile.LoadGame(slot);
    }

    static void Op085Player()
    {
        foreach (bool demo in new[] { true, false })
        {
            using (new ScratchUser("authz"))
            using (new DemoBuild(demo))
            {
                GDict save = Active(2);
                save[UnlockKey()] = Gd.Arr("komodo");
                Put(save, 2);
                Active(3);
                string raw3 = Raw(3);
                List<CreationTitan> titans = CreationRack.Titans(save);
                Ok(titans.Any(t => t.Id == "croc" && t.Selectable), $"the croc is selectable on the rack (demo {demo})");
                Ok(titans.All(t => t.Selectable == (!t.Locked && Demo.Allows(t.Species))), $"a titan is selectable only when unlocked and allowed (demo {demo})");
                Ok(CreationRack.Shown(save).All(t => t.Selectable), $"the rack shows only selectable titans (demo {demo})");
                GDict back = StartOver(2, Croc);
                Ok(L(back, "specimen") == 1 && L(back, "runs") == 0 && L(back, "rubble") == 0 && L(back, "seed") == SeedOf(2) + 100,
                    $"slot 2 holds a fresh K-01 with its new seed (demo {demo}): " + S(back));
                Ok(HasUnlock(back, "komodo"), $"the titans the slot opened carry over (demo {demo})");
                Ok(back.Get("demo", false) == demo, $"the save is marked with the build it began in (demo {demo})");
                Ok(SaveFile.Info(2).Continues, $"the new kaiju continues in this build (demo {demo})");
                Ok(Raw(3) == raw3, $"slot 3 is left byte for byte (demo {demo})");
            }
        }
        // The handler takes any species id it is given (INV-5 deviation): the rack is the gate.
        using (new ScratchUser("authz"))
        using (new DemoBuild(true))
        {
            Ok(!CreationRack.Shown(new GDict()).Any(t => t.Species == OutsideDemo), "the demo rack never shows a species outside the demo");
            StartOver(2, OutsideDemo);
            Ok(SaveFile.Info(2).Taken && !SaveFile.Info(2).Continues, "a species outside the demo, handed in anyway, is written and then won't continue");
        }
    }

    static void Op085Unreadable()
    {
        foreach (string kind in UnreadableKinds)
        {
            using (new ScratchUser("authz"))
            {
                AuthzFixtures.Unreadable(2, kind);
                Active(3);
                string raw2 = Raw(2), raw3 = Raw(3);
                Ok(SaveFile.LoadGame(2).IsEmpty(), $"{kind}: start over reads nothing from the file");
                Ok(Raw(2) == raw2, $"{kind}: the file is kept until the new kaiju is written");
                GDict back = StartOver(2, Croc);
                Ok(L(back, "specimen") == 1 && L(back, "runs") == 0 && !HasUnlock(back, "komodo"), $"{kind}: the slot holds a fresh K-01 with nothing carried");
                Ok(SaveFile.Info(2).Readable && SaveFile.Info(2).Continues, $"{kind}: the slot is Active again");
                Ok(Raw(3) == raw3, $"{kind}: slot 3 is left byte for byte");
            }
        }
    }

    static void Op085Niv()
    {
        foreach (string kind in NivKinds)
        {
            using (new ScratchUser("authz"))
            using (new DemoBuild(NivNeedsDemo(kind)))
            {
                AuthzFixtures.Niv(2, kind);
                Active(3);
                string raw3 = Raw(3);
                GDict back = StartOver(2, Croc);
                Ok(L(back, "specimen") == 1 && L(back, "runs") == 0 && Gd.Str(back.Get("species", "")) == Croc, $"{kind}: the slot holds a fresh croc K-01");
                // D-145 wins over D-466 for a demo save in a full build (director 2026-12-03, Open question 4).
                bool keeps = kind != "demo save in full build";
                Ok(HasUnlock(back, "komodo") == keeps, $"{kind}: the old save's titans_unlocked {(keeps ? "survives" : "is dropped at")} the start over");
                Ok(SaveFile.Info(2).Continues, $"{kind}: the slot is Active again");
                Ok(Raw(3) == raw3, $"{kind}: slot 3 is left byte for byte");
            }
        }
    }

    // ---- OP-086 to OP-094: the game flow on an Active slot ----

    // OP-086: a city run started (GameFlow.StartRampage: lab card first, else Prepare, SaveGame, Intro).
    static void Op086()
    {
        using (new ScratchUser("authz"))
        {
            GDict save = Active(2);
            Active(3);
            string raw3 = Raw(3);
            GDict states = GlobeMissions.States(save);
            Ok(!GlobeMissions.Locked(states, "ostia_minor") && GlobeMissions.Locked(states, "aurelia"), "the first city is open and the capital LOCKED");
            Ok(!GlobeMissions.Open(states).Contains("aurelia"), "the globe's pick list leaves the LOCKED capital out");
            GDict before = save.Duplicate(true);
            RunRequest request = RunStart.Prepare(save, Continent("ostia_minor"), "", "", false, 2);
            SaveFile.SaveGame(save, 2);
            RunStart.Intro(save, request);
            Ok(request.continent == "ostia_minor" && !request.endless && request.slot == 2, "the run is the open city's, on slot 2");
            Ok(request.seed == SeedOf(2) && request.runIndex == RunsOf(2), "the run takes slot 2's own seed and run number");
            Ok(Diff(before, save) == Keys("intro_size", "last_time", "last_weather"), "the start writes only last_time, last_weather, intro_size: " + Diff(before, save));
            GDict back = SaveFile.LoadGame(2);
            Ok(Gd.Str(back["last_time"]) == request.time && Gd.Str(back["last_weather"]) == request.weather, "slot 2 holds the run's time and weather");
            Ok(Raw(3) == raw3, "slot 3 is left byte for byte");
            // LAUNCH and StartRampage don't re-check (INV-5 deviation): the globe's pick is the gate.
            RunRequest locked = RunStart.Prepare(save.Duplicate(true), Continent("aurelia"), "", "", false, 2);
            Ok(locked.continent == "aurelia", "Prepare doesn't re-check a LOCKED continent; only the globe's pick refuses it");
        }
    }

    // OP-087: a continent picked and its mission settled, WIN or LOSE (GlobeMissions.StandIn, Win, Lose).
    static void Op087()
    {
        using (new ScratchUser("authz"))
        {
            GDict save = Active(2);
            GDict def = Continent("ostia_minor");
            string before = S(save);
            MissionOutcome pending = GlobeMissions.StandIn(save, def);
            Ok(pending.pending && pending.id == "ostia_minor", "a stand-in mission owes its WIN / LOSE");
            GArray<Variant> offered = GlobeMissions.Offered(pending);
            Ok(offered.Size() == 3, "WIN offers the continent's bonuses: " + offered.Size());
            string bonus = Gd.Str(offered[0]);
            MissionOutcome lost = GlobeMissions.Lose(pending);
            Ok(S(lost.save) == before, "LOSE changes nothing");
            MissionOutcome won = GlobeMissions.Win(pending, bonus);
            GArray<Variant> conquered = won.save["conquered"];
            Ok(conquered.Has("ostia_minor") && Gd.Str(((GDict)won.save["bonuses"])["ostia_minor"]) == bonus, "WIN conquers it and keeps the picked bonus");
            Ok(Num.F(won.save["threat"]) == Num.F(def["threat"]), "Threat rises by the continent's share: " + S(won.save["threat"]));
            Ok(HasUnlock(won.save, "komodo"), "the first conquest unlocks the komodo");
            Ok(S(save) == before, "the input save is left as it was");
            MissionOutcome again = GlobeMissions.Win(GlobeMissions.StandIn(won.save, def), "bonus_ostia_minor_2");
            Ok(S(again.save) == S(won.save), "a second WIN of the same continent changes nothing (INV-10)");
            SaveFile.SaveGame(won.save, 2);
            Ok(SaveFile.LoadGame(2).Get("conquered", Gd.Arr()).Obj is GArray<Variant> c && c.Has("ostia_minor"), "slot 2 holds the conquest");
        }
    }

    // OP-088: the lab card shown before a rise (SaveFile.TakeLabCard, once per death).
    static void Op088()
    {
        using (new ScratchUser("authz"))
        {
            GDict save = Active(2);
            Ok(!SaveFile.TakeLabCard(save), "a save that owes no card shows none");
            Ok(SaveFile.NoteEnd(save, Result("defeated", 0)) && save.Get("lab_card", false) == true, "a death owes the card");
            Ok(SaveFile.TakeLabCard(save) && save.Get("lab_card", false) == false, "the card shows and the flag clears before it shows");
            Ok(!SaveFile.TakeLabCard(save), "the card shows once");
            SaveFile.SaveGame(save, 2);
            Ok(SaveFile.LoadGame(2).Get("lab_card", true) == false, "slot 2 holds the cleared flag");
        }
    }

    // OP-089: END RAMPAGE (the pause menu: RampageSim.End("ended")).
    static void Op089()
    {
        RampageSim run = NewRun(1);
        try
        {
            GArray<GDict> events = run.Step(1.0 / 60.0, new Vector2(0.0, 0.0), false);
            run.End("ended", true);
            bool raised = false;
            foreach (GDict e in events) raised |= Gd.Str(e.Get("type", "")) == "run_over";
            Ok(run.over && raised, "END RAMPAGE ends the run and raises run_over");
            Ok(Gd.Str(run.Result()["reason"]) == "ended", "the result carries reason ended, which OP-090 banks");
        }
        finally
        {
            run.Dispose();
        }
    }

    // OP-090: a run finished and banked (SaveFile.Bank).
    static void Op090()
    {
        using (new ScratchUser("authz"))
        using (new DemoBuild(false))
        {
            GDict save = Active(2);
            Active(3);
            string raw3 = Raw(3);
            GDict before = save.Duplicate(true);
            SaveFile.Bank(save, Result("ended", 500), false);
            Ok(L(save, "rubble") == RubbleOf(2) + 500 && L(save, "runs") == RunsOf(2) + 1, "END RAMPAGE banks its biomass and a run (INV-8)");
            Ok(L(save, "specimen") == SpecimenOf(2) + 1 && save["lab_card"] == true, "an ended run is a death: the next rise is a new specimen with the card owed");
            Ok(Diff(before, save) == Keys("best", "city_seconds", "lab_card", "rubble", "runs", "specimen"), "a normal bank writes only its fields: " + Diff(before, save));
            SaveFile.SaveGame(save, 2);
            Ok(L(SaveFile.LoadGame(2), "rubble") == RubbleOf(2) + 500, "slot 2 holds the banked biomass");
            Ok(Raw(3) == raw3, "slot 3 is left byte for byte");
            GDict endless = Active(2).Duplicate(true);
            GDict endlessBefore = endless.Duplicate(true);
            SaveFile.Bank(endless, Result("defeated", 500), true);
            Ok(Diff(endlessBefore, endless) == Keys("lab_card", "specimen"), "an Endless death banks only the specimen and card (INV-11): " + Diff(endlessBefore, endless));
        }
    }

    // OP-091: WIN / LOSE owed after a real city's run (GlobeMissions.AfterRun).
    static void Op091()
    {
        using (new ScratchUser("authz"))
        {
            GDict save = Active(2);
            RunRequest city = RunStart.Prepare(save.Duplicate(true), Continent("ostia_minor"), "", "", false, 2);
            RunRequest endless = RunStart.Prepare(save.Duplicate(true), null, "", "", true, 2);
            MissionOutcome after = GlobeMissions.AfterRun(save, city, Result("ended", 10));
            Ok(after.pending && after.id == "ostia_minor", "a real city's run owes its WIN / LOSE");
            Ok(!GlobeMissions.AfterRun(save, endless, Result("ended", 10)).pending, "an Endless run owes nothing");
            Ok(!GlobeMissions.AfterRun(save, null, Result("ended", 10)).pending, "no run request owes nothing");
            MissionOutcome won = GlobeMissions.Win(after, Gd.Str(GlobeMissions.Offered(after)[0]));
            Ok(won.save.Get("conquered", Gd.Arr()).Obj is GArray<Variant> c && c.Has("ostia_minor"), "its WIN conquers the city's continent");
        }
    }

    // OP-092: a tree node bought (TreeScreen.Bought: UpgradeTree.Buy, TreeText.Bank, SaveGame, DemoOver).
    static void Op092()
    {
        using (new ScratchUser("authz"))
        using (new DemoBuild(true))
        {
            GDict save = Active(2);
            UpgradeTree tree = TreeText.TreeOf(save);
            long rubble = L(save, "rubble");
            long cost = tree.Cost("claws");
            long price = tree.Buy("claws", rubble);
            Ok(price == cost && price > 0 && tree.Level("claws") == 1, "an open, affordable node is bought at its price");
            GDict before = save.Duplicate(true);
            TreeText.Bank(save, tree, rubble - price);
            Ok(Diff(before, save) == Keys("levels", "rubble"), "the buy writes only levels and rubble: " + Diff(before, save));
            SaveFile.SaveGame(save, 2);
            GDict back = SaveFile.LoadGame(2);
            Ok(L(back, "rubble") == rubble - cost && Num.I(((GDict)back["levels"]).Get("claws", 0L)) == 1, "slot 2 holds the level and the rest of the bank");
            Ok(!TreeText.DemoOver(save, tree), "one node is not the demo's end");
        }
    }

    // OP-093: ENDLESS MODE from the tree (gate: demo_done; GameFlow.StartRampage(null, true)).
    static void Op093()
    {
        using (new ScratchUser("authz"))
        using (new DemoBuild(true))
        {
            GDict save = Active(2);
            save["demo_done"] = true;
            RunRequest request = RunStart.Prepare(save, null, "", "", true, 2);
            Ok(request.endless && request.continent == "" && request.slot == 2, "ENDLESS MODE starts a plain rampage on slot 2");
            GDict undone = Active(3);
            RunRequest ungated = RunStart.Prepare(undone, null, "", "", true, 3);
            Ok(ungated.endless, "Prepare doesn't re-check demo_done; only the tree's button is gated (INV-5 deviation)");
        }
    }

    // OP-094: the demo end screen (shown once demo_done is set; its Endless start is OP-093's).
    static void Op094()
    {
        using (new ScratchUser("authz"))
        using (new DemoBuild(true))
        {
            GDict save = Active(2);
            UpgradeTree tree = TreeText.TreeOf(save);
            foreach (string id in tree.order) tree.levels[id] = tree.MaxLevel(id);
            Ok(TreeText.DemoOver(save, tree), "owning every node ends the demo");
            save["demo_done"] = true;
            Ok(!TreeText.DemoOver(save, tree), "the end shows once: with demo_done set it doesn't again");
            using (new DemoBuild(false)) Ok(!TreeText.DemoOver(save.Duplicate(true), tree), "a full build has no demo end");
        }
    }

    // ---- OP-095: the legacy save adopted (SaveFile.AdoptLegacy, on any slot check) ----

    const string LegacyText = "{\"version\": 4, \"species\": \"reptilian\", \"runs\": 3, \"rubble\": 99, \"seed\": 4242}";

    static void Op095()
    {
        using (new ScratchUser("authz"))
        {
            UserDir.WriteText(SaveFile.LegacyPath, LegacyText);
            Ok(SaveFile.HasSave(1), "a slot check adopts the legacy save into slot 1");
            GDict back = SaveFile.LoadGame(1);
            Ok(L(back, "runs") == 3 && L(back, "seed") == 4242 && L(back, "version") == SaveFile.Version, "slot 1 holds it, brought up to this version");
            Ok(RawFile(SaveFile.LegacyPath) == null && RawFile(SaveFile.LegacyBackup) == LegacyText, "the old file is kept as the backup, unchanged");
            Ok(Raw(2) == null && Raw(3) == null, "no other slot is written");
            SaveFile.HasSave(2);
            Ok(Raw(2) == null, "it is adopted once");
        }
        using (new ScratchUser("authz"))
        {
            Active(1);
            Active(2);
            Active(3);
            string raws = Raw(1) + Raw(2) + Raw(3);
            UserDir.WriteText(SaveFile.LegacyPath, LegacyText);
            SaveFile.HasSave(1);
            Ok(Raw(1) + Raw(2) + Raw(3) == raws && RawFile(SaveFile.LegacyPath) == LegacyText, "with no slot empty nothing moves");
        }
        using (new ScratchUser("authz"))
        {
            UserDir.WriteText(SaveFile.LegacyPath, BadJson);
            SaveFile.HasSave(1);
            Ok(Raw(1) == null && RawFile(SaveFile.LegacyPath) == BadJson, "an unreadable legacy file is left where it is");
        }
    }

    // ---- OP-096: the first-load mark (Loading.HideWhenDrawn: FirstLoad.Done) ----

    static void Op096()
    {
        using (new ScratchUser("authz"))
        {
            Ok(FirstLoad.Pending("build-a"), "a fresh install owes the first-load note");
            Ok(FirstLoad.Done("build-a") && RawFile(FirstLoad.FILE) == "build-a", "the mark names the build that loaded");
            Ok(!FirstLoad.Pending("build-a") && FirstLoad.Pending("build-b"), "the note is owed again only by another build");
            Ok(Enumerable.Range(1, SaveFile.SlotCount()).All(n => Raw(n) == null), "the mark writes no slot");
        }
    }

    // ---- object level: one slot never reads or writes another ----

    static void ObjectRows()
    {
        using (new ScratchUser("authz"))
        {
            for (int n = 1; n <= 3; n++) Active(n);
            current = "OBJ-1 SaveGame to one slot";
            string raw1 = Raw(1), raw3 = Raw(3);
            GDict two = SaveFile.LoadGame(2);
            two["rubble"] = 5L;
            SaveFile.SaveGame(two, 2);
            Ok(Raw(1) == raw1 && Raw(3) == raw3, "writing slot 2 leaves slots 1 and 3 byte for byte");
            current = "OBJ-2 LoadGame per slot";
            Ok(Enumerable.Range(1, 3).All(n => L(SaveFile.LoadGame(n), "seed") == SeedOf(n) && L(SaveFile.LoadGame(n), "specimen") == SpecimenOf(n)), "each slot loads its own seed and specimen");
            current = "OBJ-3 SaveGame without a slot";
            SaveFile.Slot = 3;
            GDict three = SaveFile.LoadGame();
            three["runs"] = 77L;
            raw1 = Raw(1);
            string raw2 = Raw(2);
            SaveFile.SaveGame(three);
            Ok(L(SaveFile.LoadGame(3), "runs") == 77 && Raw(1) == raw1 && Raw(2) == raw2, "the slot in play is the only one written");
            current = "OBJ-4 the plate list";
            UserDir.WriteText(SaveFile.PathOf(SaveFile.SlotCount() + 1), Json.Stringify(SaveFile.NewSave(Croc, 1), ""));
            UserDir.WriteText(SaveFile.PathOf(0), Json.Stringify(SaveFile.NewSave(Croc, 1), ""));
            List<SlotInfo> slots = SaveFile.Slots();
            Ok(slots.Count == SaveFile.SlotCount() && slots.Select(s => s.Slot).SequenceEqual(Enumerable.Range(1, SaveFile.SlotCount())), "the title lists slots 1..save.slots and no file outside them");
            current = "OBJ-5 DeleteSave outside the slots";
            raw1 = Raw(1);
            raw2 = Raw(2);
            raw3 = Raw(3);
            SaveFile.DeleteSave(SaveFile.SlotCount() + 1);
            Ok(Raw(1) == raw1 && Raw(2) == raw2 && Raw(3) == raw3, "deleting a file past the last slot leaves every slot");
            current = "OBJ-6 every file stays in the player folder";
            var names = Directory.GetFiles(UserDir.Root).Select(p => Path.GetFileName(p)).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Ok(names.All(x => x.StartsWith("save_slot_", StringComparison.Ordinal)), "only slot files are in the folder: " + string.Join(",", names));
        }
        using (new ScratchUser("authz"))
        {
            current = "OBJ-7 CONTINUE follows the file times";
            Active(1);
            Active(2);
            Stamp(1, 20);
            Stamp(2, 10);
            int first = SaveFile.LatestSlot();
            Stamp(1, 5);
            Ok(first == 1 && SaveFile.LatestSlot() == 2, "the newest continuable slot is picked, by the times set");
        }
        using (new ScratchUser("authz"))
        {
            current = "OBJ-8 adoption skips blocking slots";
            AuthzFixtures.Unreadable(1, "bad json");
            using (new DemoBuild(true)) AuthzFixtures.Niv(2, "species outside the demo");
            string raw1 = Raw(1), raw2 = Raw(2);
            UserDir.WriteText(SaveFile.LegacyPath, LegacyText);
            SaveFile.HasSave(1);
            Ok(Raw(1) == raw1 && Raw(2) == raw2 && L(SaveFile.LoadGame(3), "seed") == 4242, "the legacy save lands in the Empty slot 3, never over a blocking slot");
        }
        using (new ScratchUser("authz"))
        {
            current = "OBJ-9 an unreadable slot reads as nothing";
            AuthzFixtures.Unreadable(2, "newer version");
            Active(1);
            SlotInfo info = SaveFile.Info(2);
            Ok(info.Specimen == "" && info.Summary == "" && info.Runs == 0 && info.Rubble == 0, "no field of the newer file reaches the plate");
        }
    }

    // ---- field level: which fields each writer changes ----

    static void Writes(string writer, string want, GDict before, GDict after, bool protectedFields = true)
    {
        current = "FLD " + writer;
        string got = Diff(before, after);
        Ok(got == want, $"writes only {{{want}}}: {got}");
        if (protectedFields)
        {
            string[] guarded = { "demo", "demo_done", UnlockKey() };
            Ok(!got.Split(',').Any(k => guarded.Contains(k)), "never writes demo, demo_done or titans_unlocked");
        }
    }

    static void FieldRows()
    {
        using (new ScratchUser("authz"))
        {
            GDict save;
            GDict before;
            using (new DemoBuild(true))
            {
                save = Active(2);
                before = save.Duplicate(true);
                SaveFile.Bank(save, Result("won", 50), false);
                Writes("Bank, normal run, demo build", Keys("best", "city_seconds", "rubble", "runs", "totals"), before, save);
            }
            using (new DemoBuild(false))
            {
                save = Active(2);
                before = save.Duplicate(true);
                SaveFile.Bank(save, Result("won", 50), false);
                Writes("Bank, normal run, full build", Keys("best", "city_seconds", "rubble", "runs"), before, save);
            }
            save = Active(2);
            before = save.Duplicate(true);
            SaveFile.Bank(save, Result("won", 50), true);
            Writes("Bank, Endless run with no death", "", before, save);
            save = Active(2);
            before = save.Duplicate(true);
            SaveFile.NoteEnd(save, Result("time", 0));
            Writes("NoteEnd, a death", Keys("lab_card", "specimen"), before, save);
            before = save.Duplicate(true);
            SaveFile.TakeLabCard(save);
            Writes("TakeLabCard", Keys("lab_card"), before, save);
            save = Active(2);
            before = save.Duplicate(true);
            RunRequest request = RunStart.Prepare(save, Continent("carthago"), "", "", false, 2);
            Writes("RunStart.Prepare", Keys("last_time", "last_weather"), before, save);
            before = save.Duplicate(true);
            RunStart.Intro(save, request);
            Writes("RunStart.Intro", Keys("intro_size"), before, save);
            save = Active(2);
            UpgradeTree tree = TreeText.TreeOf(save);
            long price = tree.Buy("claws", L(save, "rubble"));
            before = save.Duplicate(true);
            TreeText.Bank(save, tree, L(save, "rubble") - price);
            Writes("TreeText.Bank", Keys("levels", "rubble"), before, save);
            save = Active(2);
            GDict won = Campaign.Conquer(save, Continent("thule"), "bonus_thule_1");
            Writes("Campaign.Conquer", Keys("bonuses", "conquered", "threat", UnlockKey()), save, won, false);
            current = "FLD Campaign.Conquer, the bonus id";
            GDict odd = Campaign.Conquer(Active(2), Continent("thule"), "not_offered");
            Ok(Gd.Str(((GDict)odd["bonuses"])["thule"]) == "not_offered", "stores the bonus id it is given without checking it was offered");
            GDict fresh = SaveFile.NewSave(Croc, 1);
            GDict old = Active(2);
            old[UnlockKey()] = Gd.Arr("komodo");
            Writes("Campaign.CarryUnlocks", Keys(UnlockKey()), SaveFile.NewSave(Croc, 1), Campaign.CarryUnlocks(old, fresh), false);
        }
        // UpgradeTree.Buy refuses what CanBuy refuses, and changes no level when it does (INV-7).
        using (new DemoBuild(true))
        {
            GDict save = SaveFile.NewSave(Croc, 1);
            const long Plenty = 1000000000L;
            UpgradeTree tree = TreeText.TreeOf(save);
            current = "FLD UpgradeTree.Buy, requirement not owned";
            Ok(tree.Buy("stride", Plenty) == 0 && tree.Level("stride") == 0, "a node whose requirement isn't owned isn't bought");
            current = "FLD UpgradeTree.Buy, ring closed";
            Ok(!tree.RingOpen(tree.Ring("scales")) && tree.Buy("scales", Plenty) == 0 && tree.Level("scales") == 0, "a node in a closed ring isn't bought");
            current = "FLD UpgradeTree.Buy, bank short";
            Ok(tree.Buy("claws", tree.Cost("claws") - 1) == 0 && tree.Level("claws") == 0, "a node the bank doesn't cover isn't bought");
            current = "FLD UpgradeTree.Buy, maxed";
            tree.levels["claws"] = tree.MaxLevel("claws");
            Ok(tree.Buy("claws", Plenty) == 0 && tree.Level("claws") == tree.MaxLevel("claws"), "a maxed node isn't bought past its max");
        }
    }

    // ---- transitions (docs/domain/user-model.md, docs/domain/features.md) ----

    static void State(int slot, bool taken, bool readable, bool continues, string what)
    {
        SlotInfo i = SaveFile.Info(slot);
        Ok(i.Taken == taken && i.Readable == readable && i.Continues == continues, what + $": taken {i.Taken}, readable {i.Readable}, continues {i.Continues}");
    }

    static void TransitionRows()
    {
        using (new ScratchUser("authz"))
        {
            current = "TRN Empty -> Active (new kaiju)";
            State(2, false, false, false, "slot 2 starts Empty");
            StartOver(2, Croc);
            State(2, true, true, true, "a new kaiju makes it Active");
            current = "TRN Active -> Empty (delete)";
            SaveFile.DeleteSave(2);
            State(2, false, false, false, "delete makes it Empty");
            foreach (string kind in UnreadableKinds)
            {
                current = $"TRN Unreadable ({kind}) -> Active (start over)";
                AuthzFixtures.Unreadable(2, kind);
                State(2, true, false, false, "the slot is Unreadable");
                StartOver(2, Croc);
                State(2, true, true, true, "start over makes it Active");
                current = $"TRN Unreadable ({kind}) -> Empty (delete)";
                AuthzFixtures.Unreadable(2, kind);
                SaveFile.DeleteSave(2);
                State(2, false, false, false, "delete makes it Empty");
            }
            foreach (string kind in NivKinds)
            {
                using (new DemoBuild(NivNeedsDemo(kind)))
                {
                    current = $"TRN Not in this version ({kind}) -> Active (start over)";
                    AuthzFixtures.Niv(2, kind);
                    State(2, true, true, false, "the slot is Not in this version");
                    StartOver(2, Croc);
                    State(2, true, true, true, "start over makes it Active");
                    current = $"TRN Not in this version ({kind}) -> Empty (delete)";
                    AuthzFixtures.Niv(2, kind);
                    SaveFile.DeleteSave(2);
                    State(2, false, false, false, "delete makes it Empty");
                }
            }
            current = "TRN Active (demo save) -> Not in this version (full build)";
            using (new DemoBuild(true)) StartOver(2, Croc);
            using (new DemoBuild(true)) State(2, true, true, true, "a demo save is Active in the demo");
            string raw = Raw(2);
            using (new DemoBuild(false)) State(2, true, true, false, "the same file is Not in this version in the full game");
            Ok(Raw(2) == raw, "the build changes the state, not the file");
        }
        current = "TRN continent LOCKED -> AVAILABLE -> CONQUERED, Threat to 100";
        {
            GDict save = SaveFile.NewSave(Croc, 1);
            var regular = new List<string>();
            string capital = "";
            foreach (GDict def in Content.Continents())
            {
                if (Gd.Truthy(def.Get("capital", false))) capital = Gd.Str(def["id"]);
                else regular.Add(Gd.Str(def["id"]));
            }
            for (int i = 0; i < regular.Count; i++)
            {
                GDict states = GlobeMissions.States(save);
                Ok(GlobeMissions.Locked(states, capital), $"the capital stays LOCKED with {i} of {regular.Count} conquered");
                Ok(GlobeMissions.StateOf(states, regular[i]) != Campaign.State.CONQUERED, regular[i] + " isn't conquered yet");
                save = Campaign.Conquer(save, Continent(regular[i]), "bonus_" + regular[i] + "_1");
                double threat = Num.F(save["threat"]);
                bool last = i == regular.Count - 1;
                Ok(last ? threat == Campaign.THREAT_FULL : threat <= Campaign.THREAT_CAP, $"Threat after {i + 1} conquests is {threat} (INV-9)");
                Ok(GlobeMissions.StateOf(GlobeMissions.States(save), regular[i]) == Campaign.State.CONQUERED, regular[i] + " is CONQUERED");
            }
            Ok(GlobeMissions.StateOf(GlobeMissions.States(save), capital) == Campaign.State.AVAILABLE, "every other continent conquered opens the capital");
        }
        current = "TRN specimen and lab card on a death";
        {
            GDict save = SaveFile.NewSave(Croc, 1);
            SaveFile.NoteEnd(save, Result("won", 0));
            Ok(L(save, "specimen") == 1 && save["lab_card"] == false, "a run that isn't a death keeps the specimen and owes no card");
            foreach (string death in SaveFile.Deaths)
            {
                long was = L(save, "specimen");
                SaveFile.NoteEnd(save, Result(death, 0));
                Ok(L(save, "specimen") == was + 1 && SaveFile.TakeLabCard(save) && !SaveFile.TakeLabCard(save), death + ": one specimen up, one card (INV-13)");
            }
        }
        current = "TRN first load pending -> done";
        using (new ScratchUser("authz"))
        {
            Ok(FirstLoad.Pending("b") && FirstLoad.Done("b") && !FirstLoad.Pending("b"), "the mark moves from pending to done once");
        }
    }

    // ---- Open question (new): an Endless start writes last_time, last_weather and intro_size, and the next
    // normal run reads them. Characterization only: whether INV-11 covers these fields is unruled. ----

    static void EndlessCarriesIntoNormalRun()
    {
        current = "OQ Endless start fields read by the next normal run";
        using (new DemoBuild(true))
        {
            GDict control = SaveFile.NewSave(Croc, 9);
            RunRequest alone = RunStart.Prepare(control, Continent("ostia_minor"), "", "", false, 2);
            RunStart.Intro(control, alone);

            GDict save = SaveFile.NewSave(Croc, 9);
            GDict before = save.Duplicate(true);
            RunRequest endless = RunStart.Prepare(save, null, "", "", true, 2);
            RunStart.Intro(save, endless);
            SaveFile.Bank(save, Result("won", 500), true);
            Ok(Diff(before, save) == Keys("intro_size", "last_time", "last_weather"), "an Endless start and bank leave last_time, last_weather and intro_size: " + Diff(before, save));
            RunRequest next = RunStart.Prepare(save, Continent("ostia_minor"), "", "", false, 2);
            RunStart.Intro(save, next);
            Ok(alone.fullIntro, "with no Endless run first, the first city run plays the whole intro");
            Ok(next.fullIntro == (endless.tier != next.tier), $"after an Endless run the city run's intro follows the Endless run's size (tiers {endless.tier}, {next.tier}): full {next.fullIntro}");
            Ok(Content.Weathers().Size() > 1 && next.weather != endless.weather, $"the city run's weather avoids the Endless run's ({endless.weather} then {next.weather})");
            Ok(Content.PlayTimes().Size() == 1 && next.time == endless.time, $"one play time in data, so the time repeats ({endless.time} then {next.time})");
        }
    }

    // ---- F-027: the -graphics comment says a forced level is never saved; saving writes it ----

    static void ForcedGraphicsIsSaved()
    {
        current = "F-027 a forced graphics level reaches settings.json";
        using (new ScratchUser("authz"))
        {
            PlayerSettings.ResetDefaults();
            PlayerSettings.Graphics = "high";
            PlayerSettings.Save();
            PlayerSettings.LoadSaved(false);
            Ok(PlayerSettings.Graphics == "high", "the stored level reads back");
            // What SettingsApply.ForceGraphics does for -graphics potato: the forced level into the live setting.
            PlayerSettings.Graphics = "potato";
            PlayerSettings.Save(); // as quitting does (GameFlow.WantsToQuit saves settings)
            GDict file = Json.ParseDict(RawFile(PlayerSettings.FILE));
            Ok(Gd.Str(((GDict)file["display"])["graphics"]) == "potato", "PlayerSettings.Save writes whatever Graphics holds, so the forced level replaces the stored one");
            PlayerSettings.ResetDefaults();
        }
    }
}
