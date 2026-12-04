using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RavenfieldHarmonyOptimizer
{
    public sealed class CombatPerfState
    {
        public float NextWeaponVisualTime;
    }

    public static class CombatHarmonyState
    {
        private static readonly ConditionalWeakTable<Weapon, CombatPerfState> WeaponStates =
            new ConditionalWeakTable<Weapon, CombatPerfState>();

        public static CombatPerfState GetWeaponState(Weapon weapon) =>
            WeaponStates.GetOrCreateValue(weapon);
    }

    [HarmonyPatch(typeof(Weapon), "Update")]
    public static class WeaponVisualThrottlePatch
    {
        public static bool Prefix(Weapon __instance)
        {
            if (__instance == null || !__instance.gameObject.activeInHierarchy || __instance.UserIsPlayer())
            {
                return true;
            }

            Camera cam = HarmonyOptimizerPlugin.MainCamera;
            if (cam == null)
            {
                return true;
            }

            float maxDist = OptimizerConfig.BotWeaponVisualDistance.Value;
            float distSqr = (__instance.transform.position - cam.transform.position).sqrMagnitude;
            if (distSqr <= maxDist * maxDist)
            {
                return true;
            }

            CombatPerfState state = CombatHarmonyState.GetWeaponState(__instance);
            float now = Time.time;
            if (now < state.NextWeaponVisualTime)
            {
                return false;
            }

            state.NextWeaponVisualTime = now + OptimizerConfig.BotWeaponVisualInterval.Value;
            return true;
        }
    }
}
