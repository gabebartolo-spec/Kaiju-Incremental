// The safety guard's own smoke tests (IntakeGuard.cs): with every target local it passes, and each kind of
// non-local target makes it abort with its own reason. Nothing here writes; the folders named are never made.
using System;
using System.Collections.Generic;
using System.IO;

static class IntakeGuardCheck
{
    public static int Run(string repoRoot)
    {
        int failedBefore = Intake.Failed;
        string temp = Path.GetTempPath();
        string scratch = Path.Combine(temp, Intake.ScratchPrefix + "guard_case");
        string player = IntakeGuard.PlayerFolder();
        string elsewhere = Path.GetFullPath(Path.Combine(repoRoot, "..", "kaiju_intake_not_temp"));
        string golden = Path.Combine(repoRoot, "unity", "SimTests", "golden");
        Func<string, bool> git = dir => IntakeGuard.GitTracks(repoRoot, dir);
        var none = new List<string>();

        List<string> local = IntakeGuard.Problems(scratch, repoRoot, null, repoRoot, temp, player, git, none);
        Intake.Check(local.Count == 0, "guard passes when every target is local: " + string.Join("; ", local));
        Intake.Check(IntakeGuard.OpenersIn(typeof(IntakeGuard).Assembly).Count == 0, "no opener type is compiled into SimTests");
        Intake.Check(!IntakeGuard.GitTracks(repoRoot, temp), "a folder outside the repo holds no tracked file");

        Aborts("an empty player folder (the working folder)", "is empty",
            IntakeGuard.Problems("", repoRoot, null, repoRoot, temp, player, git, none));
        Aborts("the player's own folder", "the player's own folder",
            IntakeGuard.Problems(player, repoRoot, null, repoRoot, temp, player, git, none));
        Aborts("a player folder outside temp", "outside the temp folder",
            IntakeGuard.Problems(elsewhere, repoRoot, null, repoRoot, temp, player, git, none));
        Aborts("a player folder inside the repo", "inside the repo",
            IntakeGuard.Problems(Path.Combine(repoRoot, "unity"), repoRoot, null, repoRoot, temp, player, git, none));
        Aborts("a data root that is not the repo", "is not the repo",
            IntakeGuard.Problems(scratch, temp, null, repoRoot, temp, player, git, none));
        Aborts("a SIM_LOG_TEXT folder that does not exist", "not an existing folder",
            IntakeGuard.Problems(scratch, repoRoot, scratch, repoRoot, temp, player, git, none));
        Aborts("a SIM_LOG_TEXT folder holding tracked files", "holds files the repo tracks",
            IntakeGuard.Problems(scratch, repoRoot, golden, repoRoot, temp, player, git, none));
        Aborts("an opener compiled into the tests", "opener DemoEndScreen",
            IntakeGuard.Problems(scratch, repoRoot, null, repoRoot, temp, player, git, new List<string> { "DemoEndScreen" }));

        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake guard smoke: {(failed == 0 ? "ok" : failed + " failed")}");
        return failed;
    }

    // One abort case: among its reasons the guard names `want`, the one this case is about.
    static void Aborts(string what, string want, List<string> problems)
    {
        bool named = problems.Exists(p => p.Contains(want));
        Intake.Check(named, $"guard aborts on {what} with '{want}': got [{string.Join("; ", problems)}]");
    }
}
