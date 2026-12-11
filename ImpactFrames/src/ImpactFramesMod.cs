using System;

using BoneLib;

using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.AI;

using ImpactFrames.Audio;
using ImpactFrames.Detection;
using ImpactFrames.Effects;
using ImpactFrames.Patching;
using ImpactFrames.Settings;

using MelonLoader;

using UnityEngine;

namespace ImpactFrames
{
    /// <summary>
    /// Impact Frames: cinematic black-and-white anime impact frames for heavy punches, shotgun blasts,
    /// powerful hits and killing blows on NPCs, with synchronized impact sounds.
    /// </summary>
    public sealed class ImpactFramesMod : MelonMod
    {
        public const string Version = "1.0.0";

        public static ImpactFramesMod Instance { get; private set; }

        public static ImpactFrameDirector Director { get; private set; }

        private string _loadedSoundConfig;
        private float _nextErrorLog;

        public override void OnInitializeMelon()
        {
            Instance = this;
            ImpactLog.Initialize(LoggerInstance);

            ImpactSettings.Initialize();
            Director = new ImpactFrameDirector();

            ImpactAudio.Initialize();
            _loadedSoundConfig = SoundConfig();

            CombatPatches.Apply(HarmonyInstance);

            Hooking.OnLevelLoaded += OnLevelLoaded;
            Hooking.OnLevelUnloaded += OnLevelUnloaded;
            Hooking.OnPreFireGun += OnPreFireGun;
            Hooking.OnNPCBrainDie += OnBrainDie;
            Hooking.OnNPCBrainResurrected += OnBrainResurrected;

            try
            {
                ImpactMenu.Build();
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"BoneMenu page could not be created (settings are still in MelonPreferences.cfg): {e.Message}");
            }

            ImpactLog.Msg($"Impact Frames {Version} loaded. Sounds: {ImpactAudio.SoundsDirectory}");
        }

        public override void OnPreferencesLoaded()
        {
            if (ImpactSettings.Category == null)
                return;

            string config = SoundConfig();
            if (config != _loadedSoundConfig)
            {
                _loadedSoundConfig = config;
                ImpactAudio.Reload();
            }

            ImpactSettings.NotifyChanged();
        }

        public override void OnFixedUpdate()
        {
            try
            {
                PlayerTracker.Sample();
            }
            catch (Exception e)
            {
                LogThrottled("hand tracking", e);
            }
        }

        public override void OnUpdate()
        {
            try
            {
                PlayerTracker.Refresh();
            }
            catch (Exception e)
            {
                LogThrottled("player tracking", e);
            }
        }

        public override void OnLateUpdate()
        {
            try
            {
                HitAnalyzer.LateUpdate();
            }
            catch (Exception e)
            {
                LogThrottled("hit analysis", e);
            }

            try
            {
                Director.LateUpdate();
            }
            catch (Exception e)
            {
                LogThrottled("impact frames", e);
            }
        }

        public override void OnDeinitializeMelon()
        {
            try
            {
                Director?.Shutdown();
            }
            catch
            {
                // Game is closing.
            }
        }

        private void OnLevelLoaded(LevelInfo info)
        {
            NpcResolver.Clear();
            HitAnalyzer.Reset();
            PlayerTracker.Reset();
            PlayerTracker.Refresh();
            MaterialFactory.ResetSearch();

            try
            {
                ImpactAudio.Warmup();
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Sound warmup failed: {e.Message}");
            }
        }

        private void OnLevelUnloaded()
        {
            try
            {
                Director.Cancel();
            }
            catch (Exception e)
            {
                LogThrottled("level unload cleanup", e);
            }

            NpcResolver.Clear();
            HitAnalyzer.Reset();
            PlayerTracker.Reset();
        }

        private static void OnPreFireGun(Gun gun)
        {
            try
            {
                if (gun == null)
                    return;

                var grip = gun.triggerGrip;
                if (grip == null)
                    return;

                var hand = grip.GetHand();
                if (hand != null && PlayerTracker.IsLocalHand(hand))
                    HitAnalyzer.OnPlayerGunFired();
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"Gun fire hook failed: {e.Message}");
            }
        }

        private static void OnBrainDie(AIBrain brain)
        {
            try
            {
                HitAnalyzer.OnBrainDied(brain);
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"NPC death hook failed: {e.Message}");
            }
        }

        private static void OnBrainResurrected(AIBrain brain)
        {
            try
            {
                HitAnalyzer.OnBrainResurrected(brain);
            }
            catch (Exception e)
            {
                ImpactLog.Debug($"NPC resurrection hook failed: {e.Message}");
            }
        }

        private static string SoundConfig() => $"{ImpactSettings.PunchSound}|{ImpactSettings.ShotgunSound}|{ImpactSettings.ImpactSound}";

        private void LogThrottled(string what, Exception e)
        {
            float now = Time.unscaledTime;
            if (now < _nextErrorLog)
                return;

            _nextErrorLog = now + 5f;
            ImpactLog.Error($"Error in {what}: {e}");
        }
    }
}
