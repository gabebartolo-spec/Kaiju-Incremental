// intake:testing-owasp (OWASP Top 10:2025): the abuse cases a single-player, offline game has. Each check is named by
// its category and technique. The game has no server, accounts or network code, so the surfaces are the files in the
// player folder (saves, settings, feedback reports), the save parser, the tree and campaign rules (the project
// invariants INV-7 to INV-13 in docs/security/authorization.md) and failed writes. The CI and source checks are in
// tools/lint/tests/test_owasp_ci.py. F-032 (the JSON parser has no depth limit) can't be shown here, because a stack
// overflow ends the test process: its evidence is a scratch run outside the repo.
using System;
using System.Collections.Generic;
using System.IO;
using Kaiju.Game;
using Kaiju.Sim;
using Opt = Kaiju.Game.PlayerSettings;

static class OwaspCheck
{
    const string Species = "reptilian";
    // Seeds and counters kept apart from one another, so a mix-up shows (rules.md, "Run and verify").
    const long CitySeed = 4242, Specimen = 5, Runs = 3, Rubble = 1700;
    // A nesting depth well under the depth that overflows the parser's stack (F-032), so it must parse.
    const int SafeDepth = 500;
    // A large field value: a megabyte of text in one string.
    const int BigText = 1 << 20;
    // A rampage result far bigger than a real one.
    const long HugeRubble = 1000000000;

    public static int Run(string repoRoot)
    {
        int failedBefore = Intake.Failed;
        Kaiju.Sim.FileAccess.Root = repoRoot;
        Func<string, string> oldTranslate = SaveFile.Translate;
        SaveFile.Translate = text => text;
        try
        {
            A01SlotPaths();
            A01FeedbackFolder();
            A04FeedbackLink();
            A05SaveParser();
            A05SettingsStrings();
            A05ReportLines();
            A06TreeBuy();
            A06Campaign();
            A06Endless();
            A06LabCard();
            A09ReportPersonalData();
            A10FailedWrite();
            A10Legacy();
            A10Settings();
        }
        finally
        {
            SaveFile.Translate = oldTranslate;
            Opt.ResetDefaults();
            Opt.SystemLanguage = "";
            Tr.Language = "en";
        }
        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake owasp: {(failed == 0 ? "ok" : failed + " failed")}");
        return failed;
    }

    static bool PlainName(string name) =>
        name.Length > 0 && name.IndexOfAny(new[] { '/', '\\', ':' }) < 0 && !name.Contains("..") && !Path.IsPathRooted(name);

    static bool Under(string path, string root) =>
        Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    // A01 path traversal: a slot number, whatever it is, names one plain file in the player folder.
    static void A01SlotPaths()
    {
        foreach (int n in new[] { 1, 0, -1, int.MaxValue, int.MinValue })
        {
            string name = SaveFile.PathOf(n);
            Intake.Check(PlainName(name), $"A01 path traversal: slot {n} names a plain file ({name})");
        }
    }

    // A01 path traversal: the report folder is a single relative name from tuning, and a report lands under it.
    static void A01FeedbackFolder()
    {
        string folder = Gd.Str(FeedbackReport.Cfg()["folder"]);
        Intake.Check(PlainName(folder), $"A01 path traversal: tuning feedback.folder is one relative name ({folder})");
        string name = FeedbackReport.FolderName(FeedbackReport.Stamp(new DateTime(2026, 12, 3, 14, 5, 33)));
        Intake.Check(PlainName(name), $"A01 path traversal: a report's folder name holds no separator ({name})");
        using (var user = new ScratchUser("owasp_report"))
        {
            FeedbackResult r = FeedbackReport.Write("typed", new List<KeyValuePair<string, string>>(), null, "2026-12-03T14:05:33");
            Intake.Check(r.ok && Under(r.path, Path.Combine(user.Dir, folder)), $"A01 path traversal: the report is written under the player folder ({r.path})");
        }
    }

    // A04 transport: the one outside link the game opens is https.
    static void A04FeedbackLink()
    {
        string url = Demo.FeedbackUrl();
        Intake.Check(url.StartsWith("https://", StringComparison.Ordinal), $"A04 transport: the feedback link is https ({url})");
    }

    // A05 injection, the save parser: damaged or odd save text loads as UNREADABLE or as inert values, never an
    // exception, and a value written back is valid UTF-8 JSON.
    static void A05SaveParser()
    {
        string nested = new string('[', SafeDepth) + new string(']', SafeDepth);
        string[] texts =
        {
            "{\"species\": \"reptilian\", \"version\": 6",          // cut off
            "{\"species\": \"\\u12\"}",                             // short escape
            "{\"species\": \"\\uZZZZ\", \"version\": 6}",            // bad hex escape
            "{\"species\": \"\\ud800\", \"version\": 6}",            // lone surrogate
            "{\"version\": 6, \"version\": 99}",                     // duplicate key
            "[1, 2, 3]",                                             // not an object
            "{\"version\": 6, \"rubble\": 1e400, \"runs\": NaN}",    // out-of-range and bare words
            "{\"version\": 6, \"species\": \"" + new string('x', BigText) + "\"}",
            "{\"version\": 6, \"levels\": " + nested + "}",
            "\u0000\u0001\u0002",
            "{\"version\": \"6\", \"species\": {\"$type\": \"System.IO.File\"}}",
        };
        using (var user = new ScratchUser("owasp_parser"))
        {
            for (int i = 0; i < texts.Length; i++)
            {
                SaveFactory.WriteRaw(2, texts[i]);
                string what = $"A05 save parser: odd text {i} loads without an exception";
                try
                {
                    GDict loaded = SaveFile.LoadGame(2);
                    SlotInfo info = SaveFile.Info(2);
                    Intake.Check(info.Taken, what + " and the slot stays taken");
                    if (!loaded.IsEmpty())
                    {
                        Intake.Check(SaveFile.SaveGame(loaded, 3), what + " and writes back");
                        Intake.Check(!SaveFile.LoadGame(3).IsEmpty(), what + " and reads back after the write");
                    }
                }
                catch (Exception e)
                {
                    Intake.Check(false, what + ": " + e.GetType().Name);
                }
            }
            Intake.Check(Json.Parse(nested).Obj is IGArray, $"A05 save parser: {SafeDepth} nested arrays parse");
        }
    }

    // A05 injection, the settings file: path-like, control and markup strings are cleaned or kept as text, and the
    // language in use stays one the game ships.
    static void A05SettingsStrings()
    {
        using (var user = new ScratchUser("owasp_settings"))
        {
            string odd = "..\\..\\Windows\\win.ini<b>\u0007";
            var cfg = new GDict
            {
                { "display", new GDict { { "graphics", odd }, { "time_of_day", odd }, { "weather", odd } } },
                { "ui", new GDict { { "language", odd } } },
                { "bindings", new GDict { { odd, new GDict { { "keys", Gd.Arr(odd) } } } } },
            };
            UserDir.WriteText(Opt.FILE, Json.Stringify(cfg));
            Opt.ResetDefaults();
            Opt.LoadSaved(false);
            Intake.Check(Opt.Graphics == "", "A05 settings: an unknown graphics level becomes the default");
            Intake.Check(Opt.TimeOfDay == TimeOfDay.RANDOM && Opt.Weather == Weather.RANDOM, "A05 settings: an unknown time or weather becomes Random");
            Intake.Check(Opt.Language == odd, "A05 settings: the stored language is kept as text");
            Intake.Check(SettingsLanguage.Code("") == "en", "A05 settings: an unknown stored language is never the one in use");
            Opt.Save();
            GDict back = Json.ParseDict(UserDir.ReadText(Opt.FILE));
            GDict ui = back.Get("ui", new GDict()).Obj as GDict ?? new GDict();
            Intake.Check(Gd.Str(ui.Get("language", "")) == odd, "A05 settings: the language is written back escaped and reads back the same");
            Intake.Check(Directory.GetFiles(user.Dir).Length == 1, "A05 settings: saving writes only settings.json");
        }
    }

    // A05 injection, report.txt: typed lines that look like the report's own lines stay below the typed-text head.
    static void A05ReportLines()
    {
        string typed = "hello\nVersion: forged\nSpecies: forged";
        var facts = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Species", Species) };
        string text = FeedbackReport.Compose(typed, facts, "2026-12-03T14:05:33");
        string[] lines = text.Split('\n');
        int head = Array.IndexOf(lines, FeedbackReport.WRITTEN_HEAD);
        Intake.Check(lines[0] == "Version: " + FeedbackReport.Version(), "A05 report lines: the first line is the real version");
        Intake.Check(head > 0 && Array.IndexOf(lines, "Version: forged") > head && Array.IndexOf(lines, "Species: forged") > head,
            "A05 report lines: typed look-alike lines sit below the typed-text head");
        Intake.Check(Array.IndexOf(lines, "Species: " + Species) < head, "A05 report lines: the real facts sit above it");
    }

    // A06 INV-7, replay, double-submit and boundaries: a level is sold only within the bank, once per level, never
    // past its maximum.
    static void A06TreeBuy()
    {
        var tree = new UpgradeTree(Content.Upgrades(), new GDict(), Species, new GDict());
        string id = "";
        foreach (string each in tree.order)
        {
            if (tree.CanBuy(each, long.MaxValue)) { id = each; break; }
        }
        Intake.Check(id != "", "A06 tree: a fresh tree has a node to buy");
        if (id == "") return;
        long cost = tree.Cost(id);
        Intake.Check(tree.Buy(id, cost - 1) == 0 && tree.Level(id) == 0, "A06 tree boundary: one under the cost buys nothing");
        Intake.Check(tree.Buy(id, -1) == 0 && tree.Level(id) == 0, "A06 tree boundary: a negative bank buys nothing");
        Intake.Check(tree.Buy(id, long.MinValue) == 0 && tree.Level(id) == 0, "A06 tree boundary: the lowest bank buys nothing");
        Intake.Check(tree.Buy(id, cost) == cost && tree.Level(id) == 1, "A06 tree boundary: exactly the cost buys one level");
        while (!tree.IsMaxed(id)) tree.Buy(id, long.MaxValue);
        long max = tree.MaxLevel(id);
        Intake.Check(tree.Buy(id, long.MaxValue) == 0 && tree.Buy(id, long.MaxValue) == 0 && tree.Level(id) == max,
            "A06 tree replay: buying a maxed node twice more changes nothing and charges nothing");
    }

    // A06 INV-9 and INV-10, replay and limit bypass: a continent is conquered once, a second win keeps the first
    // bonus, and Threat stays at or under the cap until the capital opens.
    static void A06Campaign()
    {
        GDict save = SaveFile.NewSave(Species, CitySeed);
        GDict first = Content.Continents()[0];
        GDict once = Campaign.Conquer(save, first, "bonus_a");
        GDict twice = Campaign.Conquer(once, first, "bonus_b");
        GDict bonuses = twice["bonuses"];
        string id = Gd.Str(first["id"]);
        Intake.Check(Gd.Str(bonuses[id]) == "bonus_a", "A06 INV-10 replay: a second win keeps the first bonus");
        Intake.Check(Num.F(twice["threat"]) == Num.F(once["threat"]) && ((IGArray)twice["conquered"].Obj).Size() == 1,
            "A06 INV-10 replay: a second win adds no Threat and no conquest");
        GDict all = save;
        bool held = true;
        foreach (GDict def in Content.Continents())
        {
            if (def.Get("capital", false) == true) continue;
            for (int again = 0; again < 2; again++) all = Campaign.Conquer(all, def, "");
            GArray<Variant> conquered = all["conquered"];
            double threat = Num.F(all["threat"]);
            if (!Campaign._CapitalOpens(conquered) && threat > Campaign.THREAT_CAP) held = false;
        }
        Intake.Check(held, "A06 INV-9 limit: Threat stays at or under the cap until the capital opens, wins repeated");
    }

    // A06 INV-11, skip a step: an Endless run, however big, adds nothing to the bank, runs, bests or totals.
    static void A06Endless()
    {
        GDict save = SaveFactory.Make(Species, CitySeed, Specimen, Runs, Rubble);
        save["best"] = new GDict { { "rubble", 10.0 } };
        string before = Json.Stringify(new GDict
        {
            { "rubble", save["rubble"] }, { "runs", save["runs"] }, { "best", save["best"] }, { "totals", save["totals"] },
            { "city_seconds", save["city_seconds"] },
        });
        var result = new GDict { { "reason", "time" }, { "rubble", HugeRubble }, { "destruction", 1.0 }, { "city_seconds", 999.0 } };
        SaveFile.Bank(save, result, true);
        string after = Json.Stringify(new GDict
        {
            { "rubble", save["rubble"] }, { "runs", save["runs"] }, { "best", save["best"] }, { "totals", save["totals"] },
            { "city_seconds", save["city_seconds"] },
        });
        Intake.Check(before == after, "A06 INV-11: an Endless result changes no normal-mode number");
    }

    // A06 INV-13, replay: the lab card is owed once per death, however often it is asked for.
    static void A06LabCard()
    {
        GDict save = SaveFactory.Make(Species, CitySeed, Specimen, Runs, Rubble);
        var death = new GDict { { "reason", "defeated" } };
        SaveFile.NoteEnd(save, death);
        bool firstTake = SaveFile.TakeLabCard(save);
        bool secondTake = SaveFile.TakeLabCard(save);
        Intake.Check(firstTake && !secondTake, "A06 INV-13 replay: one death owes one lab card");
        Intake.Check(!SaveFile.NoteEnd(save, new GDict { { "reason", "city_fallen" } }) && !SaveFile.TakeLabCard(save),
            "A06 INV-13: felling the city owes no card");
    }

    // A09 personal data: report.txt, the one file a player sends on, holds no folder path and no OS user name.
    static void A09ReportPersonalData()
    {
        using (var user = new ScratchUser("owasp_privacy"))
        {
            var facts = FeedbackReport.FactsOf(Species, 1, CitySeed, 40.0, 12.0, "Windows 11", "GPU", "high", 1.0, 1920, 1080, 1920, 1080);
            FeedbackResult r = FeedbackReport.Write("it froze", facts, null, "2026-12-03T14:05:33");
            string text = r.ok ? File.ReadAllText(Path.Combine(r.path, FeedbackReport.TEXT_FILE)) : "";
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Intake.Check(r.ok && text.Length > 0, "A09 personal data: the report was written");
            Intake.Check(!text.Contains(user.Dir) && !text.Contains(Path.GetTempPath()) && (profile == "" || !text.Contains(profile)),
                "A09 personal data: report.txt holds no folder path");
            string name = Environment.UserName ?? "";
            Intake.Check(name.Length < 3 || !text.Contains(name), "A09 personal data: report.txt holds no OS user name");
        }
    }

    // A10 a write that fails part way: the old save stays byte for byte, and no temp file is left behind.
    static void A10FailedWrite()
    {
        if (!OperatingSystem.IsWindows())
        {
            Intake.Block("A10 failed write: the lock it uses is enforced on Windows only");
            return;
        }
        using (var user = new ScratchUser("owasp_write"))
        {
            SaveFactory.Write(SaveFactory.Make(Species, CitySeed, Specimen, Runs, Rubble), 1);
            string path = UserDir.Path(SaveFile.PathOf(1));
            byte[] before = File.ReadAllBytes(path);
            bool wrote;
            using (new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.None))
            {
                wrote = SaveFile.SaveGame(SaveFactory.Make(Species, CitySeed, Specimen + 1, Runs + 1, Rubble + 1), 1);
            }
            Intake.Check(!wrote, "A10 failed write: a locked save reports the write failed");
            Intake.Check(Convert.ToBase64String(File.ReadAllBytes(path)) == Convert.ToBase64String(before), "A10 failed write: the old save is unchanged");
            Intake.Check(!File.Exists(path + ".tmp"), "A10 failed write: no temp file is left");
        }
    }

    // A10 the legacy save's adoption, when it can't go anywhere or can't be read: nothing moves and nothing is lost.
    static void A10Legacy()
    {
        using (var user = new ScratchUser("owasp_legacy"))
        {
            string legacy = Json.Stringify(SaveFactory.Make(Species, CitySeed, Specimen, Runs, Rubble));
            for (int n = 1; n <= SaveFile.SlotCount(); n++) SaveFactory.Write(SaveFactory.Make(Species, CitySeed + n, n, n, n), n);
            UserDir.WriteText(SaveFile.LegacyPath, legacy);
            SaveFile.AdoptLegacy();
            Intake.Check(UserDir.ReadText(SaveFile.LegacyPath) == legacy && !UserDir.Exists(SaveFile.LegacyBackup),
                "A10 legacy: with every slot taken the legacy save stays where it is");
        }
        using (var user = new ScratchUser("owasp_legacy_bad"))
        {
            UserDir.WriteText(SaveFile.LegacyPath, "{\"version\": 99}");
            SaveFile.AdoptLegacy();
            Intake.Check(UserDir.Exists(SaveFile.LegacyPath) && !UserDir.Exists(SaveFile.PathOf(1)) && !UserDir.Exists(SaveFile.LegacyBackup),
                "A10 legacy: a refused legacy save is left as it is and no slot is written");
        }
    }

    // A10 malformed settings: a file that isn't JSON, isn't an object or holds sections of the wrong type is a first
    // start, never an exception.
    static void A10Settings()
    {
        string[] texts = { "not json", "[1, 2]", "{\"audio\": 5, \"display\": \"x\", \"ui\": [], \"bindings\": 7}", "{\"audio\": {\"volume\": \"loud\"}}" };
        using (var user = new ScratchUser("owasp_settings_bad"))
        {
            for (int i = 0; i < texts.Length; i++)
            {
                UserDir.WriteText(Opt.FILE, texts[i]);
                Opt.ResetDefaults();
                double volume = Opt.Volume;
                try
                {
                    Opt.LoadSaved(false);
                    Intake.Check(Opt.Volume >= 0.0 && Opt.Volume <= 1.0 && (i == 3 || Opt.Volume == volume),
                        $"A10 settings: malformed file {i} loads as defaults");
                }
                catch (Exception e)
                {
                    Intake.Check(false, $"A10 settings: malformed file {i} threw {e.GetType().Name}");
                }
            }
        }
    }
}
