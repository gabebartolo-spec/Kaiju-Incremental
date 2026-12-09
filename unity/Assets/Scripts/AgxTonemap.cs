using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// The game's tonemapper, after HDRP's bloom and with its own tonemapping off: Godot's AgX, or its Filmic.
[Serializable, VolumeComponentMenu("Slice/AgX")]
public sealed class AgxTonemap : CustomPostProcessVolumeComponent, IPostProcessComponent
{
    public FloatParameter exposure = new FloatParameter(1f);
    public FloatParameter contrast = new FloatParameter(1f);
    public FloatParameter white = new FloatParameter(1f);
    public FloatParameter saturation = new FloatParameter(1f);
    public FloatParameter postContrast = new FloatParameter(1f);
    // Godot's Filmic curve in place of AgX (the settings preview's environment, scenes/graphics_preview.gd).
    public BoolParameter filmic = new BoolParameter(false);
    Material material;

    public bool IsActive() => material != null;
    public override CustomPostProcessInjectionPoint injectionPoint => CustomPostProcessInjectionPoint.AfterPostProcess;

    public override void Setup()
    {
        material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Shaders/Agx"));
    }

    public override void Render(CommandBuffer cmd, HDCamera camera, RTHandle source, RTHandle destination)
    {
        material.SetFloat("_AgxExposure", exposure.value);
        material.SetFloat("_AgxContrast", contrast.value);
        material.SetFloat("_AgxWhite", white.value);
        material.SetFloat("_AgxSaturation", saturation.value);
        material.SetFloat("_AgxPostContrast", postContrast.value);
        material.SetFloat("_AgxFilmic", filmic.value ? 1f : 0f);
        material.SetTexture("_Source", source);
        HDUtils.DrawFullScreen(cmd, material, destination);
    }

    public override void Cleanup() => CoreUtils.Destroy(material);
}
