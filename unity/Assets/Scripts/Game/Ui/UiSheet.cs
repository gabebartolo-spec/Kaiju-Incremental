// The UI sheet (director 2026-12-09, "Match Godot"): Godot mixes its 2D canvas over the picture in display (sRGB)
// units; Unity's overlay canvas mixes in linear light, where the same see-through plate comes out lighter. So the
// whole UI is drawn onto its own clear sheet in display units (Shaders/UiSheet on every graphic), and the sheet
// is laid over the finished frame in display units (Shaders/UiSheetOver), once a frame, after the cameras.
// HDRP would draw the overlay canvases itself onto the screen; each frame it is told not to, and neither is the
// engine. A camera that draws nothing keeps HDRP rendering on screens that have no camera of their own.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.RendererUtils;

public static class UiSheet
{
    const int STENCIL_BITS = 24;
    const float CAMERA_DEPTH = 100f;
    const int TRIANGLE = 3;
    static readonly int FRAME = Shader.PropertyToID("_UiFrame");
    static readonly int SHEET = Shader.PropertyToID("_UiSheet");
    static readonly int FLIP = Shader.PropertyToID("_UiFlip");

    static Camera cam;
    static Material over;

    // True once the sheet draws the UI; false with no graphics device or a missing shader (the stock canvas).
    public static bool On => cam != null;

    // Call before the first canvas is built. Twice is the same as once.
    public static void Ensure()
    {
        if (cam != null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        Shader draw = Resources.Load<Shader>("Shaders/UiSheet");
        Shader lay = Resources.Load<Shader>("Shaders/UiSheetOver");
        if (draw == null || lay == null)
        {
            Debug.LogWarning("ui: no Shaders/UiSheet or UiSheetOver; the UI mixes in linear light");
            return;
        }
        // Every graphic without a material of its own (and every mask's copy of it) shares this one.
        Canvas.GetDefaultCanvasMaterial().shader = draw;
        over = new Material(lay) { hideFlags = HideFlags.HideAndDontSave };
        GameObject go = new GameObject("UiSheet");
        Object.DontDestroyOnLoad(go);
        cam = go.AddComponent<Camera>();
        cam.depth = CAMERA_DEPTH;
        cam.cullingMask = 0;
        cam.clearFlags = CameraClearFlags.Nothing;
        go.AddComponent<HDAdditionalCameraData>().customRender += (context, hd) => { };
        RenderPipelineManager.beginContextRendering += Begin;
        RenderPipelineManager.endContextRendering += End;
        Debug.Log("ui: sheet on, the UI mixes in display units");
    }

    // A screen-overlay canvas on `go`, drawn through the sheet: it sends its vertex colours as written (display
    // units) for Shaders/UiSheet.
    public static Canvas Overlay(GameObject go, int order)
    {
        Ensure();
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        if (On) canvas.vertexColorAlwaysGammaSpace = true;
        return canvas;
    }

    static void Begin(ScriptableRenderContext context, List<Camera> cameras)
    {
        SupportedRenderingFeatures.active.rendersUIOverlay = false;
    }

    static void End(ScriptableRenderContext context, List<Camera> cameras)
    {
        // Back on, so the engine does not draw the canvases itself after this.
        SupportedRenderingFeatures.active.rendersUIOverlay = true;
        if (cam == null) return;
        context.SetupCameraProperties(cam);
        int w = Screen.width, h = Screen.height;
        CommandBuffer cmd = CommandBufferPool.Get("UiSheet");
        cmd.GetTemporaryRT(FRAME, w, h, 0, FilterMode.Point, GraphicsFormat.R8G8B8A8_SRGB);
        cmd.GetTemporaryRT(SHEET, w, h, STENCIL_BITS, FilterMode.Point, GraphicsFormat.R8G8B8A8_UNorm);
        cmd.Blit(BuiltinRenderTextureType.CameraTarget, FRAME);
        cmd.SetRenderTarget(SHEET);
        cmd.ClearRenderTarget(true, true, Color.clear);
        RendererList ui = context.CreateUIOverlayRendererList(cam, UISubset.All);
        cmd.DrawRendererList(ui);
        cmd.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        cmd.SetGlobalFloat(FLIP, SystemInfo.graphicsUVStartsAtTop ? 1f : 0f);
        cmd.DrawProcedural(Matrix4x4.identity, over, 0, MeshTopology.Triangles, TRIANGLE);
        cmd.ReleaseTemporaryRT(FRAME);
        cmd.ReleaseTemporaryRT(SHEET);
        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
        context.Submit();
    }
}
