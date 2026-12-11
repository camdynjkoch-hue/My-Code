using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using UnityEngine;
using UnityEngine.Rendering;

[assembly: AssemblyVersion("0.0.0.0")]
[assembly: ReferenceAssembly]

namespace UnityEngine.Rendering.Universal
{
    public sealed class ColorAdjustments : VolumeComponent
    {
        public ColorAdjustments(IntPtr pointer) : base(pointer) { }

        public FloatParameter postExposure { get => throw null; set => throw null; }
        public ClampedFloatParameter contrast { get => throw null; set => throw null; }
        public ColorParameter colorFilter { get => throw null; set => throw null; }
        public ClampedFloatParameter saturation { get => throw null; set => throw null; }
    }

    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public UniversalAdditionalCameraData(IntPtr pointer) : base(pointer) { }

        public bool renderPostProcessing { get => throw null; set => throw null; }
        public LayerMask volumeLayerMask { get => throw null; set => throw null; }
    }
}
