// Signature-only stand-ins for the Il2CppInterop-generated UnityEngine.AudioModule.dll. Never shipped, never executed.
using System;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace UnityEngine
{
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
        public bool loop { get => throw null; set => throw null; }
        public bool playOnAwake { get => throw null; set => throw null; }
        public float spatialBlend { get => throw null; set => throw null; }
        public float minDistance { get => throw null; set => throw null; }
        public float maxDistance { get => throw null; set => throw null; }
        public float dopplerLevel { get => throw null; set => throw null; }
        public bool isPlaying => throw null;

        public void Play() => throw null;
        public void Stop() => throw null;
        public void PlayOneShot(AudioClip clip, float volumeScale) => throw null;
    }

    public sealed class AudioClip : Object
    {
        public AudioClip(IntPtr pointer) : base(pointer) { }

        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) => throw null;
        public bool SetData(Il2CppStructArray<float> data, int offsetSamples) => throw null;
    }
}
