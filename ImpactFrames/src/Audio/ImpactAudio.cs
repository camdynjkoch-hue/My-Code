using System;
using System.Collections.Generic;
using System.IO;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

using ImpactFrames.Detection;
using ImpactFrames.Settings;

using MelonLoader.Utils;

using UnityEngine;

using Object = UnityEngine.Object;

namespace ImpactFrames.Audio
{
    /// <summary>
    /// Loads impact sounds from UserData/ImpactFrames/Sounds (WAV), turns them into Unity AudioClips and plays
    /// them as non-spatial one-shots in sync with the first impact frame. Missing or broken files fall back
    /// to the built-in synthesized sounds, so there is always something to hear.
    /// </summary>
    public static class ImpactAudio
    {
        private enum SoundSet
        {
            Punch,
            Shotgun,
            Impact,
        }

        private sealed class Sound
        {
            public PcmData Pcm;
            public AudioClip Clip;
            public Action<Il2CppStructArray<float>> Reader; // kept alive for the native callback
            public int ReadOffset;
            public bool Failed;
        }

        private const int SourceCount = 4;

        private static readonly Dictionary<SoundSet, List<Sound>> _sounds = new Dictionary<SoundSet, List<Sound>>();
        private static readonly System.Random _random = new System.Random();

        private static GameObject _sourceObject;
        private static readonly AudioSource[] _sources = new AudioSource[SourceCount];
        private static int _nextSource;
        private static bool _clipsDisabled;

        public static string SoundsDirectory => Path.Combine(MelonEnvironment.UserDataDirectory, "ImpactFrames", "Sounds");

        /// <summary>Creates the sounds folder (with the default WAVs) and decodes the configured files. No Unity calls.</summary>
        public static void Initialize()
        {
            try
            {
                Directory.CreateDirectory(SoundsDirectory);
                WriteDefault("punch.wav", ImpactSoundSynth.Punch);
                WriteDefault("shotgun.wav", ImpactSoundSynth.Shotgun);
                WriteDefault("impact.wav", ImpactSoundSynth.Impact);
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Could not prepare {SoundsDirectory}: {e.Message}");
            }

            LoadAll();
        }

        /// <summary>Re-reads the sound files (BoneMenu → Sound → Reload Sound Files).</summary>
        public static void Reload()
        {
            DestroyClips();
            LoadAll();
            ImpactLog.Msg("Impact sounds reloaded.");
        }

        public static void Play(ImpactKind kind, float power)
        {
            if (!ImpactSettings.SoundEnabled)
                return;

            float volume = ImpactSettings.SoundVolume * (0.78f + 0.22f * power);
            if (volume <= 0f)
                return;

            var sound = Pick(SetFor(kind));
            if (sound == null)
                return;

            try
            {
                var clip = GetClip(sound);
                if (clip == null)
                    return;

                var source = NextSource();
                if (source == null)
                    return;

                source.Stop();
                source.clip = clip;
                source.volume = volume;
                source.pitch = 1f - 0.04f * power; // heavier hits sit a touch lower
                source.Play();
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Impact sound playback failed: {e.Message}");
            }
        }

        /// <summary>Builds every clip ahead of time so the first impact plays without a hitch.</summary>
        public static void Warmup()
        {
            foreach (var list in _sounds.Values)
            {
                foreach (var sound in list)
                {
                    try
                    {
                        GetClip(sound);
                    }
                    catch (Exception e)
                    {
                        ImpactLog.Debug($"Sound warmup failed: {e.Message}");
                    }
                }
            }

            try
            {
                NextSource();
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"Audio source warmup failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ loading

        private static void LoadAll()
        {
            _sounds.Clear();
            Load(SoundSet.Punch, ImpactSettings.PunchSound, ImpactSoundSynth.Punch, "punch");
            Load(SoundSet.Shotgun, ImpactSettings.ShotgunSound, ImpactSoundSynth.Shotgun, "shotgun");
            Load(SoundSet.Impact, ImpactSettings.ImpactSound, ImpactSoundSynth.Impact, "impact");
        }

        private static void Load(SoundSet set, string setting, Func<float[]> fallback, string fallbackName)
        {
            var list = new List<Sound>();

            foreach (string path in ResolvePaths(setting))
            {
                try
                {
                    var pcm = WavCodec.Read(path);
                    list.Add(new Sound { Pcm = pcm });
                    ImpactLog.Debug($"Loaded {set} sound {Path.GetFileName(path)} ({pcm.Frames / (float)pcm.SampleRate:0.00}s, {pcm.Channels}ch, {pcm.SampleRate}Hz)");
                }
                catch (Exception e)
                {
                    ImpactLog.Warning($"Could not load {set} sound '{path}': {e.Message}");
                }
            }

            if (list.Count == 0 && !string.IsNullOrWhiteSpace(setting))
            {
                ImpactLog.Msg($"Using the built-in {fallbackName} sound.");
                list.Add(new Sound
                {
                    Pcm = new PcmData { Samples = fallback(), Channels = 1, SampleRate = ImpactSoundSynth.SampleRate, Name = fallbackName },
                });
            }

            _sounds[set] = list;
        }

        /// <summary>Entries are separated by ';'. Each is a WAV file or a folder of WAVs, relative to the sounds folder or absolute.</summary>
        private static IEnumerable<string> ResolvePaths(string setting)
        {
            if (string.IsNullOrWhiteSpace(setting))
                yield break;

            foreach (string raw in setting.Split(';'))
            {
                string entry = raw.Trim().Trim('"');
                if (entry.Length == 0)
                    continue;

                string path = Path.IsPathRooted(entry) ? entry : Path.Combine(SoundsDirectory, entry);

                if (Directory.Exists(path))
                {
                    string[] files = Directory.GetFiles(path, "*.wav");
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    foreach (string file in files)
                        yield return file;
                }
                else if (File.Exists(path))
                {
                    yield return path;
                }
                else
                {
                    ImpactLog.Warning($"Sound file not found: {path}");
                }
            }
        }

        private static void WriteDefault(string fileName, Func<float[]> synth)
        {
            string path = Path.Combine(SoundsDirectory, fileName);
            if (File.Exists(path))
                return;

            WavCodec.Write(path, synth(), 1, ImpactSoundSynth.SampleRate);
            ImpactLog.Msg($"Wrote default sound {path}");
        }

        // ------------------------------------------------------------------ playback

        private static SoundSet SetFor(ImpactKind kind)
        {
            switch (kind)
            {
                case ImpactKind.Punch:
                case ImpactKind.Test:
                    return SoundSet.Punch;
                case ImpactKind.Shotgun:
                    return SoundSet.Shotgun;
                default:
                    return SoundSet.Impact;
            }
        }

        private static Sound Pick(SoundSet set)
        {
            if (!_sounds.TryGetValue(set, out var list) || list.Count == 0)
                return null;

            int start = list.Count == 1 ? 0 : _random.Next(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var sound = list[(start + i) % list.Count];
                if (!sound.Failed)
                    return sound;
            }

            return null;
        }

        private static AudioClip GetClip(Sound sound)
        {
            if (_clipsDisabled || sound.Failed)
                return null;

            if (sound.Clip != null && !sound.Clip.WasCollected && sound.Clip)
                return sound.Clip;

            var pcm = sound.Pcm;

            try
            {
                sound.ReadOffset = 0;
                sound.Reader = buffer =>
                {
                    float[] samples = sound.Pcm.Samples;
                    int length = buffer.Length;
                    int offset = sound.ReadOffset;

                    for (int i = 0; i < length; i++, offset++)
                        buffer[i] = offset < samples.Length ? samples[offset] : 0f;

                    sound.ReadOffset = offset;
                };

                // stream: false - Unity pulls every sample through the reader once, on this thread, during Create.
                var clip = AudioClip.Create($"ImpactFrames_{pcm.Name}", pcm.Frames, pcm.Channels, pcm.SampleRate, false, sound.Reader);

                if (clip == null)
                {
                    sound.Failed = true;
                    return null;
                }

                clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
                sound.Clip = clip;
                return clip;
            }
            catch (Exception e)
            {
                sound.Failed = true;
                ImpactLog.Warning($"Could not create an AudioClip for '{pcm.Name}': {e.Message}");

                if (e is MissingMethodException || e is TypeLoadException || e is EntryPointNotFoundException)
                {
                    _clipsDisabled = true;
                    ImpactLog.Error("This game version does not support creating audio clips from mods; impact sounds are disabled.");
                }

                return null;
            }
        }

        private static AudioSource NextSource()
        {
            if (_sourceObject == null || _sourceObject.WasCollected || !_sourceObject)
            {
                _sourceObject = new GameObject("ImpactFrames Audio");
                Object.DontDestroyOnLoad(_sourceObject);
                _sourceObject.hideFlags = HideFlags.DontUnloadUnusedAsset;

                for (int i = 0; i < SourceCount; i++)
                {
                    var source = _sourceObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.loop = false;
                    source.spatialBlend = 0f;
                    source.dopplerLevel = 0f;
                    source.bypassReverbZones = true;
                    source.reverbZoneMix = 0f;
                    _sources[i] = source;
                }

                _nextSource = 0;
            }

            var next = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % SourceCount;
            return next;
        }

        private static void DestroyClips()
        {
            foreach (var source in _sources)
            {
                if (source != null && !source.WasCollected && source)
                    source.Stop();
            }

            foreach (var list in _sounds.Values)
            {
                foreach (var sound in list)
                {
                    if (sound.Clip != null && !sound.Clip.WasCollected && sound.Clip)
                        Object.Destroy(sound.Clip);

                    sound.Clip = null;
                }
            }
        }
    }
}
