using System;

using MelonLoader;

namespace ImpactFrames.Settings
{
    /// <summary>
    /// All user-tunable settings. Stored in UserData/MelonPreferences.cfg under [ImpactFrames] and editable
    /// in BoneMenu. Every getter clamps, so hand-edited config values can never break the effect.
    /// </summary>
    public static class ImpactSettings
    {
        public const string CategoryId = "ImpactFrames";

        public static MelonPreferences_Category Category { get; private set; }

        // General
        private static MelonPreferences_Entry<bool> _enabled;
        private static MelonPreferences_Entry<bool> _silhouettes;
        private static MelonPreferences_Entry<bool> _playerSilhouette;
        private static MelonPreferences_Entry<bool> _highContrast;
        private static MelonPreferences_Entry<float> _frameDuration;
        private static MelonPreferences_Entry<int> _frameCount;
        private static MelonPreferences_Entry<float> _flashIntensity;
        private static MelonPreferences_Entry<bool> _scaleWithPower;
        private static MelonPreferences_Entry<float> _afterglowDuration;
        private static MelonPreferences_Entry<float> _contrastAmount;
        private static MelonPreferences_Entry<float> _cooldown;

        // Detection
        private static MelonPreferences_Entry<bool> _punchEnabled;
        private static MelonPreferences_Entry<float> _punchThreshold;
        private static MelonPreferences_Entry<bool> _shotgunEnabled;
        private static MelonPreferences_Entry<int> _shotgunPelletThreshold;
        private static MelonPreferences_Entry<float> _shotgunDamageThreshold;
        private static MelonPreferences_Entry<bool> _impactEnabled;
        private static MelonPreferences_Entry<float> _meleeThreshold;
        private static MelonPreferences_Entry<float> _relativeDamageThreshold;
        private static MelonPreferences_Entry<float> _rawDamageThreshold;
        private static MelonPreferences_Entry<bool> _killingBlows;
        private static MelonPreferences_Entry<bool> _ignoreDeadNpcs;

        // Audio
        private static MelonPreferences_Entry<bool> _soundEnabled;
        private static MelonPreferences_Entry<float> _soundVolume;
        private static MelonPreferences_Entry<string> _punchSound;
        private static MelonPreferences_Entry<string> _shotgunSound;
        private static MelonPreferences_Entry<string> _impactSound;

        // Debug
        private static MelonPreferences_Entry<bool> _debugLogging;

        /// <summary>Raised after any setting is changed from BoneMenu or the config file is reloaded.</summary>
        public static event Action Changed;

        // ---------------------------------------------------------------- General

        public static bool Enabled => _enabled.Value;

        /// <summary>Anime-style silhouettes: the target (and optionally you) drawn as solid shapes in the opposite color.</summary>
        public static bool Silhouettes => _silhouettes.Value;

        public static bool PlayerSilhouette => _playerSilhouette.Value;

        /// <summary>Grayscale + high contrast grading during and briefly after the flashes (needs URP post-processing).</summary>
        public static bool HighContrast => _highContrast.Value;

        /// <summary>Real-time seconds each black/white frame is held.</summary>
        public static float FrameDuration => Clamp(_frameDuration.Value, 0.011f, 0.25f);

        /// <summary>How many alternating black/white frames a minimum-strength impact gets.</summary>
        public static int FrameCount => Clamp(_frameCount.Value, 1, 12);

        /// <summary>Opacity of the black/white screen fill (1 = solid).</summary>
        public static float FlashIntensity => Clamp(_flashIntensity.Value, 0.1f, 1f);

        /// <summary>Stronger hits get extra frames, longer holds and a longer afterglow.</summary>
        public static bool ScaleWithPower => _scaleWithPower.Value;

        /// <summary>Seconds the high-contrast black-and-white grade takes to fade back to color.</summary>
        public static float AfterglowDuration => Clamp(_afterglowDuration.Value, 0f, 3f);

        /// <summary>0..1 strength of the contrast boost in the black-and-white grade.</summary>
        public static float ContrastAmount => Clamp(_contrastAmount.Value, 0f, 1f);

        /// <summary>Minimum real-time seconds between the end of one impact sequence and the start of the next.</summary>
        public static float Cooldown => Clamp(_cooldown.Value, 0.05f, 5f);

        // ---------------------------------------------------------------- Detection

        public static bool PunchEnabled => _punchEnabled.Value;

        /// <summary>Peak fist speed (m/s) a punch needs to trigger.</summary>
        public static float PunchThreshold => Clamp(_punchThreshold.Value, 0.5f, 30f);

        public static bool ShotgunEnabled => _shotgunEnabled.Value;

        /// <summary>How many pellets from one shot have to hit NPCs.</summary>
        public static int ShotgunPelletThreshold => Clamp(_shotgunPelletThreshold.Value, 2, 32);

        /// <summary>Optional: total blast damage needed as well. 0 = pellets alone decide.</summary>
        public static float ShotgunDamageThreshold => Clamp(_shotgunDamageThreshold.Value, 0f, 10000f);

        public static bool ImpactEnabled => _impactEnabled.Value;

        /// <summary>Hand speed (m/s) a held melee weapon has to be swung at.</summary>
        public static float MeleeThreshold => Clamp(_meleeThreshold.Value, 0.5f, 30f);

        /// <summary>Single-hit damage as a fraction of the NPC's max health that counts as a powerful impact.</summary>
        public static float RelativeDamageThreshold => Clamp(_relativeDamageThreshold.Value, 0.01f, 10f);

        /// <summary>Used when the NPC's max health cannot be read: raw single-hit damage that counts as a powerful impact. 0 = off.</summary>
        public static float RawDamageThreshold => Clamp(_rawDamageThreshold.Value, 0f, 100000f);

        public static bool KillingBlows => _killingBlows.Value;

        public static bool IgnoreDeadNpcs => _ignoreDeadNpcs.Value;

        // ---------------------------------------------------------------- Audio

        public static bool SoundEnabled => _soundEnabled.Value;

        public static float SoundVolume => Clamp(_soundVolume.Value, 0f, 1f);

        public static string PunchSound => _punchSound.Value ?? string.Empty;

        public static string ShotgunSound => _shotgunSound.Value ?? string.Empty;

        public static string ImpactSound => _impactSound.Value ?? string.Empty;

        // ---------------------------------------------------------------- Debug

        public static bool DebugLogging => _debugLogging.Value;

        public static void Initialize()
        {
            Category = MelonPreferences.CreateCategory(CategoryId, "Impact Frames");

            _enabled = Create("Enabled", true, "Enabled", "Master switch for the mod.");
            _silhouettes = Create("Silhouettes", true, "Anime Silhouettes", "Draw the hit NPC as a solid silhouette in the opposite color of each frame. Off = plain full-screen flashes.");
            _playerSilhouette = Create("PlayerSilhouette", true, "Player Silhouette", "Also draw your own body as a silhouette in the frames.");
            _highContrast = Create("HighContrast", true, "High Contrast B&W", "Grayscale, high-contrast grade during the frames that fades back to color afterwards.");
            _frameDuration = Create("FrameDuration", 0.045f, "Frame Duration", "Seconds each black/white frame is held (real time).");
            _frameCount = Create("FrameCount", 4, "Alternating Frames", "Number of alternating black/white frames for a minimum-strength impact.");
            _flashIntensity = Create("FlashIntensity", 1f, "Flash Intensity", "Opacity of the black/white frames (0.1 - 1).");
            _scaleWithPower = Create("ScaleWithPower", true, "Scale With Power", "Harder hits get more frames, longer holds and a longer afterglow.");
            _afterglowDuration = Create("AfterglowDuration", 0.35f, "B&W Afterglow", "Seconds the black-and-white grade takes to fade back to color.");
            _contrastAmount = Create("ContrastAmount", 0.65f, "Contrast Amount", "Strength of the contrast boost in the black-and-white grade (0 - 1).");
            _cooldown = Create("Cooldown", 0.35f, "Cooldown", "Minimum seconds between impact sequences.");

            _punchEnabled = Create("PunchEnabled", true, "Heavy Punches", "Trigger on hard punches.");
            _punchThreshold = Create("PunchThreshold", 4.5f, "Punch Threshold", "Peak fist speed (m/s) needed. Light jabs are usually 1-3 m/s, full swings 5-9 m/s.");
            _shotgunEnabled = Create("ShotgunEnabled", true, "Shotgun Blasts", "Trigger on shotgun blasts that land on NPCs.");
            _shotgunPelletThreshold = Create("ShotgunPelletThreshold", 3, "Shotgun Threshold", "Pellets from a single shot that must hit NPCs.");
            _shotgunDamageThreshold = Create("ShotgunDamageThreshold", 0f, "Shotgun Damage Threshold", "Optional extra requirement: total blast damage. 0 = off.");
            _impactEnabled = Create("ImpactEnabled", true, "Powerful Impacts", "Trigger on other powerful hits: fast melee swings, very high damage hits.");
            _meleeThreshold = Create("MeleeThreshold", 5.5f, "Melee Swing Threshold", "Hand speed (m/s) a held weapon must be swung at.");
            _relativeDamageThreshold = Create("RelativeDamageThreshold", 0.5f, "Damage Threshold", "A single hit doing at least this fraction of the NPC's max health counts as powerful.");
            _rawDamageThreshold = Create("RawDamageThreshold", 0f, "Raw Damage Threshold", "Fallback if NPC max health can't be read: raw damage per hit. 0 = off. Use Debug Logging to see real values.");
            _killingBlows = Create("KillingBlows", true, "Killing Blows", "Trigger when your hit kills an NPC.");
            _ignoreDeadNpcs = Create("IgnoreDeadNpcs", true, "Ignore Dead NPCs", "Don't trigger on bodies that are already dead.");

            _soundEnabled = Create("SoundEnabled", true, "Sound", "Play impact sounds with the frames.");
            _soundVolume = Create("SoundVolume", 0.8f, "Sound Volume", "Impact sound volume (0 - 1).");
            _punchSound = Create("PunchSound", "punch.wav", "Punch Sound", "WAV file(s) for punches. Relative to UserData/ImpactFrames/Sounds or absolute. Separate several with ';' to pick one at random.");
            _shotgunSound = Create("ShotgunSound", "shotgun.wav", "Shotgun Sound", "WAV file(s) for shotgun blasts.");
            _impactSound = Create("ImpactSound", "impact.wav", "Impact Sound", "WAV file(s) for melee hits, heavy shots and killing blows.");

            _debugLogging = Create("DebugLogging", false, "Debug Logging", "Log every hit you land on an NPC (type, damage, speed) to help tune thresholds.");
        }

        public static void NotifyChanged() => Changed?.Invoke();

        public static void Set<T>(MelonPreferences_Entry<T> entry, T value)
        {
            entry.Value = value;
            Category.SaveToFile(false);
            NotifyChanged();
        }

        // Entries exposed to the BoneMenu builder.
        internal static MelonPreferences_Entry<bool> EnabledEntry => _enabled;
        internal static MelonPreferences_Entry<bool> SilhouettesEntry => _silhouettes;
        internal static MelonPreferences_Entry<bool> PlayerSilhouetteEntry => _playerSilhouette;
        internal static MelonPreferences_Entry<bool> HighContrastEntry => _highContrast;
        internal static MelonPreferences_Entry<float> FrameDurationEntry => _frameDuration;
        internal static MelonPreferences_Entry<int> FrameCountEntry => _frameCount;
        internal static MelonPreferences_Entry<float> FlashIntensityEntry => _flashIntensity;
        internal static MelonPreferences_Entry<bool> ScaleWithPowerEntry => _scaleWithPower;
        internal static MelonPreferences_Entry<float> AfterglowDurationEntry => _afterglowDuration;
        internal static MelonPreferences_Entry<float> ContrastAmountEntry => _contrastAmount;
        internal static MelonPreferences_Entry<float> CooldownEntry => _cooldown;
        internal static MelonPreferences_Entry<bool> PunchEnabledEntry => _punchEnabled;
        internal static MelonPreferences_Entry<float> PunchThresholdEntry => _punchThreshold;
        internal static MelonPreferences_Entry<bool> ShotgunEnabledEntry => _shotgunEnabled;
        internal static MelonPreferences_Entry<int> ShotgunPelletThresholdEntry => _shotgunPelletThreshold;
        internal static MelonPreferences_Entry<float> ShotgunDamageThresholdEntry => _shotgunDamageThreshold;
        internal static MelonPreferences_Entry<bool> ImpactEnabledEntry => _impactEnabled;
        internal static MelonPreferences_Entry<float> MeleeThresholdEntry => _meleeThreshold;
        internal static MelonPreferences_Entry<float> RelativeDamageThresholdEntry => _relativeDamageThreshold;
        internal static MelonPreferences_Entry<float> RawDamageThresholdEntry => _rawDamageThreshold;
        internal static MelonPreferences_Entry<bool> KillingBlowsEntry => _killingBlows;
        internal static MelonPreferences_Entry<bool> IgnoreDeadNpcsEntry => _ignoreDeadNpcs;
        internal static MelonPreferences_Entry<bool> SoundEnabledEntry => _soundEnabled;
        internal static MelonPreferences_Entry<float> SoundVolumeEntry => _soundVolume;
        internal static MelonPreferences_Entry<bool> DebugLoggingEntry => _debugLogging;

        private static MelonPreferences_Entry<T> Create<T>(string id, T defaultValue, string displayName, string description)
        {
            return Category.CreateEntry(id, defaultValue, displayName, description, false, false, null);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value))
                return min;

            return value < min ? min : (value > max ? max : value);
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : (value > max ? max : value);
    }
}
