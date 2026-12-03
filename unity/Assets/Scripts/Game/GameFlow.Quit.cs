// The window's own close (Alt+F4, the X) and the run it interrupts. Quitting mid-rampage is an end too: the run banks
// what it earned before the game leaves (D-486, director 2026-12-03, intake Open question 5). Unity only; Godot is
// the reference and still banks nothing on a close.
using Kaiju.Game;
using UnityEngine;
using S = Kaiju.Sim;

public sealed partial class GameFlow
{
    bool banked;  // the run in play has banked (OnFinished, or BankUnfinished on a quit)

    // The window's own close (Alt+F4, the X) leaves as the QUIT buttons do (main.gd _notification). A rampage
    // still playing banks what it earned first: quitting is an end too (director 2026-12-03, intake Open question 5).
    static bool WantsToQuit()
    {
        if (!Quit.Quitting && !smokeOver)
        {
            if (live != null) live.BankUnfinished();
            Quit.Now();
        }
        return true;
    }

    // The run in play, not yet banked by OnFinished, banks as it stands and is saved: the sim's result so far, or
    // its end result when the end beat is still playing.
    void BankUnfinished()
    {
        if (banked || game == null || !game.Loaded || Pending == null) return;
        banked = true;
        S.GDict result = game.Result ?? game.ResultNow();
        SaveFile.Bank(Save, result, Pending.endless);
        SaveFile.SaveGame(Save);
        Debug.Log($"flow: quit mid-rampage banked {S.Num.I(result.Get("rubble", 0L))} biomass, biomass {Biomass()}, runs {Runs()}");
    }
}
