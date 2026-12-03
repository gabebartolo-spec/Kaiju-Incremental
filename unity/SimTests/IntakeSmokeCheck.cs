// Unit-layer smoke (intake:testing-setup): a pure assertion on the game logic, with no file, no DLL and no sim
// run, proving the intake tally and the SimTests wiring reach plain C#. Json.Number writes a whole number as an
// integer, however large, and a fraction as itself (GameLogic/Json.cs).
using System;
using Kaiju.Game;

static class IntakeSmokeCheck
{
    // A bank far past what a float keeps whole (SaveCheck.BigBank).
    const double BigWhole = 9000000000000.0;
    const double Fraction = 2.5;

    public static int Run()
    {
        int failedBefore = Intake.Failed;
        Intake.Check(Json.Number(BigWhole) == "9000000000000", "a large whole number is written as an integer: " + Json.Number(BigWhole));
        Intake.Check(Json.Number(Fraction) == "2.5", "a fraction is written as itself: " + Json.Number(Fraction));
        Intake.Check(Json.Number(double.NaN) == "0", "a number that is not finite is written as 0");
        int failed = Intake.Failed - failedBefore;
        Console.WriteLine($"intake unit smoke: {(failed == 0 ? "ok" : failed + " failed")}");
        return failed;
    }
}
