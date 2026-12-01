using System.Collections.Generic;
using System.Reflection;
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
        public readonly List<Vehicle> ConvoyBuffer = new List<Vehicle>(16);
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
        private static readonly FieldInfo ClosestEnemySpawnDistField =
            AccessTools.Field(typeof(Squad), "closestEnemySpawnPointDistance");

        public static void Prefix(Squad __instance)
        {
            if (__instance == null || __instance.members == null || __instance.members.Count == 0)
            {
                return;
            }

            bool hasPlayer = SquadHarmonyState.HasPlayer(__instance);
            float interval = hasPlayer ? 0.1f : 0.35f;

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            float now = Time.time;
            if (now < state.NextStrategicCheckTime)
            {
                if (ClosestEnemySpawnDistField != null)
                {
                    ClosestEnemySpawnDistField.SetValue(__instance, state.CachedClosestEnemySpawnDist);
                }
                return;
            }

            state.NextStrategicCheckTime = now + interval;
            if (ClosestEnemySpawnDistField != null)
            {
                object val = ClosestEnemySpawnDistField.GetValue(__instance);
                if (val is float f)
                {
                    state.CachedClosestEnemySpawnDist = f;
                }
            }
        }

        public static void Postfix(Squad __instance)
        {
            if (__instance == null || ClosestEnemySpawnDistField == null)
            {
                return;
            }

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            object val = ClosestEnemySpawnDistField.GetValue(__instance);
            if (val is float f)
            {
                state.CachedClosestEnemySpawnDist = f;
            }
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

            state.NextFollowerUpdateTime = now + 0.15f;
            return true;
        }
    }

    [HarmonyPatch(typeof(Squad), "GetVehicleConvoyFollowTarget")]
    public static class SquadConvoyBufferPatch
    {
        public static void Prefix(Squad __instance, out List<Vehicle> __state)
        {
            __state = null;
            if (__instance == null)
            {
                return;
            }

            SquadPerfState state = SquadHarmonyState.Get(__instance);
            state.ConvoyBuffer.Clear();
            __state = state.ConvoyBuffer;
        }
    }
}
