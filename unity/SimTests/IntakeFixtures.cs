// Shared helpers for the intake checks (intake:testing-setup) and every later intake testing item: one tally for
// the "intake: passed / failed / xfail / blocked" line, a strict expected-fail keyed by finding id, a BLOCKED
// counter, a scratch player folder and a save factory. Seeded by design: saves pin their city seed, and the
// scratch folder's random name only keeps two runs at once apart (it never reaches a sim).
using System;
using System.IO;
using Kaiju.Game;
using Kaiju.Sim;

static class Intake
{
    // Prefix of every scratch folder an intake check makes under the temp folder.
    public const string ScratchPrefix = "kaiju_intake_";

    public static int Passed, Failed, XFail, Blocked;

    // One characterization check: passes when `ok`.
    public static void Check(bool ok, string what)
    {
        if (ok)
        {
            Passed++;
            return;
        }
        Failed++;
        Console.WriteLine("intake FAILED: " + what);
    }

    // A strict expected-fail for finding `finding` (an F-0xx id, named at the call): `reproduces` is true while
    // the bug still shows. Counted as xfail while it does; a failure once it stops, so the fix is noticed and the
    // intended-behavior test can be un-skipped.
    public static void ExpectFail(string finding, bool reproduces, string what)
    {
        if (reproduces)
        {
            XFail++;
            return;
        }
        Failed++;
        Console.WriteLine($"intake FAILED: {finding} no longer reproduces ({what}): delete its characterization, un-skip its intended test");
    }

    // A check that cannot run here. Never a pass: the summary line counts it on its own.
    public static void Block(string reason)
    {
        Blocked++;
        Console.WriteLine("intake BLOCKED: " + reason);
    }

    // The one summary line Program prints last.
    public static string Summary() => $"intake: {Passed} passed, {Failed} failed, {XFail} xfail, {Blocked} blocked";

    // A new, empty folder under the temp folder, named so no other run shares it.
    public static string NewScratchDir(string what)
    {
        string dir = Path.Combine(Path.GetTempPath(), ScratchPrefix + what + "_" + Guid.NewGuid().ToString("N")); // seed-ok: a folder name, never a sim value
        Directory.CreateDirectory(dir);
        return dir;
    }
}

// The player's folder pointed at a fresh scratch folder for one check, and everything SaveFile holds put back after.
//   using (var user = new ScratchUser("save")) { ... }
sealed class ScratchUser : IDisposable
{
    public readonly string Dir;
    readonly string oldRoot;
    readonly int oldSlot;
    readonly long oldPin;
    readonly Action<string> oldWarn;

    public ScratchUser(string what)
    {
        oldRoot = UserDir.Root;
        oldSlot = SaveFile.Slot;
        oldPin = SaveFile.PinnedSeed;
        oldWarn = SaveFile.Warn;
        Dir = Intake.NewScratchDir(what);
        UserDir.Root = Dir;
        SaveFile.Warn = text => { }; // refusals are expected in these checks
    }

    public void Dispose()
    {
        UserDir.Root = oldRoot;
        SaveFile.Slot = oldSlot;
        SaveFile.PinnedSeed = oldPin;
        SaveFile.Warn = oldWarn;
        try { Directory.Delete(Dir, true); } catch (IOException) { }
    }
}

// Saves to seed a check with. Slot, specimen, run count and city seed are each given by the caller, so a check
// can keep them different from one another (slot 2 holding specimen 5), and a mix-up shows.
static class SaveFactory
{
    // A new save of `species` with its counters set; nothing is written.
    public static GDict Make(string species, long citySeed, long specimen, long runs, long rubble)
    {
        GDict save = SaveFile.NewSave(species, citySeed);
        save["specimen"] = specimen;
        save["runs"] = runs;
        save["rubble"] = rubble;
        return save;
    }

    // Writes `save` into slot `slot` through the game's own SaveGame; false when it could not.
    public static bool Write(GDict save, int slot) => SaveFile.SaveGame(save, slot);

    // Puts raw text in slot `slot`'s file, as a damaged or newer file would sit there.
    public static void WriteRaw(int slot, string text) => UserDir.WriteText(SaveFile.PathOf(slot), text);
}
