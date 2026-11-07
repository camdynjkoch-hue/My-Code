using System;

using BlackWall.Util;

using BoneLib.BoneMenu;

using MelonLoader;

using UnityEngine;

namespace BlackWall.Core
{
    internal static class BlackWallSettings
    {
        public static readonly Color MenuRed = Col.Make(1f, 0.12f, 0.12f);

        private static MelonPreferences_Category _category;

        private static MelonPreferences_Entry<bool> _enabled;
        private static MelonPreferences_Entry<float> _headTouchRadius;
        private static MelonPreferences_Entry<float> _doubleTapWindow;
        private static MelonPreferences_Entry<float> _maxRange;
        private static MelonPreferences_Entry<float> _aimAssistAngle;
        private static MelonPreferences_Entry<float> _aimPitchOffset;
        private static MelonPreferences_Entry<int> _aimMode;
        private static MelonPreferences_Entry<bool> _requireLineOfSight;
        private static MelonPreferences_Entry<bool> _eraseIfKillFails;
        private static MelonPreferences_Entry<float> _impactForce;
        private static MelonPreferences_Entry<int> _effectQuality;
        private static MelonPreferences_Entry<bool> _postProcessing;
        private static MelonPreferences_Entry<bool> _sounds;
        private static MelonPreferences_Entry<float> _volume;
        private static MelonPreferences_Entry<bool> _targetMarker;

        /// <summary>Master switch. Off = the gesture does nothing.</summary>
        public static bool Enabled => _enabled.Value;

        /// <summary>How close (m) the right hand has to be to the right side of the head to arm/disarm BlackWall.</summary>
        public static float HeadTouchRadius => Mathf_Clamp(_headTouchRadius.Value, 0.06f, 0.35f);

        /// <summary>Max seconds between the two trigger presses of the attack.</summary>
        public static float DoubleTapWindow => Mathf_Clamp(_doubleTapWindow.Value, 0.15f, 0.8f);

        public static float MaxRange => Mathf_Clamp(_maxRange.Value, 5f, 200f);

        /// <summary>Aim assist cone half-angle (degrees) used when the precise ray doesn't hit an NPC.</summary>
        public static float AimAssistAngle => Mathf_Clamp(_aimAssistAngle.Value, 0f, 30f);

        /// <summary>Tilts the aim ray up (+) or down (-) relative to the controller, for controllers whose "forward" feels off.</summary>
        public static float AimPitchOffset => Mathf_Clamp(_aimPitchOffset.Value, -60f, 60f);

        /// <summary>0 = controller forward (point like a gun), 1 = hand forward, 2 = eye through hand (axis independent).</summary>
        public static int AimMode => Math.Clamp(_aimMode.Value, 0, 2);

        public static bool RequireLineOfSight => _requireLineOfSight.Value;

        /// <summary>If the game's own kill APIs can't be found/used, despawn the NPC instead so the attack always lands.</summary>
        public static bool EraseIfKillFails => _eraseIfKillFails.Value;

        public static float ImpactForce => Mathf_Clamp(_impactForce.Value, 0f, 30f);

        /// <summary>0 = Low, 1 = Medium, 2 = High.</summary>
        public static int EffectQuality => Math.Clamp(_effectQuality.Value, 0, 2);

        public static bool PostProcessing => _postProcessing.Value;

        public static bool Sounds => _sounds.Value;

        public static float Volume => Mathf_Clamp(_volume.Value, 0f, 1f);

        public static bool TargetMarker => _targetMarker.Value;

        public static event Action OnQualityChanged;

        public static void Setup()
        {
            _category = MelonPreferences.CreateCategory("BlackWall");

            _enabled = _category.CreateEntry("Enabled", true, "Enabled", "Master switch for the BlackWall ability.");
            _headTouchRadius = _category.CreateEntry("HeadTouchRadius", 0.16f, "Head Touch Radius", "Meters. How close the right hand must be to the right side of the head to arm/disarm.");
            _doubleTapWindow = _category.CreateEntry("DoubleTapWindow", 0.4f, "Double Tap Window", "Seconds allowed between the two trigger presses of the attack.");
            _maxRange = _category.CreateEntry("MaxRange", 60f, "Max Range", "Meters. Maximum targeting distance.");
            _aimAssistAngle = _category.CreateEntry("AimAssistAngle", 9f, "Aim Assist Angle", "Degrees. NPCs within this cone of your aim can be targeted even if the exact ray misses.");
            _aimPitchOffset = _category.CreateEntry("AimPitchOffset", 0f, "Aim Pitch Offset", "Degrees. Tilts the aim ray up (+) or down (-).");
            _aimMode = _category.CreateEntry("AimMode", 0, "Aim Mode", "0 = controller forward, 1 = hand forward, 2 = from your eye through your hand.");
            _requireLineOfSight = _category.CreateEntry("RequireLineOfSight", true, "Require Line Of Sight", "Aim assist ignores NPCs hidden behind walls.");
            _eraseIfKillFails = _category.CreateEntry("EraseIfKillFails", true, "Erase If Kill Fails", "If the NPC survives the kill (unknown NPC type / game update), despawn it instead.");
            _impactForce = _category.CreateEntry("ImpactForce", 7f, "Impact Force", "How hard the hit throws the ragdoll (0 = none).");
            _effectQuality = _category.CreateEntry("EffectQuality", 1, "Effect Quality", "0 = Low, 1 = Medium, 2 = High. Number of arcs/sparks.");
            _postProcessing = _category.CreateEntry("PostProcessing", true, "Post Processing", "Dark red vignette, desaturation and distortion pulses while BlackWall is armed.");
            _sounds = _category.CreateEntry("Sounds", true, "Sounds", "Procedurally generated BlackWall sounds.");
            _volume = _category.CreateEntry("Volume", 0.8f, "Volume", "Sound volume (0-1).");
            _targetMarker = _category.CreateEntry("TargetMarker", true, "Target Marker", "Show a red lock-on marker on the NPC you're aiming at.");
        }

        public static void SetupBoneMenu(Action toggle)
        {
            Page page = Page.Root.CreatePage("BlackWall", MenuRed, 0, true);

            page.CreateFunction("Toggle BlackWall Mode", MenuRed, toggle);
            page.CreateBool("Enabled", Color_White, _enabled.Value, v => Save(_enabled, v));

            Page aim = page.CreatePage("Targeting", MenuRed, 0, true);
            aim.CreateFloat("Max Range", Color_White, _maxRange.Value, 5f, 5f, 200f, v => Save(_maxRange, v));
            aim.CreateFloat("Aim Assist Angle", Color_White, _aimAssistAngle.Value, 1f, 0f, 30f, v => Save(_aimAssistAngle, v));
            aim.CreateInt("Aim Mode (0-2)", Color_White, _aimMode.Value, 1, 0, 2, v => Save(_aimMode, v));
            aim.CreateFloat("Aim Pitch Offset", Color_White, _aimPitchOffset.Value, 5f, -60f, 60f, v => Save(_aimPitchOffset, v));
            aim.CreateBool("Require Line Of Sight", Color_White, _requireLineOfSight.Value, v => Save(_requireLineOfSight, v));
            aim.CreateBool("Target Marker", Color_White, _targetMarker.Value, v => Save(_targetMarker, v));
            aim.CreateBool("Erase If Kill Fails", Color_White, _eraseIfKillFails.Value, v => Save(_eraseIfKillFails, v));
            aim.CreateFloat("Impact Force", Color_White, _impactForce.Value, 1f, 0f, 30f, v => Save(_impactForce, v));

            Page input = page.CreatePage("Gestures", MenuRed, 0, true);
            input.CreateFloat("Head Touch Radius", Color_White, _headTouchRadius.Value, 0.01f, 0.06f, 0.35f, v => Save(_headTouchRadius, v));
            input.CreateFloat("Double Tap Window", Color_White, _doubleTapWindow.Value, 0.05f, 0.15f, 0.8f, v => Save(_doubleTapWindow, v));

            Page fx = page.CreatePage("Effects", MenuRed, 0, true);
            fx.CreateInt("Quality (0-2)", Color_White, _effectQuality.Value, 1, 0, 2, v =>
            {
                Save(_effectQuality, v);
                OnQualityChanged?.Invoke();
            });
            fx.CreateBool("Post Processing", Color_White, _postProcessing.Value, v => Save(_postProcessing, v));
            fx.CreateBool("Sounds", Color_White, _sounds.Value, v => Save(_sounds, v));
            fx.CreateFloat("Volume", Color_White, _volume.Value, 0.1f, 0f, 1f, v => Save(_volume, v));
        }

        private static readonly Color Color_White = Col.Make(1f, 1f, 1f);

        private static float Mathf_Clamp(float v, float min, float max) => Math.Clamp(v, min, max);

        private static void Save<T>(MelonPreferences_Entry<T> entry, T value)
        {
            entry.Value = value;
            _category.SaveToFile(false);
        }
    }
}
