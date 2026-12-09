// -flow-smoke -flow-still: the first rampage's own screens, as Godot's tools/capture/capture_rampage_screens.gd
// takes them: the HUD once the smoke is due to pause, then the pause menu, photo mode as it opens and the report
// panel, each asked for before the smoke step that leaves it (FlowStills.Asking, read by FlowStills.Busy). After
// the results, a city's WIN / LOSE (first rampage, before LOSE) and its bonus pick (last rampage, after WIN).
using UnityEngine;

public sealed partial class GameFlow
{
    void OnEnable() => FlowStills.Asking = () => RampageStill() || MissionStill();

    void OnDisable() => FlowStills.Asking = null;

    // True while the smoke waits for one of the first rampage's stills.
    bool RampageStill()
    {
        if (!SmokeFirstRun()) return false;
        switch (smokeStep)
        {
            case 1: return Time.realtimeSinceStartup - stepAt >= SMOKE_PAUSE_AT && FlowStills.First("rampage", () => !game.Paused);
            case 2: return FlowStills.First("pause", PauseShown);
            case 3: return FlowStills.First("photo", () => PhotoMode.Current != null);
            case 5: return FlowStills.First("report", () => game.Paused, () => pause.GetComponentInChildren<FeedbackKeys>() != null);
            default: return false;
        }
    }

    // True while the smoke waits for a mission still (smokeRuns counts banked rampages, so 1 is the first).
    bool MissionStill()
    {
        if (!smoke || Now != State.Results || screen == null || screen.name != "Mission") return false;
        if (smokeRuns == 1 && smokeStep == 2) return FlowStills.First("mission", () => Find(screen, "Lose") != null);
        if (smokeStep == 3) return FlowStills.First("mission_bonus", () => Find(screen, "Bonus0") != null);
        return false;
    }

    bool SmokeFirstRun() => smoke && Now == State.Rampage && smokeRuns == 0 && game != null && game.Loaded;

    bool PauseShown() => game.Paused && pause != null && pause.gameObject.activeSelf;
}
