// Signature-only stand-ins for the Il2CppInterop-generated Unity.RenderPipelines.Core.Runtime.dll. Never shipped, never executed.
using System;

using UnityEngine;

namespace UnityEngine.Rendering
{
    public class VolumeComponent : ScriptableObject
    {
        public VolumeComponent(IntPtr pointer) : base(pointer) { }

        // A public field in C#; Il2CppInterop exposes fields as properties.
        public bool active { get => throw null; set => throw null; }
    }

    public class VolumeProfile : ScriptableObject
    {
        public VolumeProfile(IntPtr pointer) : base(pointer) { }

        public Il2CppSystem.Collections.Generic.List<VolumeComponent> components { get => throw null; set => throw null; }
        public bool isDirty { get => throw null; set => throw null; }
    }

    public class Volume : MonoBehaviour
    {
        public Volume(IntPtr pointer) : base(pointer) { }

        public bool isGlobal { get => throw null; set => throw null; }
        public float priority { get => throw null; set => throw null; }
        public float weight { get => throw null; set => throw null; }
        public VolumeProfile sharedProfile { get => throw null; set => throw null; }
    }

    public abstract class VolumeParameter : Il2CppSystem.Object
    {
        public VolumeParameter(IntPtr pointer) : base(pointer) { }

        public virtual bool overrideState { get => throw null; set => throw null; }
    }

    public class VolumeParameter<T> : VolumeParameter
    {
        public VolumeParameter(IntPtr pointer) : base(pointer) { }

        public virtual T value { get => throw null; set => throw null; }
    }

    public class FloatParameter : VolumeParameter<float>
    {
        public FloatParameter(IntPtr pointer) : base(pointer) { }
    }

    public class ClampedFloatParameter : FloatParameter
    {
        public ClampedFloatParameter(IntPtr pointer) : base(pointer) { }
    }

    public class ColorParameter : VolumeParameter<Color>
    {
        public ColorParameter(IntPtr pointer) : base(pointer) { }
    }
}
