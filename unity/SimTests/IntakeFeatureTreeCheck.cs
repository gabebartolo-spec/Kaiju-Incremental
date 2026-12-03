// intake:testing-features: the evolution tree and growth as they behave today (Sim/Game/UpgradeTree.cs, Growth.cs)
// on the real data/upgrades.json and tuning "tree": each reason a buy is refused on its own (INV-7), the exact-cost
// boundary, a saved level clamped on load, the node counts docs/domain/features.md states, and how the body grows
// per level and per evolution. Pure: no file, no DLL, no sim run. TreeCheck already pins a locked buy, no biomass,
// the maxed sound and the demo's end.
using System;
using Kaiju.Game;
using Kaiju.Sim;

static class IntakeFeatureTreeCheck
{
    const double EPS = 1e-9;
    const long Plenty = 100000000;

    public static int Run(string repoRoot)
    {
        Kaiju.Sim.FileAccess.Root = repoRoot;
        int before = Intake.Failed, checks = Intake.Passed + Intake.Failed + Intake.XFail;
        Requirements();
        Rings();
        MaxedAndClamp();
        BuyAtCost();
        NodeCounts();
        BodyGrowth();
        StageBody();
        int failed = Intake.Failed - before;
        int ran = Intake.Passed + Intake.Failed + Intake.XFail - checks;
        Console.WriteLine($"intake features tree: {ran} checks, {failed} failed");
        return failed;
    }

    static void Check(bool ok, string what) => Intake.Check(ok, "features tree: " + what);

    // The croc's tree with `levels` saved (as a slot's "levels" map).
    static UpgradeTree Croc(GDict levels) => new UpgradeTree(Content.Upgrades(), levels, "reptilian", new GDict());

    // A ring-1 node whose requirement is missing is refused however much biomass there is; owning it opens the buy.
    static void Requirements()
    {
        UpgradeTree none = Croc(new GDict());
        Check(none.RingOpen(1) && !none.IsUnlocked("frenzy") && !none.CanBuy("frenzy", Plenty),
            "Frenzy (requires Quake) is refused with plenty of biomass while Quake is not owned");
        UpgradeTree quake = Croc(new GDict { { "quake", 1L } });
        Check(quake.IsUnlocked("frenzy") && quake.CanBuy("frenzy", Plenty), "with Quake owned Frenzy can be bought");
    }

    // A ring is open from its stage once a node of the ring before it is owned (tuning tree.species.reptilian.rings).
    static void Rings()
    {
        // r_firestorm is ring 3 (stage 3) and requires r_embers (ring 2).
        UpgradeTree stage2 = Croc(new GDict { { "evolve1", 1L }, { "r_embers", 1L } });
        Check(stage2.Stage() == 2 && !stage2.RingOpen(3), $"at stage 2 ring 3 is closed (stage {stage2.Stage()})");
        Check(stage2.Level("r_embers") == 1 && !stage2.CanBuy("r_firestorm", Plenty),
            "Firestorm is refused with its requirement owned and plenty of biomass while its ring is closed");
        UpgradeTree stage3 = Croc(new GDict { { "evolve1", 1L }, { "evolve2", 1L }, { "r_embers", 1L } });
        Check(stage3.Stage() == 3 && stage3.RingOpen(3) && stage3.CanBuy("r_firestorm", Plenty),
            "after EVOLVE: Colossus (stage 3, a ring-2 node owned) Firestorm can be bought");
    }

    // A maxed node is refused; saved levels are clamped to 0..max and unknown ids dropped.
    static void MaxedAndClamp()
    {
        UpgradeTree maxed = Croc(new GDict { { "claws", 5L } });
        Check(maxed.IsMaxed("claws") && maxed.Cost("claws") == -1 && !maxed.CanBuy("claws", Plenty), "a maxed node has no cost and is refused");
        Check(maxed.Buy("claws", Plenty) == 0 && maxed.Level("claws") == 5, "buying a maxed node costs nothing and changes nothing");
        UpgradeTree over = Croc(new GDict { { "claws", 9L } });
        Check(over.Level("claws") == over.MaxLevel("claws") && over.Level("claws") == 5, $"a saved level above the max loads as the max: {over.Level("claws")}");
        UpgradeTree under = Croc(new GDict { { "claws", -3L } });
        Check(under.Level("claws") == 0, "a negative saved level loads as 0");
        UpgradeTree unknown = Croc(new GDict { { "no_such_node", 2L } });
        Check(unknown.LevelsOwned() == 0, "a saved id the tree does not have is dropped");
    }

    // The bank must cover the cost: one short is refused, the exact cost buys one level and returns that cost.
    static void BuyAtCost()
    {
        UpgradeTree tree = Croc(new GDict());
        long cost = tree.Cost("claws");
        Check(cost > 0 && !tree.CanBuy("claws", cost - 1) && tree.CanBuy("claws", cost), $"Swinging Tail: {cost - 1} is refused, {cost} buys");
        Check(tree.Buy("claws", cost - 1) == 0 && tree.Level("claws") == 0, "a refused buy returns 0 and leaves the level");
        long paid = tree.Buy("claws", cost);
        Check(paid == cost && tree.Level("claws") == 1, $"a buy returns its cost and adds one level: paid {paid}, level {tree.Level("claws")}");
        Check(tree.Cost("claws") != cost && tree.Cost("claws") > 0, "the next level has its own price");
    }

    // docs/domain/features.md "Tree map and buying": 58 nodes, 43 stat, 13 verb, 2 stage; 37 reptilian, 21 shared.
    static void NodeCounts()
    {
        GArray<GDict> defs = Content.Upgrades();
        int stat = 0, verb = 0, stage = 0, reptilian = 0, shared = 0;
        UpgradeTree all = new UpgradeTree(defs);
        foreach (GDict def in defs)
        {
            string kind = all.Kind(Gd.Str(def["id"]));
            if (kind == "stat") stat++;
            else if (kind == "verb") verb++;
            else if (kind == "stage") stage++;
            string owner = Gd.Str(def.Get("species", ""));
            if (owner == "reptilian") reptilian++;
            else if (owner == "") shared++;
        }
        Check(defs.Size() == 58 && stat == 43 && verb == 13 && stage == 2, $"58 nodes, 43 stat, 13 verb, 2 stage: {defs.Size()}, {stat}, {verb}, {stage}");
        Check(reptilian == 37 && shared == 21, $"37 reptilian and 21 shared: {reptilian}, {shared}");
        Check(Croc(new GDict()).LevelsTotal() == all.LevelsTotal(), "the croc's tree holds every node (no other species' nodes exist)");
    }

    // Growth.BodyScale: each level owned grows the body by growth_per_level; an evolution (size + 1) a lot more.
    static void BodyGrowth()
    {
        GDict city = CityGrowth.TuningFor(Content.Tuning(), 1)["city"];
        double perLevel = Num.F(city["growth_per_level"]);
        double baseScale = Growth.BodyScale(new GDict { { "size", 1.0 }, { "growth", 0.0 } }, city);
        double oneLevel = Growth.BodyScale(new GDict { { "size", 1.0 }, { "growth", 1.0 } }, city);
        double evolved = Growth.BodyScale(new GDict { { "size", 2.0 }, { "growth", 1.0 } }, city);
        Check(Math.Abs(baseScale - Num.F(city["young_scale"])) < EPS, $"the baby with no levels stands at young_scale: {baseScale}");
        Check(Math.Abs(oneLevel / baseScale - (1.0 + perLevel)) < EPS, $"one level grows the body by growth_per_level ({perLevel}): x{oneLevel / baseScale}");
        Check(evolved / oneLevel > 1.0 + 10.0 * perLevel, $"an evolution grows the body far more than a level: x{evolved / oneLevel}");
        Check(Math.Abs(Growth.BodyScale(new GDict(), city) - baseScale) < EPS, "no size or growth stat reads as size 1, growth 0");
    }

    // Growth.StageStats: the stage's tuning "body" scales speed and hp; the rest is copied; the input is kept.
    static void StageBody()
    {
        GDict tuning = CityGrowth.TuningFor(Content.Tuning(), 1);
        GDict body = tuning.Get("body", new GDict());
        double speedMult = Num.F(body.Get("speed_mult", 1.0)), hpMult = Num.F(body.Get("hp_mult", 1.0));
        GDict stats = new GDict { { "speed", 8.0 }, { "hp", 200.0 }, { "armor", 3.0 } };
        GDict staged = Growth.StageStats(stats, tuning);
        Check(Math.Abs(Num.F(staged["speed"]) - 8.0 * speedMult) < EPS && Math.Abs(Num.F(staged["hp"]) - 200.0 * hpMult) < EPS,
            $"the young stage scales speed x{speedMult} and hp x{hpMult}");
        Check(Num.F(staged["armor"]) == 3.0 && Num.F(stats["speed"]) == 8.0 && Num.F(stats["hp"]) == 200.0, "other stats are copied and the input is left alone");
        GDict plain = Growth.StageStats(stats, new GDict());
        Check(Num.F(plain["speed"]) == 8.0 && Num.F(plain["hp"]) == 200.0, "a stage with no body row leaves speed and hp as they are");
    }
}
