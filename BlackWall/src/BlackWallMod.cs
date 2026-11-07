using System;
using System.Runtime.CompilerServices;

using BlackWall.Core;
using BlackWall.Util;

using MelonLoader;

namespace BlackWall
{
    public sealed class BlackWallMod : MelonMod
    {
        public const string Version = "1.0.0";

        private bool _updateFailedOnce;

        public override void OnInitializeMelon()
        {
            BlackWallSettings.Setup();
            BlackWallController.Initialize();

            // Each BoneLib touchpoint is in its own method so a BoneLib mismatch only loses that feature.
            Log.Safe("bonelib-hooks", HookLevelEvents);
            Log.Safe("bonelib-menu", CreateMenu);
            Log.Safe("bonelib-player", PlayerRefs.Initialize);

            LoggerInstance.Msg($"BlackWall {Version} loaded. Arm: right hand to the right side of your head + trigger. Attack: point at an NPC + double-tap trigger.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void HookLevelEvents()
        {
            BoneLib.Hooking.OnLevelLoaded += _ => BlackWallController.OnLevelChanged();
            BoneLib.Hooking.OnLevelUnloaded += BlackWallController.OnLevelChanged;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CreateMenu() => BlackWallSettings.SetupBoneMenu(BlackWallController.RequestToggle);

        public override void OnUpdate()
        {
            try
            {
                BlackWallController.Update();
            }
            catch (Exception e)
            {
                if (!_updateFailedOnce)
                {
                    _updateFailedOnce = true;
                    LoggerInstance.Error($"BlackWall update failed: {e}");
                }
            }
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            // Backup for the BoneLib hook. Only reset if the player rig went away with the scene; BONELAB also
            // streams additive scenes in and out during a level, which must not disarm BlackWall.
            if (!PlayerRefs.Refresh())
                BlackWallController.OnLevelChanged();
        }
    }
}
