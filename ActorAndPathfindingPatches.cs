using System.Runtime.CompilerServices;
using HarmonyLib;
using Pathfinding;
using UnityEngine;

namespace RavenfieldHarmonyOptimizer
{
    public sealed class SeekerThrottleState
    {
        public float NextAllowedPathTime;
    }

    public static class SeekerHarmonyState
    {
        private static readonly ConditionalWeakTable<Seeker, SeekerThrottleState> States =
            new ConditionalWeakTable<Seeker, SeekerThrottleState>();

        public static SeekerThrottleState Get(Seeker seeker) =>
            States.GetOrCreateValue(seeker);
    }

    [HarmonyPatch(typeof(Seeker), nameof(Seeker.StartPath), new[] { typeof(Vector3), typeof(Vector3), typeof(OnPathDelegate) })]
    public static class SeekerStartPathThrottlePatch
    {
        public static bool Prefix(Seeker __instance)
        {
            if (__instance == null)
            {
                return true;
            }

            SeekerThrottleState state = SeekerHarmonyState.Get(__instance);
            float now = Time.time;

            if (!__instance.IsDone() && now < state.NextAllowedPathTime)
            {
                return false;
            }

            state.NextAllowedPathTime = now + 0.25f;
            return true;
        }
    }

    [HarmonyPatch(typeof(SoundBank), "PlayRandom")]
    public static class SoundBankDistanceCullPatch
    {
        private const float MaxSoundDistanceSqr = 180f * 180f;

        public static bool Prefix(SoundBank __instance)
        {
            if (__instance == null)
            {
                return true;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return true;
            }

            float distSqr = (__instance.transform.position - cam.transform.position).sqrMagnitude;
            return distSqr <= MaxSoundDistanceSqr;
        }
    }
}
