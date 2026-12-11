using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

[assembly: AssemblyVersion("0.0.0.0")]
[assembly: ReferenceAssembly]

namespace UnityEngine
{
    public sealed class AudioClip : Object
    {
        public AudioClip(IntPtr pointer) : base(pointer) { }

        public float length => throw null;
        public int samples => throw null;
        public int channels => throw null;
        public int frequency => throw null;

        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream, PCMReaderCallback pcmreadercallback) => throw null;

        public sealed class PCMReaderCallback : Il2CppSystem.MulticastDelegate
        {
            public PCMReaderCallback(IntPtr pointer) : base(pointer) { }

            public static implicit operator PCMReaderCallback(Action<Il2CppStructArray<float>> function) => throw null;
        }
    }

    public class AudioBehaviour : Behaviour
    {
        public AudioBehaviour(IntPtr pointer) : base(pointer) { }
    }

    public sealed class AudioSource : AudioBehaviour
    {
        public AudioSource(IntPtr pointer) : base(pointer) { }

        public AudioClip clip { get => throw null; set => throw null; }
        public float volume { get => throw null; set => throw null; }
        public float pitch { get => throw null; set => throw null; }
        public float spatialBlend { get => throw null; set => throw null; }
        public float dopplerLevel { get => throw null; set => throw null; }
        public float reverbZoneMix { get => throw null; set => throw null; }
        public bool playOnAwake { get => throw null; set => throw null; }
        public bool loop { get => throw null; set => throw null; }
        public bool bypassReverbZones { get => throw null; set => throw null; }
        public bool isPlaying => throw null;

        public void Play() => throw null;
        public void Stop() => throw null;
    }
}
