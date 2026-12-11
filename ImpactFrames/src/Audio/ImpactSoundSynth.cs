using System;

namespace ImpactFrames.Audio
{
    /// <summary>
    /// Procedurally synthesizes the default impact sounds, so the mod has original, license-free audio out of
    /// the box. On first launch they are written to UserData/ImpactFrames/Sounds as WAV files that can be
    /// replaced with any other WAV.
    ///
    /// Each sound layers a sharp transient, a pitch-dropping body thump, a band-limited "crack", a sub boom
    /// and a faint metallic "shing" (the stylized anime impact-frame accent), then soft-clips and adds a
    /// short room tail.
    /// </summary>
    public static class ImpactSoundSynth
    {
        public const int SampleRate = 48000;

        public static float[] Punch() => Render(0.8f, seed: 0x5EED01, new Layered
        {
            ClickGain = 0.55f, ClickDecay = 0.0035f, ClickHighpass = 2500f,
            ThumpGain = 1.0f, ThumpStart = 150f, ThumpEnd = 46f, ThumpSweep = 0.032f, ThumpDecay = 0.15f,
            CrackGain = 0.5f, CrackLow = 700f, CrackHigh = 4200f, CrackDecay = 0.028f,
            SubGain = 0.45f, SubFreq = 40f, SubDecay = 0.30f,
            ShingGain = 0.075f, ShingBase = 1760f, ShingDecay = 0.24f,
            Drive = 1.7f, ReverbMix = 0.12f, ReverbSize = 1.0f,
        });

        public static float[] Shotgun() => Render(1.2f, seed: 0x5EED02, new Layered
        {
            ClickGain = 0.85f, ClickDecay = 0.004f, ClickHighpass = 1800f,
            ThumpGain = 1.0f, ThumpStart = 120f, ThumpEnd = 32f, ThumpSweep = 0.05f, ThumpDecay = 0.30f,
            CrackGain = 0.95f, CrackLow = 250f, CrackHigh = 6500f, CrackDecay = 0.075f,
            BlastGain = 0.8f, BlastLowpass = 1300f, BlastDecay = 0.2f,
            SubGain = 0.6f, SubFreq = 34f, SubDecay = 0.45f,
            ShingGain = 0.06f, ShingBase = 1480f, ShingDecay = 0.32f,
            Drive = 2.3f, ReverbMix = 0.22f, ReverbSize = 1.45f,
        });

        public static float[] Impact() => Render(1.0f, seed: 0x5EED03, new Layered
        {
            ClickGain = 0.6f, ClickDecay = 0.003f, ClickHighpass = 3000f,
            ThumpGain = 1.0f, ThumpStart = 175f, ThumpEnd = 40f, ThumpSweep = 0.04f, ThumpDecay = 0.2f,
            CrackGain = 0.6f, CrackLow = 900f, CrackHigh = 5500f, CrackDecay = 0.04f,
            SubGain = 0.5f, SubFreq = 37f, SubDecay = 0.38f,
            ShingGain = 0.11f, ShingBase = 1975f, ShingDecay = 0.36f,
            Drive = 1.9f, ReverbMix = 0.17f, ReverbSize = 1.2f,
        });

        private sealed class Layered
        {
            public float ClickGain, ClickDecay, ClickHighpass;
            public float ThumpGain, ThumpStart, ThumpEnd, ThumpSweep, ThumpDecay;
            public float CrackGain, CrackLow, CrackHigh, CrackDecay;
            public float BlastGain, BlastLowpass = 1000f, BlastDecay = 0.1f;
            public float SubGain, SubFreq, SubDecay;
            public float ShingGain, ShingBase, ShingDecay;
            public float Drive, ReverbMix, ReverbSize;
        }

        private static float[] Render(float seconds, uint seed, Layered r)
        {
            int n = (int)(seconds * SampleRate);
            var output = new float[n];
            var rng = new XorShift(seed);
            float dt = 1f / SampleRate;

            var clickHp = new OnePole(r.ClickHighpass, SampleRate);
            var crackHp = new OnePole(r.CrackLow, SampleRate);
            var crackLp = new OnePole(r.CrackHigh, SampleRate);
            var blastLp = new OnePole(r.BlastLowpass, SampleRate);
            var blastLp2 = new OnePole(r.BlastLowpass, SampleRate);

            double thumpPhase = 0;
            double subPhase = 0;

            // Inharmonic partials for the metallic accent.
            float[] shingRatios = { 1f, 1.498f, 2.013f, 2.76f, 3.41f };
            float[] shingGains = { 1f, 0.7f, 0.5f, 0.35f, 0.22f };
            var shingPhase = new double[shingRatios.Length];

            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float noise = rng.NextFloat();

                // Transient click: very short high-passed noise burst.
                float click = clickHp.HighPass(noise) * MathF.Exp(-t / r.ClickDecay) * r.ClickGain;

                // Body thump: sine whose pitch falls quickly, like a heavy hit on a body.
                float freq = r.ThumpEnd + (r.ThumpStart - r.ThumpEnd) * MathF.Exp(-t / r.ThumpSweep);
                thumpPhase += 2 * Math.PI * freq * dt;
                float thumpEnv = Attack(t, 0.0015f) * MathF.Exp(-t / r.ThumpDecay);
                float thump = (float)Math.Sin(thumpPhase) * thumpEnv * r.ThumpGain;

                // Crack: band-limited noise.
                float band = crackLp.LowPass(crackHp.HighPass(noise));
                float crack = band * MathF.Exp(-t / r.CrackDecay) * r.CrackGain * 2.2f;

                // Blast body (shotgun): dark noise with a longer decay.
                float blast = 0f;
                if (r.BlastGain > 0f)
                    blast = blastLp2.LowPass(blastLp.LowPass(noise)) * MathF.Exp(-t / r.BlastDecay) * r.BlastGain * 3f;

                // Sub boom.
                subPhase += 2 * Math.PI * r.SubFreq * dt;
                float sub = (float)Math.Sin(subPhase) * Attack(t, 0.008f) * MathF.Exp(-t / r.SubDecay) * r.SubGain;

                // Stylized "shing": starts a hair after the hit and rings out.
                float shing = 0f;
                if (t > 0.006f)
                {
                    float st = t - 0.006f;
                    float env = Attack(st, 0.004f) * MathF.Exp(-st / r.ShingDecay);
                    float vibrato = 1f + 0.003f * MathF.Sin(2f * MathF.PI * 6.5f * st);
                    for (int k = 0; k < shingRatios.Length; k++)
                    {
                        shingPhase[k] += 2 * Math.PI * r.ShingBase * shingRatios[k] * vibrato * dt;
                        shing += (float)Math.Sin(shingPhase[k]) * shingGains[k] * MathF.Exp(-st * k * 1.5f);
                    }

                    shing *= env * r.ShingGain;
                }

                output[i] = click + thump + crack + blast + sub + shing;
            }

            // Saturate for weight.
            float norm = MathF.Tanh(r.Drive);
            for (int i = 0; i < n; i++)
                output[i] = MathF.Tanh(output[i] * r.Drive) / norm;

            AddRoom(output, r.ReverbMix, r.ReverbSize);
            Finish(output);
            return output;
        }

        /// <summary>Small Schroeder-style room (parallel combs into series all-passes).</summary>
        private static void AddRoom(float[] signal, float mix, float size)
        {
            if (mix <= 0f)
                return;

            int[] combDelays = { 1116, 1188, 1277, 1356 };
            int[] allpassDelays = { 556, 441 };
            var wet = new float[signal.Length];

            foreach (int baseDelay in combDelays)
            {
                int delay = (int)(baseDelay * size * SampleRate / 44100f);
                var buffer = new float[delay];
                int index = 0;
                float feedback = 0.72f;
                float damp = 0.35f;
                float filter = 0f;

                for (int i = 0; i < signal.Length; i++)
                {
                    float y = buffer[index];
                    filter = y * (1f - damp) + filter * damp;
                    buffer[index] = signal[i] + filter * feedback;
                    index = (index + 1) % delay;
                    wet[i] += y * 0.25f;
                }
            }

            foreach (int baseDelay in allpassDelays)
            {
                int delay = (int)(baseDelay * size * SampleRate / 44100f);
                var buffer = new float[delay];
                int index = 0;

                for (int i = 0; i < wet.Length; i++)
                {
                    float buffered = buffer[index];
                    float input = wet[i];
                    wet[i] = buffered - input;
                    buffer[index] = input + buffered * 0.5f;
                    index = (index + 1) % delay;
                }
            }

            for (int i = 0; i < signal.Length; i++)
                signal[i] = signal[i] * (1f - mix * 0.5f) + wet[i] * mix;
        }

        /// <summary>Removes DC, normalizes to -0.4 dBFS and fades the tail to silence.</summary>
        private static void Finish(float[] signal)
        {
            // DC blocker
            float prevIn = 0f, prevOut = 0f;
            for (int i = 0; i < signal.Length; i++)
            {
                float x = signal[i];
                float y = x - prevIn + 0.995f * prevOut;
                prevIn = x;
                prevOut = y;
                signal[i] = y;
            }

            float peak = 0f;
            foreach (float s in signal)
                peak = Math.Max(peak, Math.Abs(s));

            float gain = peak > 0f ? 0.955f / peak : 1f;
            int fade = Math.Min(signal.Length, SampleRate / 20);

            for (int i = 0; i < signal.Length; i++)
            {
                float s = signal[i] * gain;
                int fromEnd = signal.Length - 1 - i;
                if (fromEnd < fade)
                    s *= fromEnd / (float)fade;

                signal[i] = s;
            }
        }

        private static float Attack(float t, float time) => t >= time ? 1f : t / time;

        private struct OnePole
        {
            private readonly float _a;
            private float _low;

            public OnePole(float cutoff, int sampleRate)
            {
                _a = 1f - MathF.Exp(-2f * MathF.PI * cutoff / sampleRate);
                _low = 0f;
            }

            public float LowPass(float x)
            {
                _low += _a * (x - _low);
                return _low;
            }

            public float HighPass(float x) => x - LowPass(x);
        }

        private struct XorShift
        {
            private uint _state;

            public XorShift(uint seed) => _state = seed == 0 ? 1u : seed;

            public float NextFloat()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return (_state / (float)uint.MaxValue) * 2f - 1f;
            }
        }
    }
}
