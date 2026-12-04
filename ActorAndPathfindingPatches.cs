using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Lua;
using Pathfinding;
using UnityEngine;

namespace RavenfieldHarmonyOptimizer
{
    public sealed class SeekerThrottleState
    {
        public float NextAllowedPathTime;
    }

    public sealed class LuaScriptThrottleState
    {
        public float NextUpdateTime;
        public float NextFixedUpdateTime;
        public float NextLateUpdateTime;
    }

    public static class SeekerHarmonyState
    {
        private static readonly ConditionalWeakTable<Seeker, SeekerThrottleState> States =
            new ConditionalWeakTable<Seeker, SeekerThrottleState>();

        public static SeekerThrottleState Get(Seeker seeker) =>
            States.GetOrCreateValue(seeker);
    }

    public static class LuaScriptHarmonyState
    {
        private static readonly ConditionalWeakTable<ScriptedBehaviour, LuaScriptThrottleState> States =
            new ConditionalWeakTable<ScriptedBehaviour, LuaScriptThrottleState>();

        public static LuaScriptThrottleState Get(ScriptedBehaviour sb) =>
            States.GetOrCreateValue(sb);

        public static bool ShouldThrottle(ScriptedBehaviour sb)
        {
            if (sb == null || !OptimizerConfig.EnableLuaScriptThrottling.Value)
            {
                return false;
            }

            if (Input.anyKey || Input.anyKeyDown)
            {
                return false;
            }

            Camera cam = HarmonyOptimizerPlugin.MainCamera;
            if (cam == null)
            {
                return false;
            }

            float maxDist = OptimizerConfig.LuaThrottleDistance.Value;
            float distSqr = (sb.transform.position - cam.transform.position).sqrMagnitude;
            return distSqr > maxDist * maxDist;
        }
    }

    public static class AudioCullHelper
    {
        public static bool ShouldAllowWorldAudio(AudioSource source)
        {
            if (source == null || !OptimizerConfig.FixGlobalModAudioSources.Value)
            {
                return true;
            }

            if (source.ignoreListenerPause || source.GetComponentInParent<Canvas>() != null)
            {
                return true;
            }

            // Never touch properly configured 3D audio sources (vehicles, explosions, nearby gunfire)
            if (source.spatialBlend >= 0.5f)
            {
                return true;
            }

            Vector3 pos = source.transform.position;
            if (pos.sqrMagnitude < 0.01f)
            {
                return true;
            }

            Camera cam = HarmonyOptimizerPlugin.MainCamera;
            if (cam == null)
            {
                return true;
            }

            float maxDist = OptimizerConfig.SoundCullDistance.Value;
            float distSqr = (pos - cam.transform.position).sqrMagnitude;
            return distSqr <= maxDist * maxDist;
        }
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

            float interval = OptimizerConfig.PathThrottleInterval.Value;
            if (interval <= 0f)
            {
                return true;
            }

            SeekerThrottleState state = SeekerHarmonyState.Get(__instance);
            float now = Time.time;

            if (!__instance.IsDone() && now < state.NextAllowedPathTime)
            {
                return false;
            }

            state.NextAllowedPathTime = now + interval;
            return true;
        }
    }

    [HarmonyPatch(typeof(SoundBank), "PlayRandom")]
    public static class SoundBankDistanceCullPatch
    {
        public static bool Prefix(SoundBank __instance)
        {
            if (__instance == null)
            {
                return true;
            }

            Camera cam = HarmonyOptimizerPlugin.MainCamera;
            if (cam == null)
            {
                return true;
            }

            float maxDist = OptimizerConfig.SoundCullDistance.Value;
            float distSqr = (__instance.transform.position - cam.transform.position).sqrMagnitude;
            return distSqr <= maxDist * maxDist;
        }
    }

    [HarmonyPatch(typeof(AudioSource), nameof(AudioSource.Play), new System.Type[0])]
    public static class AudioSourcePlayCullPatch
    {
        public static bool Prefix(AudioSource __instance) =>
            AudioCullHelper.ShouldAllowWorldAudio(__instance);
    }

    [HarmonyPatch(typeof(ScriptedBehaviour), "Update")]
    public static class LuaScriptedBehaviourUpdateThrottlePatch
    {
        public static bool Prefix(ScriptedBehaviour __instance)
        {
            if (!LuaScriptHarmonyState.ShouldThrottle(__instance))
            {
                return true;
            }

            LuaScriptThrottleState state = LuaScriptHarmonyState.Get(__instance);
            float now = Time.time;
            if (now < state.NextUpdateTime)
            {
                return false;
            }

            state.NextUpdateTime = now + OptimizerConfig.LuaThrottleInterval.Value;
            return true;
        }
    }

    [HarmonyPatch]
    public static class LuaScriptedBehaviourFixedUpdateThrottlePatch
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(ScriptedBehaviour), "FixedUpdate");

        private static bool Prepare() =>
            TargetMethod() != null;

        public static bool Prefix(ScriptedBehaviour __instance)
        {
            if (!OptimizerConfig.ThrottleLuaFixedAndLateUpdate.Value ||
                !LuaScriptHarmonyState.ShouldThrottle(__instance))
            {
                return true;
            }

            LuaScriptThrottleState state = LuaScriptHarmonyState.Get(__instance);
            float now = Time.fixedTime;
            if (now < state.NextFixedUpdateTime)
            {
                return false;
            }

            state.NextFixedUpdateTime = now + OptimizerConfig.LuaThrottleInterval.Value;
            return true;
        }
    }

    [HarmonyPatch]
    public static class LuaScriptedBehaviourLateUpdateThrottlePatch
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(ScriptedBehaviour), "LateUpdate");

        private static bool Prepare() =>
            TargetMethod() != null;

        public static bool Prefix(ScriptedBehaviour __instance)
        {
            if (!OptimizerConfig.ThrottleLuaFixedAndLateUpdate.Value ||
                !LuaScriptHarmonyState.ShouldThrottle(__instance))
            {
                return true;
            }

            LuaScriptThrottleState state = LuaScriptHarmonyState.Get(__instance);
            float now = Time.time;
            if (now < state.NextLateUpdateTime)
            {
                return false;
            }

            state.NextLateUpdateTime = now + OptimizerConfig.LuaThrottleInterval.Value;
            return true;
        }
    }
}
