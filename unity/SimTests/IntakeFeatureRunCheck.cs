// intake:testing-features: a rampage's rules as the sim plays them today, on seeded city-1 sims built as SimLog's
// Start builds them (VipCheck.Start): why a run ends (Endless.OverReason), the death sequence and its order
// (DeathOverload), the rise from the bay holding input and clock, the time of day and weather picks, the landmark
// felled share, and three findings: F-020 (END RAMPAGE promises biomass Endless never banks), F-023 (the signature
// nodes raise the breath, not the Tail Lash). Seeds differ per case; no clock, no file.
using System;
using System.Collections.Generic;
using Kaiju.Game;
using Kaiju.Sim;

static class IntakeFeatureRunCheck
{
    const double DT = 1.0 / 60.0;
    // Longest any death or rise here may take before the case counts as stuck (sim seconds).
    const double LIMIT_S = 60.0;
    const double EPS = 1e-9;

    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        OverReasons(11);
        DeathEnded(23);
        DeathTime(37);
        Rise(41);
        SignatureNodes(53);
        EndlessBanking();
        Picks();
        Felled();
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake features run: {ran} checks, {failed} failed");
        return failed;
    }

    static void Check(bool ok, string what) => Intake.Check(ok, "features run: " + what);

    // The first city with the croc on `levels` (no upgrades when empty); `rise` starts the emergence as a run does.
    static RampageSim Start(long seed, GDict levels, bool rise)
    {
        GDict species = Content.SpeciesDef("reptilian");
        GDict stats = UpgradeTree.RunStats(Content.Section("kaiju"), species, new UpgradeTree(Content.Upgrades(), levels));
        GArray<GDict> layout = CityGrowth.Layout(Content.Tuning(), 1, Seeds.Make("city", seed));
        RampageSim sim = new RampageSim(stats, CityGrowth.TuningFor(Content.Tuning(), 1), layout, Seeds.Make("army", seed));
        GDict ability = species["ability"];
        sim.abilityType = Gd.Str(ability["type"]);
        if (rise) sim.emerge.Start(sim);
        return sim;
    }

    static bool HasEvent(RampageSim sim, string type, string reason)
    {
        foreach (GDict e in sim.events)
            if (Gd.Str(e["type"]) == type && (reason == null || Gd.Str(e.Get("reason", "")) == reason)) return true;
        return false;
    }

    // Endless.OverReason: normal mode ends on the city's fall, defeat or the clock; Endless only on defeat.
    static void OverReasons(long seed)
    {
        RampageSim sim = Start(seed, new GDict(), false);
        double hp = sim.hp, clock = sim.timeLeft;
        Check(sim.chunksTotal > 0 && hp > 0 && clock > 0, $"a fresh run has chunks, health and time: {sim.chunksTotal}, {hp}, {clock}");
        Check(Endless.OverReason(sim) == "", "a fresh normal run has no reason to end");
        sim.chunksDestroyed = sim.chunksTotal;
        Check(Endless.OverReason(sim) == "city_fallen", "normal mode: every in-arena chunk destroyed ends it as city_fallen");
        sim.chunksDestroyed = 0;
        sim.hp = 0.0;
        Check(Endless.OverReason(sim) == "defeated", "normal mode: health at 0 ends it as defeated");
        sim.hp = hp;
        sim.timeLeft = 0.0;
        Check(Endless.OverReason(sim) == "time", "normal mode: the clock at 0 ends it as time");
        sim.chunksDestroyed = sim.chunksTotal;
        sim.hp = 0.0;
        Check(Endless.OverReason(sim) == "city_fallen", "normal mode: the city's fall is read before defeat and the clock");
        sim.hp = hp;
        Check(Endless.Escalation(sim) == 0, "a normal run builds no escalation");

        sim.endless = new Endless();
        Check(Endless.OverReason(sim) == "", "Endless: neither the city's fall nor the clock ends the run");
        long expected = (long)Math.Floor(sim.chunksTotal * Num.F(Endless.Cfg()["start_share"]));
        Check(Endless.Escalation(sim) == expected && expected > 0, $"Endless starts at start_share of the city's chunks: {Endless.Escalation(sim)} of {sim.chunksTotal}");
        sim.hp = 0.0;
        Check(Endless.OverReason(sim) == "defeated", "Endless: health at 0 still ends it as defeated");

        // The city's fall is not a death: End ends it at once, with no death sequence.
        sim.endless = null;
        sim.hp = hp;
        sim.timeLeft = clock;
        sim.chunksDestroyed = 0;
        Check(!sim.death.IsDeath("city_fallen"), "city_fallen is not a death reason");
        sim.End("city_fallen");
        Check(sim.over && sim.endReason == "city_fallen" && sim.death.phase == DeathOverload.Phase.NONE && HasEvent(sim, "run_over", "city_fallen"),
            "End(city_fallen) ends the run at once with a run_over event and no death");
        sim.Dispose();
    }

    // Steps `sim` with no input until it is over or LIMIT_S passes; returns each death phase in the order seen
    // and the sim time the first STONE was seen at (-1 when never).
    static List<long> PlayOut(RampageSim sim, out double stoneAt)
    {
        List<long> phases = new List<long> { sim.death.phase };
        stoneAt = -1.0;
        double t = 0.0;
        while (!sim.over && t < LIMIT_S)
        {
            sim.Step(DT, Vector2.ZERO, false);
            t += DT;
            long p = sim.death.phase;
            if (p != phases[phases.Count - 1] && !sim.over) phases.Add(p);
            if (p == DeathOverload.Phase.STONE && stoneAt < 0) stoneAt = t;
        }
        return phases;
    }

    static string Names(List<long> phases)
    {
        string[] names = { "NONE", "STRIKE", "STAGGER", "STONE", "SHATTER" };
        List<string> o = new List<string>();
        foreach (long p in phases) o.Add(names[p]);
        return string.Join(">", o);
    }

    // END RAMPAGE ("ended") is a death: stagger, stone after stagger_s, shatter, then over; a second death keeps the first.
    static void DeathEnded(long seed)
    {
        RampageSim sim = Start(seed, new GDict(), false);
        GArray<Variant> reasons = Content.Section("death")["reasons"];
        bool all = reasons.Size() == 3;
        foreach (Variant r in reasons) all &= sim.death.IsDeath(Gd.Str(r));
        Check(all && reasons.Has("defeated") && reasons.Has("time") && reasons.Has("ended"), "tuning death.reasons is defeated, time and ended, and each is a death");
        sim.End("ended");
        Check(!sim.over && sim.death.phase == DeathOverload.Phase.STAGGER && sim.death.reason == "ended" && HasEvent(sim, "death_begin", "ended"),
            "End(ended) does not end the run: the stagger starts (death_begin)");
        sim.End("defeated");
        Check(sim.death.reason == "ended" && sim.death.phase == DeathOverload.Phase.STAGGER, "a second death while dying keeps the first reason");
        List<long> phases = PlayOut(sim, out double stoneAt);
        double stagger = Num.F(Content.Section("death")["stagger_s"]);
        Check(Names(phases) == "STAGGER>STONE>SHATTER", $"the death plays stagger, stone, shatter in order: {Names(phases)}");
        Check(stoneAt >= stagger - EPS && stoneAt < stagger + 2 * DT, $"stone follows stagger_s ({stagger} s) after the stagger: {stoneAt:F3} s");
        Check(sim.over && sim.endReason == "ended", $"the run is over once the shatter lands, reason ended: over {sim.over}, {sim.endReason}");
        sim.Dispose();
    }

    // Time's up plays the final airstrike first (STRIKE), then the same death.
    static void DeathTime(long seed)
    {
        RampageSim sim = Start(seed, new GDict(), false);
        sim.End("time");
        Check(!sim.over && sim.death.phase == DeathOverload.Phase.STRIKE, "End(time) starts with the airstrike, not the stagger");
        List<long> phases = PlayOut(sim, out _);
        Check(Names(phases) == "STRIKE>STAGGER>STONE>SHATTER", $"time's up: strike, stagger, stone, shatter: {Names(phases)}");
        Check(sim.over && sim.endReason == "time", $"the run ends as time: {sim.endReason}");
        sim.Dispose();
    }

    // The rise from the bay: no input moves the kaiju and the clock does not run until it lands.
    static void Rise(long seed)
    {
        RampageSim pushed = Start(seed, new GDict(), true);
        RampageSim still = Start(seed, new GDict(), true);
        double clock = pushed.timeLeft;
        bool same = true, clockHeld = true;
        double t = 0.0;
        Check(pushed.emerge.active, "a run starts submerged (the emergence is active)");
        while (pushed.emerge.active && t < LIMIT_S)
        {
            pushed.Step(DT, new Vector2(1.0, 0.0), true, Dash.BUTTON);
            still.Step(DT, Vector2.ZERO, false);
            t += DT;
            if (pushed.emerge.active)
            {
                same &= pushed.kaijuPos.x == still.kaijuPos.x && pushed.kaijuPos.y == still.kaijuPos.y;
                clockHeld &= pushed.timeLeft == clock;
            }
        }
        Check(same, "while rising, the stick and buttons do not move the kaiju (same path as no input)");
        Check(clockHeld, "while rising, the run clock does not run");
        Check(!pushed.emerge.active && t < LIMIT_S, $"the kaiju lands and play starts: after {t:F2} s");
        pushed.Dispose();
        still.Dispose();
    }

    // F-023: Signature Power (ability_damage) is sold as "your signature attack hits harder"; the croc's signature is
    // the Tail Lash, whose damage does not read ability_damage.
    static void SignatureNodes(long seed)
    {
        GDict species = Content.SpeciesDef("reptilian");
        GDict ability = species["ability"];
        RampageSim plain = Start(seed, new GDict(), false);
        RampageSim powered = Start(seed, new GDict { { "sig_power", 5L } }, false);
        double lashPlain = plain.powers.LashDamage(), lashPowered = powered.powers.LashDamage();
        Check(Gd.Str(ability["type"]) == "lash", "the croc's signature is the lash");
        Check(powered.Stat("ability_damage") > plain.Stat("ability_damage"), $"Signature Power raises ability_damage: {plain.Stat("ability_damage")} to {powered.Stat("ability_damage")}");
        // F-023 characterization (current): the Tail Lash deals the same with Signature Power maxed.
        Check(Math.Abs(lashPlain - lashPowered) < EPS, $"F-023 current: the Tail Lash's damage ignores Signature Power: {lashPlain} and {lashPowered}");
        // F-023 intended: owning Signature Power makes the croc's signature (the Tail Lash) hit harder.
        Intake.ExpectFail("F-023", !(lashPowered > lashPlain), "F-023 intended: Signature Power raises the Tail Lash's damage");
        plain.Dispose();
        powered.Dispose();
    }

    // F-020: the END RAMPAGE confirm (tuning pause.end_line) promises biomass; SaveFile.Bank in Endless banks none.
    static void EndlessBanking()
    {
        GDict pause = Content.Section("pause");
        string line = Gd.Str(pause["end_line"]);
        GDict normal = SaveFactory.Make("reptilian", 515, 4, 2, 100);
        SaveFile.Bank(normal, new GDict { { "reason", "ended" }, { "rubble", 500L } }, false);
        Check(Num.I(normal["rubble"]) == 600 && Num.I(normal["runs"]) == 3, "a normal run ended from the pause menu banks its biomass and a run (INV-8)");
        GDict endless = SaveFactory.Make("reptilian", 515, 4, 2, 100);
        SaveFile.Bank(endless, new GDict { { "reason", "ended" }, { "rubble", 500L } }, true);
        bool banksNothing = Num.I(endless["rubble"]) == 100 && Num.I(endless["runs"]) == 2;
        bool promises = line.Contains("keep your biomass");
        // F-020 characterization (current): the one confirm line promises biomass, and an Endless run banks none.
        Check(promises && banksNothing, $"F-020 current: '{line}' while an Endless end banks nothing (rubble {Num.I(endless["rubble"])})");
        // F-020 intended, read through the tuning pause rows only: the confirm itself is PauseMenu.Confirm, Unity-only
        // view code SimTests does not compile. Intended: the pause rows give an Endless run a line with no biomass
        // promise (end_line makes none, or a separate Endless line exists).
        bool endlessLine = false;
        foreach (string key in pause) endlessLine |= key.Contains("endless") && !Gd.Str(pause[key]).Contains("biomass");
        Intake.ExpectFail("F-020", promises && !endlessLine, "F-020 intended: the END RAMPAGE confirm makes an Endless run no biomass promise");
    }

    // TimeOfDay.Pick and Weather.Pick (D-145, D-155, D-359): a fixed setting wins; otherwise seeded, never the last.
    static void Picks()
    {
        GArray<Variant> times = Content.PlayTimes();
        bool dusk = true;
        for (long run = 0; run < 50; run++) dusk &= TimeOfDay.Pick(run, "dusk", TimeOfDay.RANDOM) == "dusk";
        Check(times.Size() == 1 && Gd.Str(times[0]) == "dusk" && !TimeOfDay.HasChoice(), "the demo plays dusk only and the time-of-day row has no choice (D-359)");
        Check(dusk, "with one time to play, the pick is dusk even when the last run was dusk");

        GArray<string> settings = Weather.Settings();
        List<string> weathers = new List<string>();
        foreach (string s in settings) if (s != Weather.RANDOM) weathers.Add(s);
        Check(weathers.Count > 1, $"more than one weather can be played: {weathers.Count}");
        bool fresh = true, seeded = true, fixedWins = true;
        for (long run = 0; run < 50; run++)
        {
            string last = weathers[(int)(run % weathers.Count)];
            string pick = Weather.Pick(run, last, Weather.RANDOM);
            fresh &= pick != last && weathers.Contains(pick);
            seeded &= Weather.Pick(run, last, Weather.RANDOM) == pick;
            fixedWins &= Weather.Pick(run, last, last) == last;
        }
        Check(fresh, "a random weather never repeats the last run's (50 runs)");
        Check(seeded, "the same run number and last weather give the same pick");
        Check(fixedWins, "a fixed weather is played every run, even when it was the last run's");
    }

    // RunTally.Felled: a landmark counts as felled once it has lost results.landmark_felled_share of its chunks.
    static void Felled()
    {
        double share = Num.F(Content.Section("results")["landmark_felled_share"]);
        Check(Math.Abs(share - 0.5) < EPS, $"the felled share is 0.5: {share}");
        Check(RunTally.Felled(10, 5, share), "10 chunks with 5 left: felled (exactly the share lost)");
        Check(!RunTally.Felled(10, 6, share), "10 chunks with 6 left: standing");
        Check(!RunTally.Felled(0, 0, share), "a structure that started with no chunks is never felled");
    }
}
