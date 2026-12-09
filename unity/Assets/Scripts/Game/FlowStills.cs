// -flow-still <dir>: a 1080p PNG of each flow screen as it is shown, <dir>/<screen>.png (title, settings,
// creation, globe, loading, results, tree, demo_end, and in the first rampage its HUD, pause menu, photo mode
// and report panel), what Godot's tools/capture/capture_screens.gd, capture_title.gd, capture_results.gd,
// capture_tree.gd and capture_rampage_screens.gd saved. Meant for -flow-smoke, which walks every screen
// and waits while a still is owed (Busy), so it never presses on past a screen before its shot.
// Each screen is taken once, the first time it is on show and settled: SETTLE frames, as capture_screens.gd and
// capture_tree.gd wait, then whatever else the screen asks for (the results' count landed, as
// capture_results.gd). The loading screen is taken the frame it is drawn: the load blocks the frames after.
// A window that is not 1920x1080 is scaled to it (logged), so every still is 1080p (D-339).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using S = Kaiju.Sim;

public sealed class FlowStills : MonoBehaviour
{
    public const string FLAG = "-flow-still";
    // capture_screens.gd / capture_tree.gd SETTLE: frames a screen is on show before its shot.
    public const int SETTLE = 20;
    // Seconds a still waits to settle before it is given up (the smoke run is not held past it).
    const float GIVE_UP = 60f;
    const int WIDTH = 1920, HEIGHT = 1080;
    // The loading meter's still waits for this many of its stages (part full).
    const int LOADING_METER_STAGE = 3;
    // capture_demo.gd: the thanks still is taken SETTLE frames after the buy and ROAR_SHOT_FRAME more, mid-roar.
    const int DEMO_SETTLE = 12, ROAR_SHOT_FRAME = 50;
    // capture_creation.gd DRAW_SHOT: share of the lab's trip at which its pour stills are taken.
    const double DRAW_SHOT = 0.42;
    // capture_creation.gd DISH_HOLD: frames the dish is held before its still; TAKEOVER_SHOT: share of the
    // takeover at which its still is taken.
    const int DISH_HOLD = 25;
    const double TAKEOVER_SHOT = 0.4;
    // capture_creation.gd OVERLOAD_SHOT: share of the takeover at which its overload still is taken.
    const double OVERLOAD_SHOT = 0.95;
    // capture_demo.gd TOTALS: the stand-in totals its thanks still shows (a ~2 h demo playthrough), so the two
    // stills compare. Capture only: the game shows the save's own totals.
    static readonly (string key, long value)[] DEMO_TOTALS =
    {
        ("biomass", 482310), ("buildings", 1286), ("eaten", 9740), ("fled", 21365), ("military", 413), ("seconds", 7350),
    };
    public static readonly string[] SCREENS = { "title", "settings", "creation", "globe", "loading", "results", "tree", "demo_end",
        "rampage", "pause", "photo", "report", "mission", "mission_bonus" };

    // A still asked for and not yet taken: its name, the frame to wait for, and the screen's conditions.
    sealed class Ask
    {
        public string name;
        public int frame;
        public float since;
        public Func<bool> on, ready;
    }

    static string dir;
    static FlowStills host;
    static readonly HashSet<string> taken = new HashSet<string>();
    static readonly List<Ask> owed = new List<Ask>();
    // Names already asked for through First (taken or missed), so a caller asks once.
    static readonly HashSet<string> asked = new HashSet<string>();
    static bool taking;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        Application.quitting -= Report;
        dir = null;
        host = null;
        taken.Clear();
        owed.Clear();
        asked.Clear();
        taking = false;
    }

    // True when -flow-still was given a folder.
    public static bool On => dir != null;
    // A screen's own ask for its next still (GameFlow.Stills.cs); true while it is owed one.
    public static Func<bool> Asking;
    // True while a still is owed: the smoke run waits.
    public static bool Busy => owed.Count > 0 || (Asking != null && Asking());
    // True once the still `name` has been written.
    public static bool Taken(string name) => taken.Contains(name);

    // Reads -flow-still <dir> once; the folder is made and the stills' host outlives scene reloads.
    public static void Boot(string[] args)
    {
        if (host != null) return;
        int i = Array.IndexOf(args, FLAG);
        if (i < 0) return;
        if (i + 1 >= args.Length || args[i + 1].StartsWith("-", StringComparison.Ordinal))
        {
            Debug.LogWarning($"flow: {FLAG} needs a folder, no stills");
            return;
        }
        try
        {
            dir = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(dir);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"flow: no stills, folder {args[i + 1]} not made ({e.Message})");
            dir = null;
            return;
        }
        GameObject go = new GameObject("FlowStills");
        DontDestroyOnLoad(go);
        host = go.AddComponent<FlowStills>();
        Application.quitting += Report;
        Debug.Log($"flow: stills on, {SCREENS.Length} screens into {dir}");
    }

    // The still of the flow state just entered (the rampage has none; results are asked for by name).
    public static void Want(GameFlow.State state)
    {
        string name;
        switch (state)
        {
            case GameFlow.State.Title: name = "title"; break;
            case GameFlow.State.Creation: name = "creation"; break;
            case GameFlow.State.Globe: name = "globe"; break;
            case GameFlow.State.Tree: name = "tree"; break;
            case GameFlow.State.DemoEnd: name = "demo_end"; break;
            default: return;
        }
        // The title's own still is the title alone, never the settings over it, once its city stands and the
        // bay is at rest (capture_title.gd waits for TitleBackdrop.is_loaded and, with --rest, for no shiver).
        int settle = state == GameFlow.State.DemoEnd ? DEMO_SETTLE + ROAR_SHOT_FRAME : SETTLE;
        Want(name, () => GameFlow.Now == state && !SettingsScreen.IsOpen, settle, () => state != GameFlow.State.Title || (TitleCityView.Settled && TitleCityView.AtRest));
    }

    // The save the demo card is shown from while stills are on: a copy with capture_demo.gd's stand-in totals.
    public static S.GDict DemoSave(S.GDict save)
    {
        if (!On) return save;
        var copy = new S.GDict();
        copy.Merge(save);
        var totals = new S.GDict();
        foreach ((string key, long value) in DEMO_TOTALS) totals[key] = value;
        copy["totals"] = totals;
        return copy;
    }

    // A still of `name` once `settle` frames have passed and `ready` holds, if `on` still holds then (the screen
    // is still on show; otherwise it is asked again the next time it shows). Taken once per name.
    // capture_creation.gd's 02_draw, 03_dish, 03b_canister and 04_takeover: the lab mid-pour, DRAW_SHOT through
    // the injector's trip to the vial (Place) and through the injection (Inject); the dish DISH_HOLD frames after
    // it is reached; the takeover TAKEOVER_SHOT and OVERLOAD_SHOT through it. Called after each lab tick; the lab stops ticking
    // while a still is owed, so the shot lands on that tick.
    public static void WantLab(Kaiju.Game.CreationSteps steps)
    {
        if (!On) return;
        string name;
        double share;
        switch (steps.Step)
        {
            case Kaiju.Game.CreationStep.Place: name = "creation_draw"; share = DRAW_SHOT; break;
            case Kaiju.Game.CreationStep.Dish: name = "creation_dish"; share = 0.0; break;
            case Kaiju.Game.CreationStep.Inject: name = "creation_canister"; share = DRAW_SHOT; break;
            case Kaiju.Game.CreationStep.Takeover: name = "creation_takeover"; share = TAKEOVER_SHOT; break;
            default: return;
        }
        if (steps.Step == Kaiju.Game.CreationStep.Takeover
            && steps.StepTick == Kaiju.Game.CreationLab.Round(steps.Ticks(steps.Step) * OVERLOAD_SHOT))
            Want("creation_overload", () => GameFlow.Now == GameFlow.State.Creation, 0);
        bool dish = steps.Step == Kaiju.Game.CreationStep.Dish;
        int at = dish ? 0 : Kaiju.Game.CreationLab.Round(steps.Ticks(steps.Step) * share);
        if (steps.StepTick != at) return;
        Want(name, () => GameFlow.Now == GameFlow.State.Creation, dish ? DISH_HOLD : 0);
    }

    // The loading screen as it shows, and again with its meter part full (LOADING_METER_STAGE stages built).
    public static void WantLoading()
    {
        Want("loading", () => Loading.Shown, 0);
        Want("loading_meter", () => Loading.Shown, 0, () => Loading.Done >= LOADING_METER_STAGE);
    }

    // capture_rampage_screens.gd's rampage, pause, photo and report: true the first time `name` is asked for (the
    // still is queued and the caller waits for it before moving on), false after, taken or missed.
    public static bool First(string name, Func<bool> on, Func<bool> ready = null)
    {
        if (!On || !asked.Add(name)) return false;
        Want(name, on, SETTLE, ready);
        return true;
    }

    // Queues the still `name`; a name already taken or queued is skipped.
    public static void Want(string name, Func<bool> on, int settle = SETTLE, Func<bool> ready = null)
    {
        if (!On || taken.Contains(name) || owed.Any(a => a.name == name)) return;
        owed.Add(new Ask { name = name, frame = Time.frameCount + settle, since = Time.realtimeSinceStartup, on = on, ready = ready });
    }

    void LateUpdate()
    {
        if (taking || owed.Count == 0) return;
        Ask ask = owed[0];
        if (!Holds(ask.on))
        {
            Debug.Log($"flow: still {ask.name} missed, the screen went before it settled");
            owed.RemoveAt(0);
            return;
        }
        if (Time.frameCount < ask.frame) return;
        if (ask.ready != null && !Holds(ask.ready))
        {
            if (Time.realtimeSinceStartup - ask.since < GIVE_UP) return;
            Debug.LogWarning($"flow: still {ask.name} missed, not settled in {GIVE_UP:F0} s");
            owed.RemoveAt(0);
            return;
        }
        taking = true;
        StartCoroutine(Take(ask));
    }

    // A predicate that throws (a screen torn down under it) is a screen no longer on show.
    static bool Holds(Func<bool> test)
    {
        if (test == null) return true;
        try { return test(); }
        catch (Exception) { return false; }
    }

    // Captures the frame at its end and writes <dir>/<name>.png at 1080p.
    IEnumerator Take(Ask ask)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = null, png = null;
        RenderTexture rt = null;
        try
        {
            shot = ScreenCapture.CaptureScreenshotAsTexture();
            int w = shot.width, h = shot.height;
            // Always through a 1080p target: the size is fixed and any alpha the back buffer holds is dropped.
            // The grab holds the screen's display bytes in a texture marked linear, so the target is linear too:
            // an sRGB target encoded them a second time (the crawl red d42a1f saved as eb715d, every dark lifted).
            rt = RenderTexture.GetTemporary(WIDTH, HEIGHT, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(shot, rt);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = rt;
            png = new Texture2D(WIDTH, HEIGHT, TextureFormat.RGB24, false);
            png.ReadPixels(new Rect(0, 0, WIDTH, HEIGHT), 0, 0, false);
            png.Apply(false);
            RenderTexture.active = before;
            string path = Path.Combine(dir, ask.name + ".png");
            File.WriteAllBytes(path, png.EncodeToPNG());
            taken.Add(ask.name);
            string scaled = w != WIDTH || h != HEIGHT ? $" (window {w}x{h}, scaled to {WIDTH}x{HEIGHT})" : "";
            Debug.Log($"flow: still {path}{scaled}");
        }
        catch (Exception e)
        {
            // A warning, not an exception: the smoke run fails on any exception in the log.
            Debug.LogWarning($"flow: still {ask.name} not saved ({e.Message})");
        }
        finally
        {
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (shot != null) Destroy(shot);
            if (png != null) Destroy(png);
            owed.Remove(ask);
            taking = false;
        }
    }

    // The last line: which screens have a still.
    static void Report()
    {
        string[] missing = SCREENS.Where(s => !taken.Contains(s)).ToArray();
        Debug.Log($"flow: stills {SCREENS.Length - missing.Length} of {SCREENS.Length} saved in {dir}{(missing.Length > 0 ? ", missing " + string.Join(", ", missing) : "")}");
    }
}
