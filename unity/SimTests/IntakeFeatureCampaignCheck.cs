// intake:testing-features: the globe campaign as it behaves today (Sim/Game/Campaign.cs, GameLogic/GlobeMissions.cs)
// on the real data/continents.json and tuning "creation": which continents are open, what a conquest writes, the
// titan unlocks and their carry-over, the real cities, and two findings: F-014 (noise_log never written) and F-019
// (no conquest ends the demo). Pure: no file, no DLL, no sim run. GlobeCheck already pins the threat text, WIN and
// LOSE, and the capital's win; this file adds what it leaves out.
using System;
using System.Collections.Generic;
using Kaiju.Game;
using Kaiju.Sim;

static class IntakeFeatureCampaignCheck
{
    const double EPS = 1e-9;
    // The fixed continent order (data/continents.json, Campaign.OFFERED, D-420).
    static readonly string[] Order = { "ostia_minor", "carthago", "thule", "silvania", "mons_ferrata", "neptunia" };
    const string Capital = "aurelia";
    const string Komodo = "komodo", Serpent = "serpent", Croc = "croc";

    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        States();
        Conquer();
        Titans();
        Carry();
        RealCities();
        NoiseLog();
        DemoNotEndedByConquest();
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake features campaign: {ran} checks, {failed} failed");
        return failed;
    }

    static void Check(bool ok, string what) => Intake.Check(ok, "features campaign: " + what);

    static GArray<Variant> Arr(Variant v)
    {
        GArray<Variant> a = v;
        return a;
    }

    static GArray<Variant> Ids(params string[] ids)
    {
        GArray<Variant> a = Gd.Arr();
        foreach (string id in ids) a.Append(id);
        return a;
    }

    // A v6 save from the game's own NewSave: slot counters kept apart (specimen 3, 2 runs, 100 biomass).
    static GDict Fresh() => SaveFactory.Make("reptilian", 4242, 3, 2, 100);

    static long StateOf(GDict states, string id) => Num.I(states[id]);

    // Campaign.States: Ostia Minor alone; then the two lowest unconquered in order; the capital last; an empty list.
    static void States()
    {
        GArray<GDict> all = Content.Continents();
        GDict none = Campaign.States(all, Gd.Arr());
        Check(StateOf(none, "ostia_minor") == Campaign.State.AVAILABLE, "nothing conquered: Ostia Minor is available");
        bool restLocked = StateOf(none, Capital) == Campaign.State.LOCKED;
        for (int i = 1; i < Order.Length; i++) restLocked &= StateOf(none, Order[i]) == Campaign.State.LOCKED;
        Check(restLocked, "nothing conquered: every other continent, the capital included, is locked");

        GDict one = Campaign.States(all, Ids("ostia_minor"));
        Check(StateOf(one, "ostia_minor") == Campaign.State.CONQUERED, "Ostia Minor conquered reads conquered");
        Check(StateOf(one, "carthago") == Campaign.State.AVAILABLE && StateOf(one, "thule") == Campaign.State.AVAILABLE,
            "after Ostia Minor the next two in order (Carthago, Thule) are available");
        Check(StateOf(one, "silvania") == Campaign.State.LOCKED && StateOf(one, "mons_ferrata") == Campaign.State.LOCKED
            && StateOf(one, "neptunia") == Campaign.State.LOCKED && StateOf(one, Capital) == Campaign.State.LOCKED,
            "after Ostia Minor the rest stay locked");

        GDict two = Campaign.States(all, Ids("ostia_minor", "thule"));
        Check(StateOf(two, "carthago") == Campaign.State.AVAILABLE && StateOf(two, "silvania") == Campaign.State.AVAILABLE
            && StateOf(two, "mons_ferrata") == Campaign.State.LOCKED,
            "conquering Thule opens the next in order (Silvania) beside Carthago; still two offered");

        GDict six = Campaign.States(all, Ids(Order));
        Check(StateOf(six, Capital) == Campaign.State.AVAILABLE, "every continent but the capital conquered: Aurelia is available");
        GDict five = Campaign.States(all, Ids("ostia_minor", "carthago", "thule", "silvania", "mons_ferrata"));
        Check(StateOf(five, Capital) == Campaign.State.LOCKED && StateOf(five, "neptunia") == Campaign.State.AVAILABLE,
            "one continent short: Aurelia stays locked");

        Check(Campaign.States(new GArray<GDict>(), Gd.Arr()).IsEmpty(), "no continent rows give no states");
    }

    // Campaign.Conquer: Threat by share, capped under 99 until the capital opens (INV-9); once only (INV-10).
    static void Conquer()
    {
        GDict save = Fresh();
        double expected = 0.0;
        bool underCap = true, sums = true;
        GDict at = save;
        for (int i = 0; i < Order.Length; i++)
        {
            GDict def = Content.Continent(Order[i]);
            at = Campaign.Conquer(at, def, "");
            double threat = Num.F(at["threat"]);
            if (i < Order.Length - 1)
            {
                expected += Num.F(def["threat"]);
                underCap &= threat <= Campaign.THREAT_CAP;
                sums &= Math.Abs(threat - expected) < EPS;
            }
        }
        Check(underCap && sums, "each conquest before the capital opens adds its continent's share, never above 99 (INV-9)");
        Check(Math.Abs(Num.F(at["threat"]) - Campaign.THREAT_FULL) < EPS, $"the conquest that opens the capital sets Threat to 100: {Num.F(at["threat"])}");
        GDict capital = Campaign.Conquer(at, Content.Continent(Capital), "");
        Check(Math.Abs(Num.F(capital["threat"]) - Campaign.THREAT_FULL) < EPS, "conquering the capital keeps Threat at 100");

        GDict won = Campaign.Conquer(save, Content.Continent("ostia_minor"), "bonus_a");
        GDict again = Campaign.Conquer(won, Content.Continent("ostia_minor"), "bonus_b");
        GDict bonuses = again["bonuses"];
        Check(Arr(again["conquered"]).Size() == 1 && Gd.Str(bonuses["ostia_minor"]) == "bonus_a"
            && Math.Abs(Num.F(again["threat"]) - Num.F(won["threat"])) < EPS,
            "conquering a continent again changes nothing: one entry, the first bonus kept, Threat unchanged (INV-10)");
        Check(!ReferenceEquals(again, won) && Arr(won["conquered"]).Size() == 1, "a repeat conquest returns a copy and leaves its input alone");
        Check(Arr(save["conquered"]).Size() == 0 && Num.F(save["threat"]) == 0.0 && ((GDict)save["bonuses"]).IsEmpty(),
            "Conquer leaves the save it was given as it was");
    }

    static int Count(GArray<Variant> list, string id)
    {
        int n = 0;
        foreach (Variant v in list) if (Gd.Str(v) == id) n++;
        return n;
    }

    // Campaign._UnlockTitans through Conquer: tuning creation.titans unlock_conquests 1 (Komodo) and 2 (serpent).
    static void Titans()
    {
        string key = Gd.Str(Content.Section("creation")["save_key"]);
        Check(key == "titans_unlocked", $"the unlock list's save key is titans_unlocked: {key}");
        GDict zero = Fresh();
        Campaign._UnlockTitans(zero, 0);
        Check(Arr(zero[key]).IsEmpty(), "0 conquests unlock no titan, and the croc (unlocked from the start) is never added");

        GDict at = Fresh();
        at = Campaign.Conquer(at, Content.Continent(Order[0]), "");
        GArray<Variant> afterOne = Arr(at[key]);
        Check(Count(afterOne, Komodo) == 1 && Count(afterOne, Serpent) == 0, "1 conquest unlocks the Komodo dragon only");
        at = Campaign.Conquer(at, Content.Continent(Order[2]), "");
        GArray<Variant> afterTwo = Arr(at[key]);
        Check(Count(afterTwo, Komodo) == 1 && Count(afterTwo, Serpent) == 1, "2 conquests (whichever continents) add the serpent");
        for (int i = 1; i < Order.Length; i++) at = Campaign.Conquer(at, Content.Continent(Order[i]), "");
        GArray<Variant> afterAll = Arr(at[key]);
        Check(afterAll.Size() == 2 && Count(afterAll, Komodo) == 1 && Count(afterAll, Serpent) == 1 && Count(afterAll, Croc) == 0,
            $"more conquests never add a titan twice, nor the croc: {afterAll.Size()} entries");
    }

    // Campaign.CarryUnlocks (D-466): a New Kaiju keeps the slot's unlocks, as its own copy.
    static void Carry()
    {
        string key = Gd.Str(Content.Section("creation")["save_key"]);
        GDict old = Fresh();
        old[key] = Ids(Komodo);
        GDict fresh = SaveFile.NewSave("reptilian", 99);
        GDict carried = Campaign.CarryUnlocks(old, fresh);
        Check(ReferenceEquals(carried, fresh) && Count(Arr(fresh[key]), Komodo) == 1, "the old save's unlocks are written into the new save");
        Arr(fresh[key]).Append(Serpent);
        Check(Arr(old[key]).Size() == 1, "the new save's list is a copy: changing it leaves the old save alone");

        GDict none = SaveFile.NewSave("reptilian", 99);
        GDict blank = SaveFile.NewSave("reptilian", 100);
        Campaign.CarryUnlocks(none, blank);
        Check(!blank.Has(key), "an old save with no unlocks leaves the new save without the key");
        GDict empty = Fresh();
        empty[key] = Gd.Arr();
        GDict own = SaveFile.NewSave("reptilian", 101);
        own[key] = Ids(Serpent);
        Campaign.CarryUnlocks(empty, own);
        Check(Count(Arr(own[key]), Serpent) == 1 && Arr(own[key]).Size() == 1, "an empty old list leaves the new save's own list as it was");
    }

    // Campaign.RealCity and CityStats (D-454, D-419, D-435).
    static void RealCities()
    {
        List<string> real = new List<string>();
        foreach (GDict def in Content.Continents()) if (Campaign.RealCity(def)) real.Add(Gd.Str(def["id"]));
        Check(string.Join(",", real) == "ostia_minor,carthago,thule", $"exactly Ostia Minor, Carthago and Thule are real cities: {string.Join(",", real)}");
        GDict stats = new GDict { { "size", 1L }, { "speed", 3.0 } };
        GDict thule = Campaign.CityStats(stats, Content.Continent("thule"));
        Check(Num.I(thule["size"]) == Num.I(Content.Continent("thule")["stage"]) + 1 && Num.I(thule["size"]) == 2,
            $"a real city plays at its stage plus 1 (Thule, stage 1: size 2): {Num.I(thule["size"])}");
        Check(Gd.Str(thule["continent"]) == "thule" && Num.F(thule["speed"]) == 3.0, "the city stats name the continent and keep the other stats");
        Check(Num.I(stats["size"]) == 1 && !stats.Has("continent"), "CityStats leaves its input as it was");
    }

    // F-014: the save comment says noise_log gets one entry per mission; nothing writes it.
    static void NoiseLog()
    {
        GDict save = Fresh();
        MissionOutcome pending = GlobeMissions.StandIn(save, Content.Continent("ostia_minor"));
        MissionOutcome won = GlobeMissions.Win(pending, "bonus_ostia_minor_1");
        long entries = Arr(won.save["noise_log"]).Size();
        // F-014 characterization (current): a won mission conquers the continent and leaves noise_log empty.
        Check(won.won && Arr(won.save["conquered"]).Has("ostia_minor") && entries == 0,
            $"F-014 current: a won mission leaves noise_log empty ({entries} entries)");
        // F-014 intended: a won mission adds one noise_log entry (strict expected-fail while it stays empty).
        Intake.ExpectFail("F-014", entries != 1, "F-014 intended: a won mission adds one noise_log entry");
    }

    // F-019: the code ends the demo only from the tree (every node owned); no conquest does. Characterization only:
    // the owner has not ruled whether DESIGN.md (D-425) or the code (D-156) is right, so no intended test is written.
    static void DemoNotEndedByConquest()
    {
        GDict save = Fresh();
        save["demo"] = true;
        bool anyDone = false;
        GDict at = save;
        foreach (string id in new[] { "ostia_minor", "carthago", "thule", "silvania", "mons_ferrata", "neptunia", Capital })
        {
            MissionOutcome won = GlobeMissions.Win(GlobeMissions.StandIn(at, Content.Continent(id)), "");
            anyDone |= won.demoDone || Gd.Truthy(won.save["demo_done"]);
            at = won.save;
        }
        Check(Arr(at["conquered"]).Size() == 7, "all seven continents won through the stand-in WIN");
        // F-019 characterization (current): no conquest, the second or the last, sets demo_done.
        Check(!anyDone, "F-019 current: no conquest sets demo_done, the capital's included");
        Check(!Demo.Complete(new UpgradeTree(Content.Upgrades(), new GDict(), "reptilian", new GDict())),
            "F-019 current: the demo's end reads the tree (every node owned), so an empty tree is not complete");
    }
}
