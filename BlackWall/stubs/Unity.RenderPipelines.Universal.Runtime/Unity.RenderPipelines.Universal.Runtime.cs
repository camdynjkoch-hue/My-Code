// Signature-only stand-ins for the Il2CppInterop-generated Unity.RenderPipelines.Universal.Runtime.dll. Never shipped, never executed.
using System;

using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public enum CameraRenderType { Base = 0, Overlay = 1 }

    public sealed class UniversalAdditionalCameraData : MonoBehaviour
    {
        public UniversalAdditionalCameraData(IntPtr pointer) : base(pointer) { }

        public bool renderPostProcessing { get => throw null; set => throw null; }
        public LayerMask volumeLayerMask { get => throw null; set => throw null; }
        public CameraRenderType renderType { get => throw null; set => throw null; }
    }

    // Post-processing overrides. Their parameters are public fields in URP, exposed as properties by Il2CppInterop.
    public sealed class Vignette : VolumeComponent
    {
        public Vignette(IntPtr pointer) : base(pointer) { }

        public ColorParameter color { get => throw null; set => throw null; }
        public ClampedFloatParameter intensity { get => throw null; set => throw null; }
        public ClampedFloatParameter smoothness { get => throw null; set => throw null; }
    }

    public sealed class ChromaticAberration : VolumeComponent
    {
        public ChromaticAberration(IntPtr pointer) : base(pointer) { }

        public ClampedFloatParameter intensity { get => throw null; set => throw null; }
    }

    public sealed class LensDistortion : VolumeComponent
    {
        public LensDistortion(IntPtr pointer) : base(pointer) { }

        public ClampedFloatParameter intensity { get => throw null; set => throw null; }
    }

    public sealed class ColorAdjustments : VolumeComponent
    {
        public ColorAdjustments(IntPtr pointer) : base(pointer) { }

        public FloatParameter postExposure { get => throw null; set => throw null; }
        public ClampedFloatParameter contrast { get => throw null; set => throw null; }
        public ColorParameter colorFilter { get => throw null; set => throw null; }
        public ClampedFloatParameter saturation { get => throw null; set => throw null; }
    }
}
