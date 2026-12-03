// intake:testing-user-flows: the flow handlers replayed call for call. GameFlow, TreeScreen and Quit live in Game/,
// which SimTests doesn't build (F-030), so FlowReplay runs the same GameLogic and Sim calls the handlers make, in the
// handler's order, on the real save files of a scratch player folder (ScratchUser). Sequences lists that order per
// handler; IntakeFlowCheck.HandlerPin reads the handlers' source and fails when it no longer matches, so a replay
// can't drift from the game unnoticed. A rampage is the sim RampageLoad builds from the run request (its stats,
// city, army seed and Endless switch), stepped at 60 Hz with no input: no view, no clock, no random seed.
using System;
using System.Collections.Generic;
using System.Linq;
using Kaiju.Game;
using Kaiju.Sim;

sealed class FlowReplay
{
    // The handler calls the replay makes, in source order: classes SaveFile, RunStart, GlobeMissions, Campaign,
    // TreeText, Demo and Opt as "Class.Method", "Enter State", "Go State", "StartRampage", "Buy" and "End ended".
    public static readonly Dictionary<string, string[]> Sequences = new Dictionary<string, string[]>
    {
        { "GameFlow.ShowTitle", new[] { "SaveFile.Slots", "SaveFile.LatestSlot" } },
        { "GameFlow.DeleteSlot", new[] { "SaveFile.DeleteSave", "SaveFile.Slots", "SaveFile.LatestSlot" } },
        { "GameFlow.ContinueSlot", new[] { "SaveFile.LoadGame" } },
        { "GameFlow.NewGame", new[] { "SaveFile.LoadGame", "Enter Creation" } },
        { "GameFlow.OnSpeciesChosen", new[] { "Campaign.CarryUnlocks", "SaveFile.NewSave", "SaveFile.FreshSeed", "Demo.Enabled", "SaveFile.SaveGame" } },
        { "GameFlow.Continue", new[] { "SaveFile.FreshSeed", "SaveFile.SaveGame", "Enter Globe" } },
        { "GameFlow.ShowGlobe", new[] { "StartRampage", "SaveFile.SaveGame", "Enter Tree" } },
        { "GameFlow.StartRampage", new[] { "SaveFile.TakeLabCard", "SaveFile.SaveGame", "StartRampage", "RunStart.Prepare", "SaveFile.SaveGame", "RunStart.Intro", "Go Rampage" } },
        { "GameFlow.StartScene", new[] { "Enter Title" } },
        { "GameFlow.OnFinished", new[] { "SaveFile.Bank", "SaveFile.SaveGame", "GlobeMissions.AfterRun", "Go Tree", "SaveFile.SaveGame", "Go Tree" } },
        { "GameFlow.OnPause", new[] { "End ended" } },
        { "GameFlow.ShowTree", new[] { "StartRampage", "Enter Globe", "Enter Title", "Enter DemoEnd" } },
        { "TreeScreen.Press", new[] { "TreeText.RingsOpen", "Buy", "TreeText.BoughtSounds" } },
        { "TreeScreen.Bought", new[] { "TreeText.Bank", "SaveFile.SaveGame", "TreeText.DemoOver", "SaveFile.SaveGame", "TreeText.Evolves", "TreeText.RevealOf" } },
        { "Quit.Now", new[] { "Opt.Save" } },
        { "GameFlow.BankUnfinished", new[] { "SaveFile.Bank", "SaveFile.SaveGame" } },
    };

    // GameFlow's static state: the save in play, its slot and the run being started or played.
    public GDict Save = new GDict();
    public RunRequest Pending;
    public string Now = "";
    // Overlays that leave Now as it is: the lab card and a stand-in mission (user-flow.md Gotcha 6).
    public bool LabCardShown;
    public MissionOutcome Owed;

    // GameFlow.ShowTitle: reads every slot and the one CONTINUE resumes.
    public int ShowTitle()
    {
        Now = "Title";
        SaveFile.Slots();
        return SaveFile.LatestSlot();
    }

    // GameFlow.DeleteSlot.
    public void DeleteSlot(int n)
    {
        SaveFile.DeleteSave(n);
        SaveFile.Slots();
        SaveFile.LatestSlot();
    }

    // GameFlow.ContinueSlot, then Continue.
    public void ContinueSlot(int n)
    {
        SaveFile.Slot = n;
        Save = SaveFile.LoadGame();
        Continue();
    }

    // GameFlow.NewGame: the slot's save is loaded, nothing is written.
    public void NewGame(int n)
    {
        SaveFile.Slot = n;
        Save = SaveFile.LoadGame();
        Now = "Creation";
    }

    // GameFlow.OnSpeciesChosen, then Continue.
    public void SpeciesChosen(string speciesId)
    {
        Save = Campaign.CarryUnlocks(Save, SaveFile.NewSave(speciesId, SaveFile.FreshSeed()));
        Save["demo"] = Demo.Enabled();
        SaveFile.SaveGame(Save);
        Continue();
    }

    // GameFlow.Continue: a save with no city seed draws one and is written.
    public void Continue()
    {
        if (!Save.Has("seed"))
        {
            Save["seed"] = SaveFile.FreshSeed();
            SaveFile.SaveGame(Save);
        }
        Now = "Globe";
    }

    // Globe.Show's LAUNCH: a real city starts a rampage, any other continent the stand-in mission over the globe.
    public void Launch(GDict def)
    {
        if (GlobeMissions.StartsCity(def)) StartRampage(def, false);
        else Owed = GlobeMissions.StandIn(Save, def);
    }

    // GameFlow.ShowGlobe's callback: a stand-in mission's answer is saved, then the tree.
    public void GlobeMissionDone(MissionOutcome done)
    {
        Owed = null;
        Save = done.save;
        SaveFile.SaveGame(Save);
        ShowTree();
    }

    // GameFlow.StartRampage: the lab card when a death is owed (no request yet), else the request, the save, the
    // intro and the reload into Rampage.
    public void StartRampage(GDict continent, bool endless)
    {
        LabCardShown = false;
        if (SaveFile.TakeLabCard(Save))
        {
            SaveFile.SaveGame(Save);
            LabCardShown = true;
            return;
        }
        Pending = RunStart.Prepare(Save, continent, PlayerSettings.TimeOfDay, PlayerSettings.Weather, endless, SaveFile.Slot);
        SaveFile.SaveGame(Save);
        RunStart.Intro(Save, Pending);
        Now = "Rampage";
    }

    // GameFlow.OnFinished: banked, written, Results; returns the WIN / LOSE owed (pending or not) and the button.
    public string OnFinished(GDict result)
    {
        bool endless = Pending != null && Pending.endless;
        SaveFile.Bank(Save, result, endless);
        SaveFile.SaveGame(Save);
        Now = "Results";
        Owed = GlobeMissions.AfterRun(Save, Pending, result);
        return endless || Owed.pending ? "BACK" : "EVOLVE";
    }

    // GameFlow.BankUnfinished: the window closed mid-run banks the run as it stands (Open question 5, ruled
    // 2026-12-03: quitting is an end).
    public void BankUnfinished(GDict result)
    {
        SaveFile.Bank(Save, result, Pending != null && Pending.endless);
        SaveFile.SaveGame(Save);
    }

    // The results' button once the count is done: the tree, or the owed mission as its own screen.
    public void ResultsGo()
    {
        if (!Owed.pending) ShowTree();
    }

    // The owed mission's answer after a run: saved, then the tree.
    public void RunMissionDone(MissionOutcome done)
    {
        Owed = null;
        Save = done.save;
        SaveFile.SaveGame(Save);
        ShowTree();
    }

    // GameFlow.ShowTree: Pending cleared; true when ENDLESS MODE is offered (the save's demo_done).
    public bool ShowTree()
    {
        Pending = null;
        Now = "Tree";
        return Save.Get("demo_done", false) == true;
    }

    // TreeScreen.Press then Bought: the price paid (0 when refused, nothing written). Ends in DemoEnd when the buy
    // was the demo's last.
    public long Buy(string id)
    {
        UpgradeTree tree = TreeText.TreeOf(Save);
        long rubble = Num.I(Save.Get("rubble", 0L));
        long price = tree.Buy(id, rubble);
        if (price <= 0) return price;
        TreeText.Bank(Save, tree, rubble - price);
        SaveFile.SaveGame(Save);
        if (TreeText.DemoOver(Save, tree))
        {
            Save["demo_done"] = true;
            SaveFile.SaveGame(Save);
            Now = "DemoEnd";
        }
        return price;
    }

    // ---- the rampage, as RampageLoad builds it from the request ----

    const double DT = 1.0 / 60.0;
    // Sim seconds after which a run that hasn't ended counts as stuck.
    public const double LIMIT_S = 400.0;

    // Builds the sim RampageLoad builds from `request`, risen and ready for its first step, hands it to `body`, then
    // disposes it and puts the content's time and weather back.
    public static T WithSim<T>(RunRequest request, Func<RampageSim, T> body)
    {
        string wasTime = Content._timeId, wasWeather = Content._weatherId;
        Content.SetTime(request.time != "" ? request.time : "dusk");
        if (request.weather != "") Content.SetWeather(request.weather);
        GDict stats = RunStart.Stats(request);
        GArray<GDict> layout = RunStart.Layout(request);
        RampageSim sim = new RampageSim(stats, CityGrowth.ForStats(stats), layout, Seeds.Make("army", request.runIndex));
        try
        {
            string speciesId = Gd.Str(Content.SpeciesDef(request.species)["id"]);
            GDict ability = Content.SpeciesDef(speciesId)["ability"];
            sim.abilityType = Gd.Str(ability["type"]);
            sim.armyUnits.taskforce.carried = request.citySeconds;
            if (request.endless) sim.endless = new Endless();
            sim.body.UseSpecies(speciesId);
            // The rise's keyed clip length is the view's; with none the sim's own rise plays.
            sim.emerge.Start(sim);
            return body(sim);
        }
        finally
        {
            sim.Dispose();
            Content.SetTime(wasTime);
            Content.SetWeather(wasWeather);
        }
    }

    // Plays `request` with no input until the sim ends it; at `endAt` sim seconds (when >= 0) the pause menu's
    // END RAMPAGE ends it (GameFlow.OnPause: End("ended")). Returns the result RampageGame.ResultNow gives, with
    // the view's street counts as 0 (no view here), or null when it never ended.
    public static GDict Play(RunRequest request, double endAt = -1.0) => WithSim(request, sim =>
    {
        bool ended = false;
        while (!sim.over && sim.elapsed < LIMIT_S)
        {
            sim.Step(DT, new Vector2(0.0, 0.0), false);
            if (endAt >= 0.0 && !ended && sim.elapsed >= endAt)
            {
                ended = true;
                sim.End("ended");
            }
        }
        if (!sim.over) return null;
        GDict result = sim.Result();
        result.Merge(new GDict { { "civilians", 0L }, { "fled", 0L } });
        return result;
    });

    // ---- helpers the journeys share ----

    public static string JsonOf(Variant v) => Kaiju.Game.Json.Stringify(v, "");

    public static long L(GDict d, string key, long fallback = 0) => Num.I(d.Get(key, fallback));

    // The keys whose values differ between `a` and `b`, sorted.
    public static string Diff(GDict a, GDict b)
    {
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Variant k in a.Keys()) keys.Add(Gd.Str(k));
        foreach (Variant k in b.Keys()) keys.Add(Gd.Str(k));
        return string.Join(",", keys.Where(k => !a.Has(k) || !b.Has(k) || JsonOf(a[k]) != JsonOf(b[k])));
    }

    public static string Keys(params string[] keys) => string.Join(",", keys.OrderBy(k => k, StringComparer.Ordinal));

    public static bool Conquered(GDict save, string id) =>
        save.Get("conquered", Gd.Arr()).Obj is GArray<Variant> c && c.Has(id);

    // The first continent the globe offers whose LAUNCH opens the stand-in mission, or "" when none is open.
    public static string OpenStandIn(GDict save) =>
        GlobeMissions.Open(GlobeMissions.States(save)).FirstOrDefault(id => !GlobeMissions.StartsCity(Content.Continent(id))) ?? "";
}
