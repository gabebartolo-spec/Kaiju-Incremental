// intake:testing-user-flows: characterization of the open findings the journeys touch, pinned as the code is today.
// F-006 to F-010 are DESIGN.md drifts: which side is meant is the owner's call, so each check pins the code and no
// "intended" twin is written (director, 2026-12-03). F-018 is in Rampage/ and SliceGame.cs, which SimTests doesn't
// build (F-030): its check reads the source, and the intended behaviour is one BLOCKED row.
using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Kaiju.Game;
using Kaiju.Sim;
using static AuthzFixtures;
using Opt = Kaiju.Game.PlayerSettings;

static class IntakeFlowFindingsCheck
{
    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        CityFall();
        Combo(repoRoot);
        TreeData();
        Graphics();
        Flags(repoRoot);
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake flow findings: {ran} checks, {failed} failed");
        return failed;
    }

    // A croc's first Ostia Minor run as the globe's LAUNCH requests it, on slot 2's ids.
    static RunRequest FirstRun()
    {
        GDict save = SaveFactory.Make(Croc, SeedOf(2), SpecimenOf(2), RunsOf(2), RubbleOf(2));
        return RunStart.Prepare(save, Content.Continent("ostia_minor"), "", "", 2);
    }

    // F-006: the city falls at 100% of its in-arena chunks; 90% (between DESIGN.md's 85% and the code's 100%) is
    // not a fall.
    static void CityFall()
    {
        using (new ScratchUser("flowfind"))
        {
            FlowReplay.WithSim(FirstRun(), sim =>
            {
                sim.Step(1.0 / 60.0, new Vector2(0.0, 0.0), false);
                long total = sim.chunksTotal;
                bool alive = sim.hp > 0.0 && sim.timeLeft > 0.0 && total > 0;
                sim.chunksDestroyed = (long)Math.Ceiling(total * 0.9);
                string at90 = RampageSimParts.OverReason(sim);
                sim.chunksDestroyed = total - 1;
                string short1 = RampageSimParts.OverReason(sim);
                sim.chunksDestroyed = total;
                string atAll = RampageSimParts.OverReason(sim);
                Intake.Check(alive && at90 == "" && short1 == "",
                    $"F-006: 90% and all but one of the city's {total} in-arena chunks destroyed don't end the run: '{at90}', '{short1}'");
                Intake.Check(atAll == "city_fallen", "F-006: the city falls only when every in-arena chunk is destroyed: " + atAll);
                return 0;
            });
        }
    }

    // F-007: a rampage result has no best_combo, and tuning holds no combo.
    static void Combo(string repoRoot)
    {
        using (new ScratchUser("flowfind"))
        {
            GDict result = FlowReplay.WithSim(FirstRun(), sim =>
            {
                sim.Step(1.0 / 60.0, new Vector2(0.0, 0.0), false);
                sim.End("ended", true);
                return RunTally.Result(sim);
            });
            Intake.Check(!result.Has("best_combo") && result.Has("rubble"), "F-007: a rampage result has no best_combo key");
            string tuning = File.ReadAllText(Path.Combine(repoRoot, "data", "tuning.json"));
            Intake.Check(tuning != null && !tuning.Contains("combo", StringComparison.OrdinalIgnoreCase), "F-007: data/tuning.json holds no combo setting");
        }
    }

    // F-008 and F-009: the croc's Death Blast prices and run length with an empty tree.
    static void TreeData()
    {
        var tree = new UpgradeTree(Content.Upgrades(), new GDict(), Croc);
        long b1 = tree.Cost("death_blast1"), b2 = tree.Cost("death_blast2"), b3 = tree.Cost("death_blast3");
        Intake.Check(b1 == 120 && b2 == 4633 && b3 == 9560, $"F-008: the croc pays {b1} / {b2} / {b3} biomass for Overload, Meltdown, Supernova");
        double seconds = Num.F(UpgradeTree.RunStats(Content.Section("kaiju"), Content.SpeciesDef(Croc), tree)["run_seconds"]);
        Intake.Check(seconds == 40.0, $"F-009: with no timer nodes the croc's rampage lasts {seconds} s");
    }

    // F-010: with no level picked, a 1080-px screen starts on High and a 2160-px one on Medium.
    static void Graphics()
    {
        string graphics = Opt.Graphics;
        int height = Opt.ScreenHeight;
        try
        {
            Opt.Graphics = "";
            Opt.ScreenHeight = 1080;
            string at1080 = Opt.GraphicsLevel();
            Opt.ScreenHeight = 2160;
            string at2160 = Opt.GraphicsLevel();
            Intake.Check(at1080 == "high" && at2160 == "medium", $"F-010: the default graphics level is {at1080} at 1080 px and {at2160} at 2160 px");
        }
        finally
        {
            Opt.Graphics = graphics;
            Opt.ScreenHeight = height;
        }
    }

    // F-018: the numeric capture flags are parsed with Parse and no fallback.
    static void Flags(string repoRoot)
    {
        string scripts = Path.Combine(repoRoot, "unity", "Assets", "Scripts");
        string rampage = File.ReadAllText(Path.Combine(scripts, "Rampage", "RampageGame.cs"));
        string slice = File.ReadAllText(Path.Combine(scripts, "SliceGame.cs"));
        string argInt = IntakeFlowCheck.Body(rampage, "ArgInt") ?? "";
        Intake.Check(argInt.Contains("int.Parse(") && !argInt.Contains("TryParse") && !argInt.Contains("catch"),
            "F-018: RampageGame.ArgInt parses a -rampage-* value with int.Parse, no TryParse or catch");
        Intake.Check(Regex.IsMatch(rampage, @"fixedEye\s*=.*float\.Parse\(") && Regex.IsMatch(slice, @"shotAt\s*=\s*float\.Parse\("),
            "F-018: -rampage-eye and -slice-shot-at are parsed with float.Parse");
        bool threw = false;
        try
        {
            int.Parse("abc", CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            threw = true;
        }
        Intake.Check(threw, "F-018: the call ArgInt makes throws FormatException on a non-numeric value such as abc");
        Intake.Block("F-018 intended (a bad -rampage-* or -slice-shot-at value falls back to the default) needs a Unity player run with the flag (F-030)");
    }
}
