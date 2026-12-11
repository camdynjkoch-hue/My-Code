using System;
using System.Reflection;

using HarmonyLib;

using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Combat;
using Il2CppSLZ.Marrow.PuppetMasta;

using ImpactFrames.Detection;

namespace ImpactFrames.Patching
{
    /// <summary>
    /// Harmony hooks into the game's damage pipeline. Applied manually (not with [HarmonyPatch]) so a missing
    /// method on some future game version disables only that hook instead of the whole mod.
    ///
    ///   ImpactProperties.ReceiveAttack(Attack)      every attack that lands on a surface (bullets, blunt and
    ///                                               sharp hits) - the same hook LabFusion uses to sync hits.
    ///   SubBehaviourHealth.TakeDamage(int, Attack)  NPC damage; a fallback for hits that reach an NPC's
    ///                                               health without going through ReceiveAttack.
    /// </summary>
    public static class CombatPatches
    {
        public static int Applied { get; private set; }

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Applied = 0;

            Patch(harmony, typeof(ImpactProperties), "ReceiveAttack", nameof(ReceiveAttackPrefix), nameof(ReceiveAttackPostfix));
            Patch(harmony, typeof(SubBehaviourHealth), "TakeDamage", nameof(TakeDamagePrefix), null);

            if (Applied == 0)
                ImpactLog.Error("No combat hooks could be installed; impact frames will only play from the BoneMenu test button and kill events.");
        }

        private static void Patch(HarmonyLib.Harmony harmony, Type type, string method, string prefix, string postfix)
        {
            try
            {
                MethodInfo original = AccessTools.Method(type, method);
                if (original == null)
                {
                    ImpactLog.Warning($"{type.Name}.{method} not found; that hook is disabled.");
                    return;
                }

                harmony.Patch(
                    original,
                    prefix: prefix != null ? new HarmonyMethod(typeof(CombatPatches), prefix) : null,
                    postfix: postfix != null ? new HarmonyMethod(typeof(CombatPatches), postfix) : null);

                Applied++;
                ImpactLog.Msg($"Hooked {type.Name}.{method}");
            }
            catch (Exception e)
            {
                ImpactLog.Warning($"Failed to hook {type.Name}.{method}: {e.Message}");
            }
        }

        public static void ReceiveAttackPrefix(ImpactProperties __instance, Attack attack)
        {
            HitAnalyzer.OnReceiveAttackPrefix(__instance, attack);
        }

        public static void ReceiveAttackPostfix()
        {
            HitAnalyzer.OnReceiveAttackPostfix();
        }

        public static void TakeDamagePrefix(SubBehaviourHealth __instance, Attack attack)
        {
            HitAnalyzer.OnTakeDamagePrefix(__instance, attack);
        }
    }
}
