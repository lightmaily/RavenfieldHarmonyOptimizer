using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;

namespace RavenfieldHarmonyOptimizer
{
    public sealed class VehiclePerfState
    {
        public float NextAudioMixTime;
        public float NextIdleCheckTime;
        public int CachedFixedFrame = -1;
        public int CachedGroundedWheels;
        public float CachedMaxSuspensionLoad;
        public Vector3 CachedWheelForce;
    }

    public static class VehicleHarmonyState
    {
        private static readonly ConditionalWeakTable<Vehicle, VehiclePerfState> States =
            new ConditionalWeakTable<Vehicle, VehiclePerfState>();

        public static VehiclePerfState Get(Vehicle vehicle) =>
            States.GetOrCreateValue(vehicle);
    }

    [HarmonyPatch(typeof(Vehicle), "Update")]
    public static class VehicleUpdateAudioThrottlePatch
    {
        public static bool Prefix(Vehicle __instance)
        {
            if (__instance == null || __instance.dead || __instance.playerIsInside)
            {
                return true;
            }

            VehiclePerfState state = VehicleHarmonyState.Get(__instance);
            float now = Time.unscaledTime;
            if (now < state.NextAudioMixTime)
            {
                return true;
            }

            state.NextAudioMixTime = now + 0.12f;
            AudioMixerGroup group = GameManager.GetSoundOutputGroupVehicle(
                __instance.playerDistance,
                __instance.playerIsInside,
                __instance.canSeePlayer);

            if (__instance.engine != null)
            {
                if (__instance.engine.audio != null && __instance.engine.audio.outputAudioMixerGroup != group)
                {
                    __instance.engine.audio.outputAudioMixerGroup = group;
                }
                if (__instance.engine.throttleAudioSource != null &&
                    __instance.engine.throttleAudioSource.outputAudioMixerGroup != group)
                {
                    __instance.engine.throttleAudioSource.outputAudioMixerGroup = group;
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Vehicle), "FixedUpdate")]
    public static class VehicleFixedUpdateSkipIdlePatch
    {
        public static bool Prefix(Vehicle __instance)
        {
            if (__instance == null || __instance.dead || __instance.playerIsInside)
            {
                return true;
            }

            Rigidbody rb = __instance.rigidbody;
            if (rb == null)
            {
                return true;
            }

            if (!__instance.burning && rb.IsSleeping() && rb.velocity.sqrMagnitude < 0.01f)
            {
                VehiclePerfState state = VehicleHarmonyState.Get(__instance);
                float now = Time.fixedTime;
                if (now < state.NextIdleCheckTime)
                {
                    return false;
                }
                state.NextIdleCheckTime = now + 0.25f;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(ArcadeCar), "FixedUpdate")]
    public static class ArcadeCarWheelsCachePatch
    {
        public static void Prefix(ArcadeCar __instance)
        {
            if (__instance == null || __instance.dead || __instance.wheels == null)
            {
                return;
            }

            VehiclePerfState state = VehicleHarmonyState.Get(__instance);
            int frame = Time.frameCount;
            if (state.CachedFixedFrame == frame)
            {
                return;
            }

            state.CachedFixedFrame = frame;
            int grounded = 0;
            float maxLoad = 0f;
            Vector3 totalForce = Vector3.zero;

            List<CarWheel> wheels = __instance.wheels;
            for (int i = 0; i < wheels.Count; i++)
            {
                CarWheel w = wheels[i];
                if (w == null) continue;

                if (w.isTouchingGround)
                {
                    grounded++;
                    totalForce += w.acceleration;
                }

                if (w.suspensionLoad > maxLoad)
                {
                    maxLoad = w.suspensionLoad;
                }
            }

            state.CachedGroundedWheels = grounded;
            state.CachedMaxSuspensionLoad = maxLoad;
            state.CachedWheelForce = totalForce;
        }
    }
}
