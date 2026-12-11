using System;
using System.IO;
using System.Text;

namespace ImpactFrames.Audio
{
    /// <summary>Decoded audio: interleaved float samples in [-1, 1].</summary>
    public sealed class PcmData
    {
        public float[] Samples;
        public int Channels;
        public int SampleRate;
        public string Name;

        public int Frames => Channels > 0 ? Samples.Length / Channels : 0;
    }

    /// <summary>
    /// Minimal, dependency-free RIFF/WAVE reader and writer. Reads 8/16/24/32-bit integer PCM and 32/64-bit
    /// float, including WAVE_FORMAT_EXTENSIBLE files, which covers what audio editors export.
    /// </summary>
    public static class WavCodec
    {
        private const ushort FormatPcm = 1;
        private const ushort FormatFloat = 3;
        private const ushort FormatExtensible = 0xFFFE;

        /// <summary>Longest clip accepted, to protect memory from mistakes such as pointing at a music file.</summary>
        public const float MaxSeconds = 20f;

        public static PcmData Read(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            if (stream.Length < 12 || ReadId(reader) != "RIFF")
                throw new InvalidDataException("not a RIFF file");

            reader.ReadInt32();

            if (ReadId(reader) != "WAVE")
                throw new InvalidDataException("not a WAVE file");

            ushort format = 0;
            int channels = 0;
            int sampleRate = 0;
            int bits = 0;
            byte[] data = null;

            while (stream.Position + 8 <= stream.Length)
            {
                string id = ReadId(reader);
                uint size = reader.ReadUInt32();
                long next = stream.Position + size + (size & 1);

                if (id == "fmt ")
                {
                    format = reader.ReadUInt16();
                    channels = reader.ReadUInt16();
                    sampleRate = reader.ReadInt32();
                    reader.ReadInt32(); // byte rate
                    reader.ReadUInt16(); // block align
                    bits = reader.ReadUInt16();

                    if (format == FormatExtensible && size >= 40)
                    {
                        reader.ReadUInt16(); // cbSize
                        reader.ReadUInt16(); // valid bits
                        reader.ReadUInt32(); // channel mask
                        format = reader.ReadUInt16(); // first two bytes of the sub-format GUID = format tag
                    }
                }
                else if (id == "data")
                {
                    long available = stream.Length - stream.Position;
                    int length = (int)Math.Min(size, available);
                    data = reader.ReadBytes(length);
                }

                if (next > stream.Length)
                    break;

                stream.Position = next;
            }

            if (data == null)
                throw new InvalidDataException("no data chunk");

            if (channels < 1 || channels > 8)
                throw new InvalidDataException($"unsupported channel count {channels}");

            if (sampleRate < 4000 || sampleRate > 384000)
                throw new InvalidDataException($"unsupported sample rate {sampleRate}");

            int bytesPerSample = bits / 8;
            if (bytesPerSample <= 0)
                throw new InvalidDataException($"unsupported bit depth {bits}");

            int count = data.Length / bytesPerSample;
            count -= count % channels;

            int maxSamples = (int)(MaxSeconds * sampleRate) * channels;
            if (count > maxSamples)
                count = maxSamples;

            var samples = new float[count];

            if (format == FormatPcm)
            {
                switch (bits)
                {
                    case 8:
                        for (int i = 0; i < count; i++)
                            samples[i] = (data[i] - 128) / 128f;
                        break;
                    case 16:
                        for (int i = 0; i < count; i++)
                            samples[i] = BitConverter.ToInt16(data, i * 2) / 32768f;
                        break;
                    case 24:
                        for (int i = 0; i < count; i++)
                        {
                            int o = i * 3;
                            int v = data[o] | (data[o + 1] << 8) | (data[o + 2] << 16);
                            if ((v & 0x800000) != 0)
                                v |= unchecked((int)0xFF000000);
                            samples[i] = v / 8388608f;
                        }
                        break;
                    case 32:
                        for (int i = 0; i < count; i++)
                            samples[i] = BitConverter.ToInt32(data, i * 4) / 2147483648f;
                        break;
                    default:
                        throw new InvalidDataException($"unsupported PCM bit depth {bits}");
                }
            }
            else if (format == FormatFloat)
            {
                if (bits == 32)
                {
                    for (int i = 0; i < count; i++)
                        samples[i] = BitConverter.ToSingle(data, i * 4);
                }
                else if (bits == 64)
                {
                    for (int i = 0; i < count; i++)
                        samples[i] = (float)BitConverter.ToDouble(data, i * 8);
                }
                else
                {
                    throw new InvalidDataException($"unsupported float bit depth {bits}");
                }
            }
            else
            {
                throw new InvalidDataException($"unsupported WAV format {format} (use PCM or float WAV)");
            }

            for (int i = 0; i < samples.Length; i++)
            {
                float s = samples[i];
                if (float.IsNaN(s))
                    samples[i] = 0f;
                else if (s > 1f)
                    samples[i] = 1f;
                else if (s < -1f)
                    samples[i] = -1f;
            }

            if (samples.Length == 0)
                throw new InvalidDataException("empty audio");

            return new PcmData
            {
                Samples = samples,
                Channels = channels,
                SampleRate = sampleRate,
                Name = Path.GetFileNameWithoutExtension(path),
            };
        }

        private static string ReadId(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(4));

        /// <summary>Writes 16-bit PCM.</summary>
        public static void Write(string path, float[] samples, int channels, int sampleRate)
        {
            using var stream = File.Create(path);
            using var writer = new BinaryWriter(stream);

            int dataBytes = samples.Length * 2;

            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));

            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write(FormatPcm);
            writer.Write((ushort)channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * 2);
            writer.Write((ushort)(channels * 2));
            writer.Write((ushort)16);

            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);

            foreach (float sample in samples)
            {
                float s = sample > 1f ? 1f : (sample < -1f ? -1f : sample);
                writer.Write((short)Math.Round(s * 32767f));
            }
        }
    }
}
