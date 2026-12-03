// intake:testing-user-flows: the seven journeys of docs/flows/user-flow.md, each played end to end through the
// replayed handlers (IntakeFlowFixtures.cs) on the real save files of a scratch player folder, re-reading the slot
// file after every step. One method per journey, each with the parity cases of its screens and one negative
// variant. Access-matrix cells are cited by operation id rather than tested again (AuthorizationMatrixCheck.cs).
//
// The UI half of every journey is the game's own driver, -flow-smoke (GameFlow.SmokeTick), which needs a built
// player and a window: each journey has one BLOCKED row naming what the smoke presses and what it never does
// (F-030). HandlerPin keeps the replays honest: it fails when a handler's calls change in the source.
//
// Seeds: FreshSeed is pinned (PIN); slots 2 and 3 take AuthzFixtures' distinct ids (slot 2: seed 7002,
// specimen 5, runs 21, biomass 2037); a run's army stream is its run number. No clock, no random.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kaiju.Game;
using Kaiju.Sim;
using static AuthzFixtures;
using static FlowReplay;

static class IntakeFlowCheck
{
    const long PIN = 9100;
    const string Real = "ostia_minor", Capital = "aurelia";
    const string Smoke = "UI flow via -flow-smoke needs a built Unity player and a window; no build or unity/Library here, and windowed runs go only through gpu_slot.sh (F-030)";

    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        J1Title();
        J2Creation();
        J3Globe();
        J4Rampage();
        J5Results();
        J6Tree();
        J7DemoEnd();
        HandlerPin(repoRoot);
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake flows: {ran} checks, {failed} failed");
        return failed;
    }

    static string journey = "";

    static void Check(bool ok, string what) => Intake.Check(ok, $"flows {journey}: {what}");

    // A scratch player folder with the seed pinned, inside the given build.
    static IDisposable[] Fresh(bool demo)
    {
        var user = new ScratchUser("flow");
        var build = new DemoBuild(demo);
        SaveFile.PinnedSeed = PIN;
        return new IDisposable[] { build, user };
    }

    static void Done(IDisposable[] scope)
    {
        foreach (IDisposable d in scope) d.Dispose();
    }

    // ---- J1: launch and the title ----

    static void J1Title()
    {
        journey = "J1 title";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            Check(f.ShowTitle() == 0 && TitleMenu.AllEmpty(SaveFile.Slots()), "an empty folder: no CONTINUE, NEW KAIJU goes straight to slot 1");
            f.NewGame(1);
            Check(f.Now == "Creation" && Raw(1) == null, "NEW KAIJU into slot 1 opens creation and writes nothing yet (OP-083)");

            // Two kaiju: slot 2 newest, slot 3 older and saved before saves had a city seed.
            Active(2);
            GDict seedless = SaveFactory.Make(Croc, 0, SpecimenOf(3), RunsOf(3), RubbleOf(3));
            seedless.Erase("seed");
            Put(seedless, 3);
            Stamp(2, 10);
            Stamp(3, 0);
            string raw2 = Raw(2), raw3 = Raw(3);
            Check(f.ShowTitle() == 2 && !TitleMenu.AllEmpty(SaveFile.Slots()), "CONTINUE resumes the newest slot, 2");
            f.ContinueSlot(2);
            Check(f.Now == "Globe" && L(f.Save, "seed") == SeedOf(2) && L(f.Save, "specimen") == SpecimenOf(2), "CONTINUE on slot 2 plays slot 2's own kaiju on the globe");
            Check(Raw(2) == raw2 && Raw(3) == raw3, "continuing a seeded save writes nothing");
            f.ContinueSlot(3);
            GDict disk3 = SaveFile.LoadGame(3);
            Check(f.Now == "Globe" && L(f.Save, "seed") == PIN && L(disk3, "seed") == PIN, "a save with no city seed draws one on CONTINUE and it is written: " + L(disk3, "seed"));
            Check(L(disk3, "runs") == RunsOf(3) && L(disk3, "rubble") == RubbleOf(3) && Raw(2) == raw2, "only the seed is added; slot 2 is left byte for byte");
            Stamp(3, 0);
            raw3 = Raw(3);

            // DELETE the slot CONTINUE would resume.
            f.ShowTitle();
            Check(TitleMenu.DeleteQuestion(SaveFile.Info(2)) != "", "DELETE asks before it removes the slot (OP-084)");
            f.DeleteSlot(2);
            Check(Raw(2) == null && !SaveFile.Info(2).Taken, "DELETE removes slot 2's file");
            Check(f.ShowTitle() == 3 && Raw(3) == raw3, "CONTINUE now resumes slot 3, which is left byte for byte");

            // Quitting from the title (Quit.Now): the settings are written, no slot.
            string graphics = PlayerSettings.Graphics;
            PlayerSettings.LoadSaved(false);
            PlayerSettings.Save();
            Check(RawFile(PlayerSettings.FILE) != null && Raw(3) == raw3 && Raw(1) == null && Raw(2) == null, "quitting writes the settings file and no slot");
            PlayerSettings.Graphics = graphics;

            // Negative variant: the newest slot is Unreadable (OP-082 Unreadable, cited).
            Unreadable(2, "bad json");
            Stamp(2, 20);
            string bad = Raw(2);
            Check(TitleMenu.PlateOff(SlotMode.Continue, SaveFile.Info(2)), "the CONTINUE plate of an Unreadable newest slot is off");
            Check(f.ShowTitle() == 3 && Raw(2) == bad, "CONTINUE skips it for slot 3, and the file is left byte for byte");
            f.DeleteSlot(2);
            f.NewGame(2);
            Check(f.Save.IsEmpty() && Raw(2) == null, "after DELETE, NEW KAIJU on slot 2 starts from nothing");
            f.SpeciesChosen(Croc);
            Check(SaveFile.Info(2).Continues && L(SaveFile.LoadGame(2), "specimen") == 1 && f.Now == "Globe", "the new kaiju makes slot 2 Active again");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J1 title: {Smoke}. The smoke presses the gear and BACK, NEW KAIJU, the slot plates (two unreadable plates shown off) and, in a second process, CONTINUE; it never presses DELETE, the start-over question or the exit button");
    }

    // ---- J2: kaiju creation ----

    static int CrocIndex(CreationSteps steps) => steps.Titans.FindIndex(t => t.Species == Croc);

    // Ticks the lab until `step` or Done, checking CanBack on every tick; false when Back was offered after INJECT.
    static bool TickTo(CreationSteps steps, CreationStep step, bool injected)
    {
        bool backHeld = true;
        for (int i = 0; i < 100000 && steps.Step != step && steps.Step != CreationStep.Done; i++)
        {
            steps.Tick();
            if (injected && steps.CanBack) backHeld = false;
        }
        return backHeld;
    }

    static void J2Creation()
    {
        journey = "J2 creation";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            GDict old = Active(2);
            old[UnlockKey()] = Gd.Arr("komodo");
            Put(old, 2);
            Active(3);
            string raw2 = Raw(2), raw3 = Raw(3);
            Check(TitleMenu.NeedsConfirm(SlotMode.New, SaveFile.Info(2)) && TitleMenu.StartOverQuestion(SaveFile.Info(2)) != "", "NEW KAIJU on taken slot 2 asks to start over first");

            // Back out at the dish.
            f.NewGame(2);
            var steps = new CreationSteps(f.Save);
            Check(CrocIndex(steps) >= 0 && steps.CanBack, "the rack offers the croc and Back");
            steps.Pick(CrocIndex(steps));
            TickTo(steps, CreationStep.Dish, false);
            Check(steps.Step == CreationStep.Dish && steps.CanBack, "at the dish Back is still offered");
            f.ShowTitle();
            Check(f.Now == "Title" && Raw(2) == raw2 && Raw(3) == raw3, "Back at the dish returns to the title with slot 2 untouched");

            // Through to the new kaiju.
            f.NewGame(2);
            steps = new CreationSteps(f.Save);
            steps.Pick(CrocIndex(steps));
            TickTo(steps, CreationStep.Dish, false);
            steps.Inject();
            // Negative variant: Back after INJECT is refused on every tick of the injection, and nothing is written.
            bool backHeld = TickTo(steps, CreationStep.Done, true);
            Check(backHeld, "after INJECT SPECIAL K, Back is refused until the species is made");
            Check(steps.Step == CreationStep.Done && steps.Species == Croc, "the lab hands back the croc: " + steps.Species);
            Check(Raw(2) == raw2, "nothing is written while the lab plays");
            f.SpeciesChosen(steps.Species);
            GDict back = SaveFile.LoadGame(2);
            Check(L(back, "specimen") == 1 && L(back, "runs") == 0 && L(back, "rubble") == 0 && L(back, "seed") == PIN, "slot 2 holds a fresh K-01 on the pinned seed (OP-085)");
            Check(back.Get(UnlockKey(), Gd.Arr()).Obj is GArray<Variant> u && u.Has("komodo"), "the titans slot 2 had opened carry over within the demo (Open question 4, ruled 2026-12-03)");
            Check(back.Get("demo", false) == true && SaveFile.Info(2).Continues && f.Now == "Globe", "the save is marked demo and continues; the globe follows");
            Check(Raw(3) == raw3, "slot 3 is left byte for byte");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J2 creation: {Smoke}. The smoke's CreationDriver plays the first genome and INJECT itself; Back at the rack or dish is never pressed");
    }

    // ---- J3: the globe campaign ----

    static void J3Globe()
    {
        journey = "J3 globe";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            Active(2);
            Active(3);
            string raw3 = Raw(3);
            f.ContinueSlot(2);
            GDict states = GlobeMissions.States(f.Save);
            Check(!GlobeMissions.Locked(states, Real) && GlobeMissions.Locked(states, Capital), "a new campaign opens Ostia Minor and LOCKS the capital");
            // Parity, hidden: the LOCKED capital is left out of the pick list; LAUNCH would take it (OP-086, INV-5 deviation with intent, cited).
            Check(!GlobeMissions.Open(states).Contains(Capital), "the globe's pick list leaves the LOCKED capital out");

            // A real city: LAUNCH starts the rampage request and writes the start.
            f.Launch(Content.Continent(Real));
            RunRequest req = f.Pending;
            GDict disk = SaveFile.LoadGame(2);
            Check(!f.LabCardShown && f.Now == "Rampage" && req != null && req.continent == Real && req.slot == 2, "LAUNCH on Ostia Minor starts its rampage on slot 2");
            Check(req.seed == SeedOf(2) && req.runIndex == RunsOf(2), "the run takes slot 2's seed and run number (INV-12)");
            Check(Gd.Str(disk.Get("last_time", "")) == req.time && Gd.Str(disk.Get("last_weather", "")) == req.weather, "slot 2 holds the run's time and weather before it plays");
            Check(!disk.Has("intro_size") && L(f.Save, "intro_size") == req.tier, "intro_size is set in play but not on disk until the run is banked");

            // A stand-in continent: open once the three real cities are conquered.
            GDict won3 = SaveFile.LoadGame(2);
            foreach (string id in new[] { Real, "carthago", "thule" }) won3 = Campaign.Conquer(won3, Content.Continent(id), "");
            Put(won3, 2);
            f = new FlowReplay();  // the game reopened: the Ostia Minor run above was never played
            f.ContinueSlot(2);
            string standIn = OpenStandIn(f.Save);
            Check(standIn != "", "with the real cities conquered the globe offers a stand-in continent");
            if (standIn != "")
            {
                string before = Raw(2);
                f.Launch(Content.Continent(standIn));
                Check(f.Owed != null && f.Owed.pending && f.Now == "Globe" && f.Pending == null, "LAUNCH on a stand-in opens its WIN / LOSE over the globe, no rampage");
                GArray<Variant> offered = GlobeMissions.Offered(f.Owed);
                // Offered, changes state: LOSE writes the save unchanged.
                MissionOutcome pending = f.Owed;
                f.GlobeMissionDone(GlobeMissions.Lose(pending));
                Check(f.Now == "Tree" && JsonOf(SaveFile.LoadGame(2)) == JsonOf(SaveFile.Migrate(Kaiju.Game.Json.ParseDict(before))), "LOSE goes to the tree and the slot holds the same save");
                f.ContinueSlot(2);
                f.Launch(Content.Continent(standIn));
                string bonus = offered.Size() > 0 ? Gd.Str(offered[0]) : "";
                f.GlobeMissionDone(GlobeMissions.Win(f.Owed, bonus));
                GDict after = SaveFile.LoadGame(2);
                Check(f.Now == "Tree" && Conquered(after, standIn), $"WIN conquers {standIn} and the slot holds it (OP-087)");
                Check(bonus == "" || Gd.Str(((GDict)after["bonuses"]).Get(standIn, "")) == bonus, "the picked bonus is kept");
            }

            // Negative variant: a death owed shows the lab card first, once (INV-13).
            GDict dead = SaveFile.LoadGame(2);
            dead["lab_card"] = true;
            Put(dead, 2);
            f.ContinueSlot(2);
            f.Launch(Content.Continent(Real));
            Check(f.LabCardShown && f.Pending == null && f.Now == "Globe", "with a death owed LAUNCH shows the lab card and starts no run");
            Check(SaveFile.LoadGame(2).Get("lab_card", true) == false, "the cleared flag is written before the card shows (OP-088)");
            f.StartRampage(Content.Continent(Real), false);
            Check(!f.LabCardShown && f.Pending != null && f.Now == "Rampage", "the card's time up starts the run; the card is not shown again");
            Check(Raw(3) == raw3, "slot 3 is left byte for byte");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J3 globe: {Smoke}. The smoke presses LAUNCH on the first real city and notes the lab card; it never picks a stand-in continent or cancels a pick");
    }

    // ---- J4: the rampage ----

    static void J4Rampage()
    {
        journey = "J4 rampage";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            Active(2);
            f.ContinueSlot(2);
            f.Launch(Content.Continent(Real));
            RunRequest req = f.Pending;
            string started = Raw(2);
            GDict a = Play(req), b = Play(req);
            Check(a != null, "the run ends by itself with no input");
            if (a != null)
            {
                string reason = Gd.Str(a["reason"]);
                Check(reason == "time" || reason == "defeated", "with no input the run ends on the clock or a defeat: " + reason);
                Check(b != null && JsonOf(a) == JsonOf(b), "the same request plays the same run twice (INV-12)");
            }
            GDict ended = Play(req, 3.0);
            Check(ended != null && Gd.Str(ended["reason"]) == "ended", "END RAMPAGE ends the run with reason ended (OP-089)");
            Check(Raw(2) == started, "the rampage writes nothing to the slot while it plays");

            // Closing the window mid-run banks the run as it stands (GameFlow.BankUnfinished; Open question 5, ruled
            // 2026-12-03: quitting is an end). The run stopped at 3 s stands in for the sim's result at the close.
            GDict before = SaveFile.LoadGame(2);
            Check(L(before, "runs") == RunsOf(2) && L(before, "rubble") == RubbleOf(2) && Gd.Str(before["last_time"]) == req.time,
                "before the close the slot holds only the run's start: its time and weather");
            if (ended != null)
            {
                f.BankUnfinished(ended);
                GDict disk = SaveFile.LoadGame(2);
                Check(L(disk, "runs") == RunsOf(2) + 1 && L(disk, "rubble") == RubbleOf(2) + L(ended, "rubble"),
                    $"a run closed mid-play banks one run and its {L(ended, "rubble")} biomass to the slot on disk");
            }
        }
        finally
        {
            Done(s);
        }
        Intake.Block("flows J4 rampage: pause refused once the run is over or the kaiju is dying (RampageGame.Update) is in Rampage/, which SimTests doesn't build (F-030)");
        Intake.Block($"flows J4 rampage: {Smoke}. The smoke pauses, opens PHOTO MODE and the report, RESUMEs and lets the clock end the run; it never presses END RAMPAGE, SETTINGS from pause, or cancel on a load error");
    }

    // ---- J5: results and the city's outcome ----

    static void J5Results()
    {
        journey = "J5 results";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            Active(2);
            Active(3);
            string raw3 = Raw(3);
            f.ContinueSlot(2);
            f.Launch(Content.Continent(Real));
            GDict result = Play(f.Pending);
            Check(result != null, "the city's run ends");
            if (result == null) return;
            long earned = Num.I(result["rubble"]);
            string label = f.OnFinished(result);
            GDict disk = SaveFile.LoadGame(2);
            Check(f.Now == "Results" && L(disk, "rubble") == RubbleOf(2) + earned && L(disk, "runs") == RunsOf(2) + 1, $"the run is banked and written: {earned} biomass, one run (OP-090)");
            Check(L(disk, "specimen") == SpecimenOf(2) + 1 && disk.Get("lab_card", false) == true, "the run's end is a death: a new specimen, the lab card owed");
            Check(f.Owed.pending && f.Owed.id == Real && label == "BACK", "a real city owes its WIN / LOSE, so the button reads BACK (OP-091)");
            string banked = Raw(2);
            f.ResultsGo();
            Check(f.Now == "Results", "BACK opens the owed mission, not the tree");
            string bonus = Gd.Str(GlobeMissions.Offered(f.Owed)[0]);
            f.RunMissionDone(GlobeMissions.Win(f.Owed, bonus));
            GDict won = SaveFile.LoadGame(2);
            Check(f.Now == "Tree" && Conquered(won, Real) && Gd.Str(((GDict)won["bonuses"]).Get(Real, "")) == bonus, "WIN conquers Ostia Minor with its bonus, written, then the tree");
            Check(Num.F(won["threat"]) == Num.F(Content.Continent(Real)["threat"]) && L(won, "rubble") == RubbleOf(2) + earned, "Threat rises by the city's share; the bank is kept");
            Check(Raw(3) == raw3, "slot 3 is left byte for byte");

            // Negative variant: an Endless run owes no WIN / LOSE and banks only the specimen and the card (INV-11).
            GDict endlessSave = Active(3);
            endlessSave["demo_done"] = true;
            Put(endlessSave, 3);
            f.ContinueSlot(3);
            f.StartRampage(null, true);
            GDict startedDisk = SaveFile.LoadGame(3);
            GDict endless = Play(f.Pending, 3.0);
            Check(endless != null && Gd.Str(endless["reason"]) == "ended", "the Endless run is ended from the pause menu");
            if (endless == null) return;
            string endlessLabel = f.OnFinished(endless);
            Check(!f.Owed.pending && endlessLabel == "BACK", "an Endless run owes nothing and its button reads BACK");
            Check(Diff(startedDisk, SaveFile.LoadGame(3)) == Keys("intro_size", "lab_card", "specimen"), "Endless banks only the specimen and the card (intro_size rides along): " + Diff(startedDisk, SaveFile.LoadGame(3)));
            f.ResultsGo();
            Check(f.Now == "Tree", "BACK goes straight to the tree");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J5 results: {Smoke}. The smoke skips the count, presses Go, LOSEs the first city and WINs with Bonus0 the next; the Endless results are never reached");
    }

    // ---- J6: the evolution tree ----

    static void J6Tree()
    {
        journey = "J6 tree";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            Active(2);
            Active(3);
            string raw3 = Raw(3);
            f.ContinueSlot(2);
            f.Launch(Content.Continent(Real));
            GDict result = Play(f.Pending);
            Check(result != null, "the city's run ends");
            if (result == null) return;
            f.OnFinished(result);
            f.ResultsGo();
            f.RunMissionDone(GlobeMissions.Lose(f.Owed));
            Check(f.Now == "Tree" && !f.ShowTree(), "LOSE reaches the tree, with no ENDLESS MODE before demo_done");
            long bank = L(f.Save, "rubble");

            // Negative variant and parity, hidden: a node the bank can't cover is refused and nothing is written.
            UpgradeTree tree = TreeText.TreeOf(f.Save);
            string dear = "";
            foreach (string id in tree.order)
            {
                if (dear == "" && tree.Cost(id) > bank && tree.Level(id) == 0) dear = id;
            }
            string before = Raw(2);
            Check(dear != "" && f.Buy(dear) <= 0 && Raw(2) == before, $"a node dearer than the bank ({dear}) is refused and the slot is left byte for byte");

            // Offered, changes state: a buy is banked, written and read back as a new process would.
            long cost = TreeText.TreeOf(f.Save).Cost("claws");
            long price = f.Buy("claws");
            Check(price == cost && price > 0 && f.Now == "Tree", $"claws is bought with the run's biomass for {price} (OP-092)");
            f.Now = "Globe";  // RAMPAGE
            f.ShowTitle();    // a new process: the title again
            var next = new FlowReplay();
            next.ContinueSlot(next.ShowTitle());
            Check(SaveFile.Slot == 2 && Num.I(((GDict)next.Save["levels"]).Get("claws", 0L)) == 1 && L(next.Save, "rubble") == bank - price,
                "CONTINUE in a new process holds claws at level 1 and the rest of the bank");
            Check(Raw(3) == raw3, "slot 3 is left byte for byte");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J6 tree: {Smoke}. The smoke presses RAMPAGE, buys the cheapest node and reopens the tree from the save; it never presses MENU or a refused node, and no evolution reveal is waited on");
    }

    // ---- J7: the demo end and Endless ----

    // Every node at its top level but `last`, one below, and a bank that covers it.
    static GDict AllButOne(int slot, string last)
    {
        GDict save = Active(slot);
        UpgradeTree tree = TreeText.TreeOf(save);
        foreach (string id in tree.order)
        {
            tree.levels[id] = tree.MaxLevel(id) - (id == last ? 1 : 0);
        }
        save["levels"] = tree.levels.Duplicate();
        save["rubble"] = 1000000000L;
        Put(save, slot);
        return save;
    }

    static void J7DemoEnd()
    {
        journey = "J7 demo end";
        const string Last = "claws";
        var s = Fresh(true);
        try
        {
            var f = new FlowReplay();
            AllButOne(2, Last);
            f.ContinueSlot(2);
            f.ShowTree();
            long price = f.Buy(Last);
            GDict disk = SaveFile.LoadGame(2);
            Check(price > 0 && f.Now == "DemoEnd" && disk.Get("demo_done", false) == true, "the buy that owns every node ends the demo, and demo_done is written");
            string raw = Raw(2);
            Check(f.ShowTree() && Raw(2) == raw, "KEEP PLAYING returns to the tree, now with ENDLESS MODE, and writes nothing");

            // TRY ENDLESS MODE.
            f.StartRampage(null, true);
            Check(!f.LabCardShown && f.Pending != null && f.Pending.endless && f.Pending.continent == "", "TRY ENDLESS MODE starts a plain Endless rampage (OP-093)");
            GDict started = SaveFile.LoadGame(2);
            GDict result = Play(f.Pending, 3.0);
            if (result != null)
            {
                f.OnFinished(result);
                f.ResultsGo();
                Check(f.Now == "Tree" && Diff(started, SaveFile.LoadGame(2)) == Keys("intro_size", "lab_card", "specimen"), "the Endless run banks only the specimen and the card, then the tree");
                // An Endless death owes the card too: the next Endless start shows it first.
                f.StartRampage(null, true);
                Check(f.LabCardShown && f.Pending == null, "after the Endless death the next start shows the lab card first");
            }
            else Check(false, "the Endless run ends from the pause menu");
            // Parity, hidden: ENDLESS MODE is shown only with demo_done; StartRampage(null, true) doesn't check it
            // (OP-093, INV-5 deviation with intent, cited).
        }
        finally
        {
            Done(s);
        }

        // Negative variant: a full build has no demo end, so nothing sets demo_done and Endless is never offered
        // (Open question 3, cited).
        s = Fresh(false);
        try
        {
            var f = new FlowReplay();
            AllButOne(2, Last);
            f.ContinueSlot(2);
            f.ShowTree();
            long price = f.Buy(Last);
            Check(price > 0 && f.Now == "Tree" && SaveFile.LoadGame(2).Get("demo_done", false) != true && !f.ShowTree(), "full build: owning every node shows no demo end and no ENDLESS MODE");
        }
        finally
        {
            Done(s);
        }
        Intake.Block($"flows J7 demo end: {Smoke}. The smoke visits the thanks card, presses LEAVE FEEDBACK (opener swapped) and KEEP PLAYING; it never presses TRY ENDLESS MODE or plays an Endless run");
    }

    // ---- the handler pin: the replays above against the handlers' source ----

    static readonly Regex Token = new Regex(
        @"\b(?:S\.)?(SaveFile|RunStart|GlobeMissions|Campaign|TreeText|Demo|Opt)\.(\w+)\s*\(|\b(Enter|Go)\(State\.(\w+)\)|\b(StartRampage)\(|\.(Buy)\(|\.End\(""(ended)""\)",
        RegexOptions.Compiled);

    // The body of method `name` in `source` (from its opening brace to the matching close), or null.
    public static string Body(string source, string name)
    {
        Match m = Regex.Match(source, @"^[ \t]*(?:(?:public|private|internal|static)\s+)*(?:void|bool|int)\s+" + name + @"\s*\(", RegexOptions.Multiline);
        if (!m.Success) return null;
        int open = source.IndexOf('{', m.Index + m.Length);
        if (open < 0) return null;
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}' && --depth == 0) return source.Substring(open, i - open + 1);
        }
        return null;
    }

    // The calls in `body` the replays follow, in source order, comments left out.
    public static List<string> Calls(string body)
    {
        string code = Regex.Replace(body, @"//[^\n]*", "");
        var calls = new List<string>();
        foreach (Match m in Token.Matches(code))
        {
            if (m.Groups[1].Success) calls.Add(m.Groups[1].Value + "." + m.Groups[2].Value);
            else if (m.Groups[3].Success) calls.Add(m.Groups[3].Value + " " + m.Groups[4].Value);
            else if (m.Groups[5].Success) calls.Add("StartRampage");
            else if (m.Groups[6].Success) calls.Add("Buy");
            else calls.Add("End ended");
        }
        return calls;
    }

    // Every handler the replays copy, compared with its source. `scriptsRoot` is unity/Assets/Scripts.
    public static List<string> PinMismatches(string scriptsRoot)
    {
        var files = new Dictionary<string, string>
        {
            { "GameFlow", Path.Combine(scriptsRoot, "Game", "GameFlow.cs") },
            { "TreeScreen", Path.Combine(scriptsRoot, "Game", "Screens", "TreeScreen.cs") },
            { "Quit", Path.Combine(scriptsRoot, "Game", "SettingsApply.cs") },
        };
        var bad = new List<string>();
        foreach (var pair in Sequences)
        {
            string[] parts = pair.Key.Split('.');
            // GameFlow is a partial class: read every GameFlow*.cs, as the compiler does.
            string source = parts[0] == "GameFlow"
                ? string.Concat(Directory.GetFiles(Path.GetDirectoryName(files["GameFlow"]), "GameFlow*.cs")
                    .OrderBy(f => f, StringComparer.Ordinal).Select(File.ReadAllText))
                : File.ReadAllText(files[parts[0]]);
            if (parts[0] == "Quit") source = source.Substring(source.IndexOf("class Quit", StringComparison.Ordinal));
            string body = Body(source, parts[1]);
            string got = body == null ? "(no such method)" : string.Join(", ", Calls(body));
            string want = string.Join(", ", pair.Value);
            if (got != want) bad.Add($"{pair.Key}: source [{got}], replay [{want}]");
        }
        return bad;
    }

    static void HandlerPin(string repoRoot)
    {
        journey = "handler pin";
        List<string> bad = PinMismatches(Path.Combine(repoRoot, "unity", "Assets", "Scripts"));
        foreach (string b in bad) Check(false, "a replayed handler changed: " + b);
        Check(bad.Count == 0, $"all {Sequences.Count} replayed handlers call what their replays call, in order");
    }
}
