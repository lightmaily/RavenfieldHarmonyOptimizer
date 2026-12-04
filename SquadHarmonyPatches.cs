using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RavenfieldHarmonyOptimizer
{
    public sealed class SquadPerfState
    {
        public float NextStrategicCheckTime;
        public float NextFollowerUpdateTime;
        public float CachedClosestEnemySpawnDist;
    }

    public static class SquadHarmonyState
    {
        private static readonly ConditionalWeakTable<Squad, SquadPerfState> States =
            new ConditionalWeakTable<Squad, SquadPerfState>();

        public static SquadPerfState Get(Squad squad) =>
            States.GetOrCreateValue(squad);

        public static bool HasPlayer(Squad squad)
        {
            if (squad == null || squad.members == null)
            {
                return false;
            }

            for (int i = 0; i < squad.members.Count; i++)
            {
                ActorController member = squad.members[i];
                if (member != null && member.actor != null && !member.actor.aiControlled)
                {
                    return true;
                }
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(Squad), "Update")]
    public static class SquadUpdateThrottlePatch
    {
        private static readonly AccessTools.FieldRef<Squad, float> ClosestEnemySpawnDistRef =
            AccessTools.FieldRefAccess<Squad, float>("closestEnemySpawnPointDistance");

        public static void Prefix(Squad __instance)
        {
            if (__instance == null || __instance.members == null || __instance.members.Count == 0)
            {
                return;
            }

            bool hasPlayer = SquadHarmonyState.HasPlayer(__instance);
            float interval = hasPlayer
                ? OptimizerConfig.SquadPlayerInterval.Value
                : OptimizerConfig.SquadAiInterval.Value;

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            float now = Time.time;
            if (now < state.NextStrategicCheckTime)
            {
                if (ClosestEnemySpawnDistRef != null)
                {
                    ClosestEnemySpawnDistRef(__instance) = state.CachedClosestEnemySpawnDist;
                }
                return;
            }

            state.NextStrategicCheckTime = now + interval;
            if (ClosestEnemySpawnDistRef != null)
            {
                state.CachedClosestEnemySpawnDist = ClosestEnemySpawnDistRef(__instance);
            }
        }

        public static void Postfix(Squad __instance)
        {
            if (__instance == null || ClosestEnemySpawnDistRef == null)
            {
                return;
            }

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            state.CachedClosestEnemySpawnDist = ClosestEnemySpawnDistRef(__instance);
        }
    }

    [HarmonyPatch(typeof(Squad), "UpdateFollowers")]
    public static class SquadFollowersThrottlePatch
    {
        public static bool Prefix(Squad __instance)
        {
            if (__instance == null || SquadHarmonyState.HasPlayer(__instance))
            {
                return true;
            }

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            float now = Time.time;
            if (now < state.NextFollowerUpdateTime)
            {
                return false;
            }

            state.NextFollowerUpdateTime = now + OptimizerConfig.SquadFollowerInterval.Value;
            return true;
        }
    }
}
