// -flow-smoke -flow-still: the first rampage's own screens, as Godot's tools/capture/capture_rampage_screens.gd
// takes them: the HUD once the smoke is due to pause, then the pause menu, photo mode as it opens and the report
// panel, each asked for before the smoke step that leaves it (FlowStills.Asking, read by FlowStills.Busy).
using UnityEngine;

public sealed partial class GameFlow
{
    void OnEnable() => FlowStills.Asking = RampageStill;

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

    bool SmokeFirstRun() => smoke && Now == State.Rampage && smokeRuns == 0 && game != null && game.Loaded;

    bool PauseShown() => game.Paused && pause != null && pause.gameObject.activeSelf;
}
