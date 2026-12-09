// The graphics preview beside Settings (scenes/graphics_preview.gd; comment #90, director 2026-10-22: "a live
// example of what that will look like so players can choose their tolerance"): a small burning street corner (the
// game's own fire with its smoke, and the game's own blast going off every BLAST_EVERY seconds) drawn live at the
// graphics level in use, with the level and frame rate under it. Each level change puts the new row on its camera,
// sun and volume (GraphicsView) and on its particles, so the picture changes as the player steps GRAPHICS. While it
// is open the menu frame cap is lifted to the player's own (PlayerSettings.Previewing), so the rate shown is real.
// Godot gives the corner its own world (own_world_3d); Unity has one, so the corner stands FAR_AWAY (out of every
// game camera's reach), its volume sits on the Preview layer only its camera reads, and while its camera draws
// the scene's directional lights are off and the fire's shared shader values are the corner's, all put back after. Presentation only: nothing reaches the sim.
using System.Collections.Generic;
using Kaiju.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;
using Opt = Kaiju.Game.PlayerSettings;

public sealed class OptionsPreview : MonoBehaviour
{
    // The view's size at 1080p (px), 16:9, and its backdrop (graphics_preview.gd VIEW, the environment's colour).
    public const float VIEW_WIDTH = 420f, VIEW_HEIGHT = 236f;
    public static readonly Color VIEW_BACK = new Color32(0x1a, 0x1c, 0x24, 0xff);
    // The frame rate is counted over this long, as Godot's Engine.get_frames_per_second.
    const float COUNT_SECONDS = 1f;
    // graphics_preview.gd: the blast's beat and place, the fire's place, the camera's place and aim (Godot axes, m).
    const float BLAST_EVERY = 3f;
    static readonly Vector3 BLAST_AT = new Vector3(-3f, 0.6f, -2f), FIRE_AT = new Vector3(1.6f, 0f, 0.4f);
    static readonly Vector3 CAMERA_AT = new Vector3(7.5f, 4.5f, 9f), LOOK_AT = new Vector3(-0.5f, 1.6f, -1f);
    // _blast: BlastParts.core and fireball over a 1.2 x 0.6 x 1.2 m half box, radius 4 m.
    static readonly Vector3 BLAST_HALF = new Vector3(1.2f, 0.6f, 1.2f);
    const float BLAST_RADIUS = 4f;
    // Fire.new(1.2, 0.0): the fire's size and seed.
    const float FIRE_SIZE = 1.2f, FIRE_SEED = 0f;
    // The corner's buildings: centre on the ground and size (m), concrete grey on a dark road 40 m square.
    static readonly Vector3[] BLOCK_AT = { new Vector3(-4f, 0f, -5f), new Vector3(3f, 0f, -5.5f), new Vector3(-6.5f, 0f, 1.5f) };
    static readonly Vector3[] BLOCK_SIZE = { new Vector3(5f, 9f, 4f), new Vector3(4f, 6f, 3f), new Vector3(3f, 5f, 5f) };
    const float ROAD_SIDE = 40f, ROAD_THICK = 0.1f;
    static readonly Color ROAD = new Color32(0x2b, 0x2b, 0x2e, 0xff), WALL = new Color32(0x6d, 0x6a, 0x64, 0xff);
    // _build_corner: ambient 5a6070 x 0.6; the sun turned (-40, 35, 0) degrees at 0.7, with shadows; fov 55.
    static readonly Color AMBIENT = new Color32(0x5a, 0x60, 0x70, 0xff);
    const float AMBIENT_ENERGY = 0.6f, SUN_PITCH = -40f, SUN_TURN = 35f, SUN_ENERGY = 0.7f, FOV = 55f;
    // Godot's Environment defaults the corner keeps: tone map exposure and white 1, glow threshold 1 and strength 1.
    const float GODOT_TONEMAP_EXPOSURE = 1f, GODOT_TONEMAP_WHITE = 1f;
    const double GLOW_THRESHOLD = 1.0, GLOW = 1.0;
    // Godot's Camera3D near plane; far enough for the 40 m road.
    const float NEAR = 0.05f, FAR = 100f;
    const int DEPTH_BITS = 24;
    // Where the corner stands (Godot axes): past every game camera's far plane (4 km), so no game camera sees it.
    static readonly Vector3 FAR_AWAY = new Vector3(20000f, 0f, -20000f);
    const string LAYER = "Preview";

    static readonly int FIRE_TIME = Shader.PropertyToID("_FireTime"), BURST_TIME = Shader.PropertyToID("_BurstTime");
    static readonly int AMBIENT_ID = Shader.PropertyToID("_SliceAmbient"), SUN_DIR = Shader.PropertyToID("_FireSunDir");
    static readonly int SUN_COLOUR = Shader.PropertyToID("_FireSunColor"), FOCUS = Shader.PropertyToID("_SmokeFocus");

    Text line, title;
    int frames;
    float since, fps, clock, blastClock;
    string level = "";
    RawImage image;
    RenderTexture target;
    Camera cam;
    GameObject root;
    Light sun;
    HDAdditionalLightData sunData;
    VolumeProfile profile;
    Fires fires;
    CityFx fx;
    Fires.Burning fire;
    Vector4 ambient, sunDir, sunColour;
    Vector4[] saved;
    float savedFire, savedBurst;
    readonly List<Object> made = new List<Object>();
    readonly List<Light> dimmed = new List<Light>();

    // Builds the preview card under `parent`.
    public static OptionsPreview Build(Transform parent)
    {
        RectTransform card = UiKit.Panel(parent);
        Text title = UiKit.Label(card, "PREVIEW", UiKit.SIZE_BODY, UiKit.ACCENT);
        title.alignment = TextAnchor.MiddleCenter;
        RawImage view = UiKit.Box(card, "View").gameObject.AddComponent<RawImage>();
        view.color = Color.white;
        view.raycastTarget = false;
        UiKit.Size(view, VIEW_WIDTH, VIEW_HEIGHT);
        OptionsPreview p = card.gameObject.AddComponent<OptionsPreview>();
        p.image = view;
        p.line = UiKit.Label(card, "", UiKit.SIZE_SMALL);
        p.line.alignment = TextAnchor.MiddleCenter;
        p.fps = Time.unscaledDeltaTime > 0f ? 1f / Time.unscaledDeltaTime : 0f;
        p.title = title;
        Opt.Previewing = true;
        p.Corner();
        RenderPipelineManager.beginCameraRendering += p.Begin;
        RenderPipelineManager.endCameraRendering += p.End;
        p.Apply();
        p.Refresh();
        return p;
    }

    // Godot axes (relative to the corner) to Unity's world: moved FAR_AWAY, z negated.
    static Vector3 U(Vector3 g) => new Vector3(g.x + FAR_AWAY.x, g.y + FAR_AWAY.y, -(g.z + FAR_AWAY.z));

    // The street, three blocks, the sun, the volume, the camera, the fire and the blast's effects.
    void Corner()
    {
        Tuning tuning = SliceData.LoadTuning();
        float unit = SliceGame.ExposureUnit(tuning);
        root = new GameObject("graphics preview");
        made.Add(root);
        Shader lit = Resources.Load<Shader>("Shaders/SliceLit");
        Mesh cube = SliceGame.CubeMesh(1f, false);
        made.Add(cube);
        Block(cube, lit, new Vector3(0f, -ROAD_THICK * 0.5f, 0f), new Vector3(ROAD_SIDE, ROAD_THICK, ROAD_SIDE), ROAD);
        for (int i = 0; i < BLOCK_AT.Length; i++)
            Block(cube, lit, BLOCK_AT[i] + new Vector3(0f, BLOCK_SIZE[i].y * 0.5f, 0f), BLOCK_SIZE[i], WALL);
        MakeSun(unit);
        MakeVolume(tuning, unit);
        MakeCamera(unit);
        fires = new Fires(FireTuning.Load(), Resources.Load<Shader>("Shaders/Flame"), unit, false);
        fx = new CityFx(Resources.Load<Shader>("Shaders/Burst"), fires, SUN_ENERGY, unit, fires.Tuning.light_match_m, 0);
        Debug.Log("settings: graphics preview built");
    }

    // One plain box (SliceLit's Plain mode: the material's colour at SliceSurface's roughness 0.9, as Godot's).
    void Block(Mesh cube, Shader lit, Vector3 centre, Vector3 size, Color colour)
    {
        var go = new GameObject("block");
        go.transform.SetParent(root.transform, false);
        go.transform.position = U(centre);
        go.transform.localScale = size;
        var mat = new Material(lit);
        mat.EnableKeyword("SLICE_PLAIN");
        mat.SetColor("_BaseColor", colour.linear);
        made.Add(mat);
        go.AddComponent<MeshFilter>().sharedMesh = cube;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // The corner's sun, turned as SliceGame turns one (Godot euler (pitch, turn, 0), light along its -z); it is
    // off except while the corner draws.
    void MakeSun(float unit)
    {
        float pitch = SUN_PITCH * Mathf.Deg2Rad, turn = SUN_TURN * Mathf.Deg2Rad;
        var dir = new Vector3(-Mathf.Sin(turn) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(turn) * Mathf.Cos(pitch));
        var go = new GameObject("preview sun");
        go.transform.SetParent(root.transform, false);
        go.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, dir.y, -dir.z));
        sun = go.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Color.white;
        sun.lightUnit = LightUnit.Lux;
        sun.intensity = SUN_ENERGY * Mathf.PI * unit;
        sun.shadows = LightShadows.Soft;
        sunData = go.AddComponent<HDAdditionalLightData>();
        sun.enabled = false;
        ambient = AMBIENT.linear * AMBIENT_ENERGY;
        sunDir = -go.transform.forward;
        sunColour = Color.white.linear * SUN_ENERGY;
    }

    // _build_corner's Environment, as the lab's: a colour background with its own ambient, Godot's Filmic tone curve
    // (the game's tone pass in its Filmic mode, HDRP's own off) and glow. On the Preview layer: no game camera reads
    // it, and the corner's camera reads nothing else.
    void MakeVolume(Tuning tuning, float unit)
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        made.Add(profile);
        var environment = profile.Add<VisualEnvironment>(true);
        environment.skyType.Override((int)SkyType.Gradient);
        environment.skyAmbientMode.Override(SkyAmbientMode.Static);
        var sky = profile.Add<GradientSky>(true);
        sky.top.Override(ambient);
        sky.middle.Override(ambient);
        sky.bottom.Override(ambient);
        sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
        sky.multiplier.Override(unit);
        var exposure = profile.Add<Exposure>(true);
        exposure.mode.Override(ExposureMode.Fixed);
        exposure.fixedExposure.Override(tuning.hdrp_ev);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
        var tone = profile.Add<AgxTonemap>(true);
        tone.filmic.Override(true);
        tone.exposure.Override(GODOT_TONEMAP_EXPOSURE);
        tone.white.Override(GODOT_TONEMAP_WHITE);
        var glow = new Dictionary<string, object> { ["glow_threshold"] = GLOW_THRESHOLD, ["glow"] = GLOW };
        GraphicsView.Glow(profile, glow, tuning);
        var go = new GameObject("preview volume") { layer = LayerMask.NameToLayer(LAYER) };
        go.transform.SetParent(root.transform, false);
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    // The corner's camera, drawing each frame into the card's picture at the screen's own pixel size.
    void MakeCamera(float unit)
    {
        var go = new GameObject("preview camera");
        go.transform.SetParent(root.transform, false);
        go.transform.position = U(CAMERA_AT);
        go.transform.LookAt(U(LOOK_AT));
        cam = go.AddComponent<Camera>();
        cam.fieldOfView = FOV;
        cam.nearClipPlane = NEAR;
        cam.farClipPlane = FAR;
        HDAdditionalCameraData data = go.AddComponent<HDAdditionalCameraData>();
        data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
        data.backgroundColorHDR = VIEW_BACK.linear;
        data.volumeLayerMask = 1 << LayerMask.NameToLayer(LAYER);
        GraphicsView.UseCamera(data, true);
        float scale = Screen.height / UiKit.CANVAS_HEIGHT;
        target = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(VIEW_WIDTH * scale)),
            Mathf.Max(1, Mathf.RoundToInt(VIEW_HEIGHT * scale)), DEPTH_BITS, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        made.Add(target);
        cam.targetTexture = target;
        image.texture = target;
    }

    // _apply: the level in use on the corner's sun and volume (its camera takes it through UseCamera) and on its
    // particles; the fire is lit again so its particle count follows (Godot sets amount_ratio on the live one).
    void Apply()
    {
        level = Opt.GraphicsLevel();
        GraphicsPreset p = GraphicsPreset.Current();
        GraphicsView.Onto(profile, sunData, p);
        fx.bursts.particles = fires.particles = (float)p.counts["particles"];
        if (fire != null) fires.GoOut(fire, 0f, clock);
        fire = fires.Light(FIRE_AT + FAR_AWAY, FIRE_SIZE, FIRE_SEED, clock);
    }

    void Update()
    {
        frames++;
        since += Time.unscaledDeltaTime;
        if (since >= COUNT_SECONDS)
        {
            fps = frames / since;
            frames = 0;
            since = 0f;
        }
        if (Opt.GraphicsLevel() != level) Apply();
        clock += Time.unscaledDeltaTime;
        blastClock += Time.unscaledDeltaTime;
        fx.Tick(clock, Time.unscaledDeltaTime);
        if (blastClock >= BLAST_EVERY)
        {
            blastClock = 0f;
            fx.Core(BLAST_AT + FAR_AWAY, BLAST_HALF, BLAST_RADIUS);
            fx.Fireball(BLAST_AT + FAR_AWAY, BLAST_HALF, BLAST_RADIUS);
        }
        Refresh();
    }

    // The corner's fire and blast, queued for every camera (only the corner's reaches them); the shared clocks they
    // set are put back for the game's own picture and set again for the corner's in Begin.
    void LateUpdate()
    {
        float fireTime = Shader.GetGlobalFloat(FIRE_TIME), burstTime = Shader.GetGlobalFloat(BURST_TIME);
        fx.Draw(clock);
        Shader.SetGlobalFloat(FIRE_TIME, fireTime);
        Shader.SetGlobalFloat(BURST_TIME, burstTime);
    }

    // HDRP calls this before it culls the corner's camera: the scene's suns off and the corner's on, the fire's
    // shared values the corner's. End puts them all back, so the game's own picture is untouched.
    void Begin(ScriptableRenderContext context, Camera drawn)
    {
        if (drawn != cam) return;
        saved = new[] { Shader.GetGlobalVector(AMBIENT_ID), Shader.GetGlobalVector(SUN_DIR),
            Shader.GetGlobalVector(SUN_COLOUR), Shader.GetGlobalVector(FOCUS) };
        savedFire = Shader.GetGlobalFloat(FIRE_TIME);
        savedBurst = Shader.GetGlobalFloat(BURST_TIME);
        dimmed.Clear();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l != sun && l.enabled && l.type == LightType.Directional)
            {
                l.enabled = false;
                dimmed.Add(l);
            }
        sun.enabled = true;
        Shader.SetGlobalVector(AMBIENT_ID, ambient);
        Shader.SetGlobalVector(SUN_DIR, sunDir);
        Shader.SetGlobalVector(SUN_COLOUR, sunColour);
        fires.SetFocus(0f);  // no kaiju in the corner: no smoke is cleared before one
        Shader.SetGlobalFloat(FIRE_TIME, clock);
        Shader.SetGlobalFloat(BURST_TIME, clock);
    }

    void End(ScriptableRenderContext context, Camera drawn)
    {
        if (drawn != cam || saved == null) return;
        sun.enabled = false;
        foreach (Light l in dimmed) if (l != null) l.enabled = true;
        dimmed.Clear();
        Shader.SetGlobalVector(AMBIENT_ID, saved[0]);
        Shader.SetGlobalVector(SUN_DIR, saved[1]);
        Shader.SetGlobalVector(SUN_COLOUR, saved[2]);
        Shader.SetGlobalVector(FOCUS, saved[3]);
        Shader.SetGlobalFloat(FIRE_TIME, savedFire);
        Shader.SetGlobalFloat(BURST_TIME, savedBurst);
        saved = null;
    }

    // Rewrites the level and frame-rate line when its text has changed.
    void Refresh()
    {
        string now = OptionsRows.PreviewText(Opt.GraphicsLevel(), fps);
        if (line.text != now) line.text = now;
        string head = Tr.T("PREVIEW");
        if (title.text != head) title.text = head;
    }

    void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= Begin;
        RenderPipelineManager.endCameraRendering -= End;
        Opt.Previewing = false;
        if (cam != null) cam.targetTexture = null;
        fx?.Dispose();
        foreach (Object o in made) if (o != null) Destroy(o);
    }
}
