using System;

using BlackWall.Core;
using BlackWall.Util;

using Il2CppInterop.Runtime.InteropTypes.Arrays;

using UnityEngine;

namespace BlackWall.Effects
{
    /// <summary>
    /// All sounds are synthesized at runtime (no audio files): a crackling electrical hum while armed, an ominous
    /// glitching swell on arming, a zap when firing, a deep corrupted boom on impact, a power-down and a dry fizzle
    /// when the attack has no target.
    /// </summary>
    internal sealed class BlackWallAudio
    {
        private const int SampleRate = 22050;

        private AudioClip _hum, _arm, _disarm, _zap, _impact, _fizzle;
        private bool _clipsBuilt;

        private AudioSource _humSource;
        private AudioSource _handSource;
        private AudioSource[] _worldSources = Array.Empty<AudioSource>();
        private int _nextWorld;
        private int _generation = -1;

        private float _humVolume;
        private float _humTarget;

        public void Build()
        {
            FxRoot.Ensure();

            if (!_clipsBuilt || !ClipsAlive())
                BuildClips();

            if (_generation == FxRoot.Generation)
                return;

            _generation = FxRoot.Generation;

            _humSource = CreateSource("Hum Audio", loop: true);
            _humSource.clip = _hum;
            _handSource = CreateSource("Hand Audio", loop: false);

            _worldSources = new AudioSource[3];
            for (int i = 0; i < _worldSources.Length; i++)
            {
                _worldSources[i] = CreateSource("Impact Audio", loop: false);
                _worldSources[i].maxDistance = 60f;
                _worldSources[i].minDistance = 2f;
            }
        }

        private bool ClipsAlive() => (object)_hum != null && !_hum.WasCollected && _hum != null;

        private static AudioSource CreateSource(string name, bool loop)
        {
            GameObject go = FxRoot.CreateChild(name);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 1f;
            source.minDistance = 0.5f;
            source.maxDistance = 25f;
            source.dopplerLevel = 0f;
            source.volume = 1f;
            return source;
        }

        public void SetHum(bool on) => _humTarget = on ? 1f : 0f;

        public void Update(float dt, Vector3 handPosition)
        {
            float master = BlackWallSettings.Sounds ? BlackWallSettings.Volume : 0f;

            _humVolume = MoveTowards(_humVolume, _humTarget, dt * 2f);
            _humSource.transform.position = handPosition;
            _handSource.transform.position = handPosition;

            float humVolume = _humVolume * master * 0.35f;
            if (humVolume > 0.001f)
            {
                _humSource.volume = humVolume;
                if (!_humSource.isPlaying)
                    _humSource.Play();
            }
            else if (_humSource.isPlaying)
            {
                _humSource.Stop();
            }
        }

        public void PlayArm() => PlayHand(() => _arm, 0.9f);

        public void PlayDisarm() => PlayHand(() => _disarm, 0.7f);

        public void PlayZap() => PlayHand(() => _zap, 1f);

        public void PlayFizzle() => PlayHand(() => _fizzle, 0.5f);

        public void PlayImpact(Vector3 position)
        {
            if (!BlackWallSettings.Sounds)
                return;

            Build();
            if (_worldSources.Length == 0)
                return;

            AudioSource source = _worldSources[_nextWorld];
            _nextWorld = (_nextWorld + 1) % _worldSources.Length;
            source.transform.position = position;
            source.PlayOneShot(_impact, BlackWallSettings.Volume);
        }

        private void PlayHand(Func<AudioClip> clip, float volume)
        {
            if (!BlackWallSettings.Sounds)
                return;

            Build(); // the first sound of a level can come before the first Update
            if (_handSource == null)
                return;

            _handSource.PlayOneShot(clip(), volume * BlackWallSettings.Volume);
        }

        public void StopAll()
        {
            _humVolume = 0f;
            _humTarget = 0f;

            if (_generation != FxRoot.Generation || _humSource == null)
                return;

            if (_humSource.isPlaying)
                _humSource.Stop();
        }

        // ----------------------------------------------------------------------------------------------------------
        // Synthesis
        // ----------------------------------------------------------------------------------------------------------

        private void BuildClips()
        {
            var rng = new Rng(0xB1AC4A11u);

            _hum = MakeClip("BlackWall Hum", SynthHum(rng));
            _arm = MakeClip("BlackWall Arm", SynthArm(rng));
            _disarm = MakeClip("BlackWall Disarm", SynthDisarm(rng));
            _zap = MakeClip("BlackWall Zap", SynthZap(rng));
            _impact = MakeClip("BlackWall Impact", SynthImpact(rng));
            _fizzle = MakeClip("BlackWall Fizzle", SynthFizzle(rng));

            _clipsBuilt = true;
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData((Il2CppStructArray<float>)data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clip;
        }

        private static float[] Buffer(float seconds) => new float[(int)(seconds * SampleRate)];

        private static float Saturate(float x) => MathF.Tanh(x);

        /// <summary>Exactly 1 s so the 55/110 Hz hum loops seamlessly; crackles are sparse decaying noise bursts.</summary>
        private static float[] SynthHum(Rng rng)
        {
            float[] d = Buffer(1f);
            float crackle = 0f;

            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                float hum = 0.5f * MathF.Sin(2f * MathF.PI * 55f * t) + 0.3f * MathF.Sin(2f * MathF.PI * 110f * t + 0.6f)
                          + 0.12f * MathF.Sin(2f * MathF.PI * 165f * t);

                if (rng.Chance(0.0012f))
                    crackle = rng.Range(0.5f, 1f);
                crackle *= 0.9965f;

                d[i] = 0.6f * Saturate(hum * 1.8f) * 0.5f + crackle * rng.NextSigned() * 0.55f;
            }

            // Fade the crackle component across the loop seam.
            return d;
        }

        /// <summary>Low distorted swell + bit-crushed noise with stutter gating + a falling digital chirp.</summary>
        private static float[] SynthArm(Rng rng)
        {
            float[] d = Buffer(1.5f);
            float held = 0f;
            int holdCounter = 0;
            float phase = 0f;
            float chirpPhase = 0f;

            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                float env = MathF.Min(1f, t / 0.05f) * MathF.Exp(-t * 1.6f);

                float freq = 32f + 40f * MathF.Min(1f, t / 0.6f);
                phase += 2f * MathF.PI * freq / SampleRate;
                float growl = Saturate(MathF.Sin(phase) * 3f + MathF.Sin(phase * 2.01f) * 1.5f);

                // Sample-and-hold noise = bit-crushed static.
                if (--holdCounter <= 0)
                {
                    holdCounter = 6 + rng.Range(0, 10);
                    held = rng.NextSigned();
                }

                bool gate = ((int)(t * 24f) % 3) != 1 || t > 0.9f;
                float stat = gate ? held * 0.45f * MathF.Exp(-t * 2.5f) : 0f;

                float chirp = 0f;
                if (t > 0.05f && t < 0.45f)
                {
                    float ct = (t - 0.05f) / 0.4f;
                    chirpPhase += 2f * MathF.PI * (1800f - 1500f * ct) / SampleRate;
                    chirp = (MathF.Sin(chirpPhase) > 0f ? 0.18f : -0.18f) * (1f - ct);
                }

                d[i] = Saturate((growl * 0.6f + stat + chirp) * env * 1.4f) * 0.9f;
            }

            return d;
        }

        private static float[] SynthDisarm(Rng rng)
        {
            float[] d = Buffer(0.6f);
            float phase = 0f;

            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                float k = t / 0.6f;
                phase += 2f * MathF.PI * (420f * (1f - k) * (1f - k) + 50f) / SampleRate;
                float env = (1f - k) * MathF.Min(1f, t / 0.01f);
                d[i] = (Saturate(MathF.Sin(phase) * 2f) * 0.5f + rng.NextSigned() * 0.12f * (1f - k)) * env;
            }

            return d;
        }

        /// <summary>Sharp electric crack: noise burst + a fast falling square sweep, with a high-passed sizzle.</summary>
        private static float[] SynthZap(Rng rng)
        {
            float[] d = Buffer(0.5f);
            float phase = 0f;
            float prev = 0f;

            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                float n = rng.NextSigned();
                float hp = n - prev; // crude high-pass for sizzle
                prev = n;

                phase += 2f * MathF.PI * (2600f * MathF.Exp(-t * 9f) + 120f) / SampleRate;
                float square = MathF.Sin(phase) > 0f ? 1f : -1f;

                float env = MathF.Min(1f, t / 0.002f);
                d[i] = Saturate((hp * 0.7f * MathF.Exp(-t * 10f) + square * 0.35f * MathF.Exp(-t * 7f) + n * 0.3f * MathF.Exp(-t * 25f)) * env * 1.6f) * 0.85f;
            }

            return d;
        }

        /// <summary>Deep distorted boom with a low-passed blast and a stuttering corrupted tail.</summary>
        private static float[] SynthImpact(Rng rng)
        {
            float[] d = Buffer(1.8f);
            float phase = 0f;
            float lp = 0f;
            float held = 0f;
            int holdCounter = 0;

            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;

                phase += 2f * MathF.PI * (28f + 40f * MathF.Exp(-t * 6f)) / SampleRate;
                float boom = Saturate(MathF.Sin(phase) * 4f) * MathF.Exp(-t * 2.2f);

                float n = rng.NextSigned();
                lp += (n - lp) * 0.08f;
                float blast = lp * 2.2f * MathF.Exp(-t * 5f);

                if (--holdCounter <= 0)
                {
                    holdCounter = 4 + rng.Range(0, 20);
                    held = rng.NextSigned();
                }

                // 30 ms stutter slices between 0.15 s and 0.9 s.
                float glitch = 0f;
                if (t > 0.15f && t < 0.9f && ((int)(t / 0.03f) % 2 == 0))
                    glitch = held * 0.35f * (1f - (t - 0.15f) / 0.75f);

                float env = MathF.Min(1f, t / 0.003f);
                d[i] = Saturate((boom * 0.9f + blast + glitch) * env * 1.3f) * 0.95f;
            }

            return d;
        }

        private static float[] SynthFizzle(Rng rng)
        {
            float[] d = Buffer(0.18f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / SampleRate;
                d[i] = rng.NextSigned() * 0.35f * MathF.Exp(-t * 28f) * (((int)(t * 120f) % 2 == 0) ? 1f : 0.3f);
            }

            return d;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta)
                return target;

            return current + MathF.Sign(target - current) * maxDelta;
        }
    }
}
