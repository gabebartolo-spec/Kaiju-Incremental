// The slot states the access matrix's principal columns stand for (intake:testing-authorization,
// docs/security/authorization.md "Principals"). The game has no credential, so a column is set up by putting its
// slot on disk under a scratch player folder (ScratchUser): an Active save, an Unreadable file, or a save this
// build will not continue (Not in this version). Ids are kept apart on purpose (slot 2 holds specimen 5 with seed
// 7002, slot 3 specimen 9 with seed 7003), so a check that read the wrong slot shows it. File times are set
// explicitly, never read from the clock.
using System;
using System.IO;
using Kaiju.Game;
using Kaiju.Sim;

static class AuthzFixtures
{
    public const string Croc = "reptilian";
    // A species in data/species.json but outside tuning demo.species (Not in this version in a demo build).
    public const string OutsideDemo = "insectoid";
    // A species no data names (Not in this version in any build).
    public const string Unknown = "no_such_species";
    // An Unreadable slot: text that is not JSON, and a save from a newer game version.
    public const string BadJson = "{ this is not json";
    public const string NewerVersion = "{\"version\": 7, \"species\": \"reptilian\", \"runs\": 4}";

    // A fixed base for file times (LatestSlot orders by them); never the clock.
    static readonly DateTime TimeBase = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // The seed, specimen and run count slot n's Active save gets: distinct per slot.
    public static long SeedOf(int slot) => 7000 + slot;
    public static long SpecimenOf(int slot) => 2 * slot + 1;
    public static long RunsOf(int slot) => 10 * slot + 1;
    public static long RubbleOf(int slot) => 1000 * slot + 37;

    // An Active save of the croc in slot `slot`, written through SaveFile.SaveGame; returns it as written.
    public static GDict Active(int slot, string species = Croc)
    {
        GDict save = SaveFactory.Make(species, SeedOf(slot), SpecimenOf(slot), RunsOf(slot), RubbleOf(slot));
        SaveFactory.Write(save, slot);
        return save;
    }

    // Writes `save` (as given) into slot `slot`.
    public static void Put(GDict save, int slot) => SaveFactory.Write(save, slot);

    // The kinds of Unreadable file.
    public static readonly string[] UnreadableKinds = { "bad json", "newer version" };

    public static void Unreadable(int slot, string kind) => SaveFactory.WriteRaw(slot, kind == "bad json" ? BadJson : NewerVersion);

    // The three causes of Not in this version (docs/domain/user-model.md "States"). Each runs under the build it
    // needs (DemoBuild below): a demo save in a full build, a species outside demo.species in a demo build, and a
    // species no data names.
    public static readonly string[] NivKinds = { "demo save in full build", "species outside the demo", "unknown species" };

    // True when cause `kind` needs a demo build; false for a full build.
    public static bool NivNeedsDemo(string kind) => kind != "demo save in full build";

    // Slot `slot` in Not in this version by cause `kind`; call inside a DemoBuild of NivNeedsDemo(kind). The save
    // carries a titans_unlocked entry, so whether start over keeps it shows.
    public static GDict Niv(int slot, string kind)
    {
        string species = kind == "species outside the demo" ? OutsideDemo : kind == "unknown species" ? Unknown : Croc;
        GDict save = SaveFactory.Make(species, SeedOf(slot), SpecimenOf(slot), RunsOf(slot), RubbleOf(slot));
        if (kind == "demo save in full build") save["demo"] = true;
        save[UnlockKey()] = Gd.Arr("komodo");
        SaveFactory.Write(save, slot);
        return save;
    }

    // The save key the creation rack keeps unlocked titans under (tuning creation.save_key).
    public static string UnlockKey() => Gd.Str(Content.Section("creation")["save_key"]);

    // The raw text of slot `slot`'s file, or null when there is none: what a check compares before and after.
    public static string Raw(int slot)
    {
        string path = UserDir.Path(SaveFile.PathOf(slot));
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    public static string RawFile(string name)
    {
        string path = UserDir.Path(name);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    // Sets slot `slot`'s file time to the base plus `minutes`, so LatestSlot's order is chosen, not timed.
    public static void Stamp(int slot, int minutes) =>
        File.SetLastWriteTimeUtc(UserDir.Path(SaveFile.PathOf(slot)), TimeBase.AddMinutes(minutes));

    // A run result as RampageSim.Result gives it, with the keys Bank reads.
    public static GDict Result(string reason, long rubble)
    {
        return new GDict
        {
            { "reason", reason }, { "rubble", rubble }, { "city_seconds", 42.5 }, { "buildings", 3L },
            { "civilians", 4L }, { "fled", 5L }, { "seconds", 61.0 }, { "destruction", 0.25 },
        };
    }

    // The continent row of `id` (data/continents.json).
    public static GDict Continent(string id) => Content.Continent(id);
}

// The demo switch (tuning demo.enabled) set for one block and put back after.
//   using (new DemoBuild(false)) { ... a full build ... }
sealed class DemoBuild : IDisposable
{
    readonly Variant was;

    public DemoBuild(bool demo)
    {
        was = Content.Section("demo")["enabled"];
        Content.Section("demo")["enabled"] = demo;
    }

    public void Dispose() => Content.Section("demo")["enabled"] = was;
}
