using System;

using BoneLib.BoneMenu;

using ImpactFrames.Audio;
using ImpactFrames.Effects;

using MelonLoader;

using UnityEngine;

namespace ImpactFrames.Settings
{
    /// <summary>BoneMenu → Impact Frames.</summary>
    public static class ImpactMenu
    {
        private static readonly Color Title = new Color(1f, 1f, 1f, 1f);
        private static readonly Color Light = new Color(0.85f, 0.85f, 0.85f, 1f);
        private static readonly Color Mid = new Color(0.6f, 0.6f, 0.6f, 1f);
        private static readonly Color Accent = new Color(1f, 0.35f, 0.3f, 1f);

        public static void Build()
        {
            var root = Page.Root.CreatePage("Impact Frames", Title, 0, true);

            Bool(root, "Enabled", ImpactSettings.EnabledEntry, Accent);
            root.CreateFunction("Test Impact Frame", Accent, () => ImpactFramesMod.Director?.TriggerTest());

            var look = root.CreatePage("Visuals", Light, 0, true);
            Bool(look, "Anime Silhouettes", ImpactSettings.SilhouettesEntry, Light);
            Bool(look, "Player Silhouette", ImpactSettings.PlayerSilhouetteEntry, Light);
            Bool(look, "High Contrast B&W", ImpactSettings.HighContrastEntry, Light);
            Float(look, "Frame Duration (s)", ImpactSettings.FrameDurationEntry, 0.005f, 0.011f, 0.25f, Light);
            Int(look, "Alternating Frames", ImpactSettings.FrameCountEntry, 1, 1, 12, Light);
            Float(look, "Flash Intensity", ImpactSettings.FlashIntensityEntry, 0.05f, 0.1f, 1f, Light);
            Bool(look, "Scale With Power", ImpactSettings.ScaleWithPowerEntry, Light);
            Float(look, "B&W Afterglow (s)", ImpactSettings.AfterglowDurationEntry, 0.05f, 0f, 3f, Light);
            Float(look, "Contrast Amount", ImpactSettings.ContrastAmountEntry, 0.05f, 0f, 1f, Light);
            Float(look, "Cooldown (s)", ImpactSettings.CooldownEntry, 0.05f, 0.05f, 5f, Light);

            var detect = root.CreatePage("Detection", Mid, 0, true);
            Bool(detect, "Heavy Punches", ImpactSettings.PunchEnabledEntry, Light);
            Float(detect, "Punch Threshold (m/s)", ImpactSettings.PunchThresholdEntry, 0.25f, 0.5f, 30f, Light);
            Bool(detect, "Shotgun Blasts", ImpactSettings.ShotgunEnabledEntry, Light);
            Int(detect, "Shotgun Threshold (pellets)", ImpactSettings.ShotgunPelletThresholdEntry, 1, 2, 32, Light);
            Float(detect, "Shotgun Dmg Threshold", ImpactSettings.ShotgunDamageThresholdEntry, 0.5f, 0f, 10000f, Light);
            Bool(detect, "Powerful Impacts", ImpactSettings.ImpactEnabledEntry, Light);
            Float(detect, "Melee Swing (m/s)", ImpactSettings.MeleeThresholdEntry, 0.25f, 0.5f, 30f, Light);
            Float(detect, "Damage Threshold (xHP)", ImpactSettings.RelativeDamageThresholdEntry, 0.05f, 0.01f, 10f, Light);
            Float(detect, "Raw Damage Threshold", ImpactSettings.RawDamageThresholdEntry, 0.5f, 0f, 100000f, Light);
            Bool(detect, "Killing Blows", ImpactSettings.KillingBlowsEntry, Light);
            Bool(detect, "Ignore Dead NPCs", ImpactSettings.IgnoreDeadNpcsEntry, Light);

            var audio = root.CreatePage("Sound", Mid, 0, true);
            Bool(audio, "Sound", ImpactSettings.SoundEnabledEntry, Light);
            Float(audio, "Sound Volume", ImpactSettings.SoundVolumeEntry, 0.05f, 0f, 1f, Light);
            audio.CreateFunction("Reload Sound Files", Light, () => ImpactAudio.Reload());

            Bool(root, "Debug Logging", ImpactSettings.DebugLoggingEntry, Mid);
        }

        private static void Bool(Page page, string name, MelonPreferences_Entry<bool> entry, Color color)
        {
            page.CreateBool(name, color, entry.Value, value => ImpactSettings.Set(entry, value));
        }

        private static void Float(Page page, string name, MelonPreferences_Entry<float> entry, float step, float min, float max, Color color)
        {
            float start = Math.Clamp(entry.Value, min, max);
            page.CreateFloat(name, color, start, step, min, max, value => ImpactSettings.Set(entry, value));
        }

        private static void Int(Page page, string name, MelonPreferences_Entry<int> entry, int step, int min, int max, Color color)
        {
            int start = Math.Clamp(entry.Value, min, max);
            page.CreateInt(name, color, start, step, min, max, value => ImpactSettings.Set(entry, value));
        }
    }
}
