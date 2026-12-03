// Integration-layer smoke (intake:testing-setup): the real save code on the real file system, in a scratch
// player folder, one allowed and one denied case, and the native core when the run asked for it.
//   allowed: a save written to slot 2 through SaveFile.SaveGame reads back the same, and slot 1 stays empty;
//   denied:  a slot file from a newer game version ("Not in this version", docs/domain/user-model.md) loads as
//            nothing, shows as taken but unreadable, and is left byte for byte as it was;
//   native:  with SIM_NATIVE=on the DLL's KaijuSettle class is there (the run already stopped if the DLL is not).
using System;
using Kaiju.Game;
using Kaiju.Sim;

static class IntakeIntegrationSmokeCheck
{
    // Ids kept apart on purpose: slot 2 holds specimen 5 with 3 runs, so a mix-up of one for another shows.
    const int SavedSlot = 2, EmptySlot = 1, NewerSlot = 3;
    const long Specimen = 5, Runs = 3, Rubble = 1234, CitySeed = 77;
    const string NewerFile = "{\"version\": 7, \"runs\": 4}";

    public static int Run(bool native)
    {
        int failedBefore = Intake.Failed;
        using (new ScratchUser("integration"))
        {
            Allowed();
            Denied();
        }
        if (native) Intake.Check(ClassDB.ClassExists("KaijuSettle"), "the native DLL's KaijuSettle class is loaded");
        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake integration smoke: {(failed == 0 ? "ok" : failed + " failed")} (native {(native ? "on" : "off")})");
        return failed;
    }

    static void Allowed()
    {
        GDict save = SaveFactory.Make("reptilian", CitySeed, Specimen, Runs, Rubble);
        Intake.Check(SaveFactory.Write(save, SavedSlot), "a save is written to slot 2");
        GDict back = SaveFile.LoadGame(SavedSlot);
        Intake.Check(Num.I(back.Get("specimen", 0L)) == Specimen && Num.I(back.Get("runs", 0L)) == Runs
            && Num.I(back.Get("rubble", 0L)) == Rubble && Num.I(back.Get("seed", 0L)) == CitySeed,
            "slot 2 reads back its specimen, runs, rubble and city seed: " + Json.Stringify(back, ""));
        Intake.Check(Num.I(back.Get("version", 0L)) == SaveFile.Version, "the saved file carries this game's save version");
        Intake.Check(!SaveFile.HasSave(EmptySlot), "slot 1 stays empty");
    }

    static void Denied()
    {
        SaveFactory.WriteRaw(NewerSlot, NewerFile);
        Intake.Check(SaveFile.LoadGame(NewerSlot).IsEmpty(), "a slot from a newer version loads as nothing");
        SlotInfo info = SaveFile.Info(NewerSlot);
        Intake.Check(info.Taken && !info.Readable && !info.Continues, "the newer slot shows as taken, unreadable, not continuable");
        Intake.Check(UserDir.ReadText(SaveFile.PathOf(NewerSlot)) == NewerFile, "the newer slot's file is left as it was");
    }
}
