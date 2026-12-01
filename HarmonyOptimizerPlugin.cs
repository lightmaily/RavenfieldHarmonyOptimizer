using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace RavenfieldHarmonyOptimizer
{
    [BepInPlugin("com.custom.ravenfield.harmonyoptimizer", "Ravenfield Harmony Optimizer", "1.7.1")]
    public class HarmonyOptimizerPlugin : BaseUnityPlugin
    {
        private bool _isCleaning = false;
        private float _cleanupTimer = 0f;
        private const int TargetFpsCap = 120;

        private void Awake()
        {
            ApplyRuntimeTuning();

            var harmony = new Harmony("com.custom.ravenfield.harmonyoptimizer");
            harmony.PatchAll();

            SceneManager.sceneLoaded += OnSceneLoaded;
            Logger.LogInfo("[HarmonyOptimizer 1.7.1] Loaded.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                DumpSceneDiagnostics();
            }

            _cleanupTimer += Time.unscaledDeltaTime;
            if (_cleanupTimer >= 8f)
            {
                _cleanupTimer = 0f;
                TrimExcessParticles();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyRuntimeTuning();
            ApplyGpuInstancing();
            FindCachePatches.ClearCache();
            LogSpamShieldPatches.ResetCounts();

            if (!_isCleaning)
            {
                StartCoroutine(UnloadUnusedRoutine(scene.name));
            }
        }

        private void ApplyRuntimeTuning()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFpsCap;

            if (GarbageCollector.isIncremental)
            {
                GarbageCollector.incrementalTimeSliceNanoseconds = 2_500_000;
            }

            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = 9216f;
            QualitySettings.streamingMipmapsMaxLevelReduction = 0;

            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowDistance = 160f;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.lodBias = 1.0f;
            QualitySettings.particleRaycastBudget = 48;
            QualitySettings.softParticles = false;

            QualitySettings.asyncUploadTimeSlice = 4;
            QualitySettings.asyncUploadBufferSize = 32;

            Time.fixedDeltaTime = 0.025f;
            Time.maximumDeltaTime = 0.05f;
        }

        private void TrimExcessParticles()
        {
            ParticleSystem[] systems = FindObjectsOfType<ParticleSystem>();
            for (int i = 0; i < systems.Length; i++)
            {
                var ps = systems[i];
                if (ps != null)
                {
                    var main = ps.main;
                    if (main.maxParticles > 60)
                    {
                        main.maxParticles = 60;
                    }
                }
            }
        }

        private void DumpSceneDiagnostics()
        {
            MonoBehaviour[] behaviours = FindObjectsOfType<MonoBehaviour>();
            var grouped = behaviours
                .Where(b => b != null && b.enabled && b.gameObject.activeInHierarchy)
                .GroupBy(b => b.GetType().FullName)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(15)
                .ToList();

            int fps = Time.smoothDeltaTime > 0.0001f ? Mathf.RoundToInt(1f / Time.smoothDeltaTime) : 0;
            Logger.LogInfo($"[HarmonyOptimizer F8 Dump] Active MonoBehaviours: {behaviours.Length}, FPS: {fps}");
            foreach (var item in grouped)
            {
                Logger.LogInfo($"   {item.Count,4}x | {item.Type}");
            }
        }

        private void ApplyGpuInstancing()
        {
            Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
            int enabledCount = 0;

            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (mat != null && !mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    enabledCount++;
                }
            }

            Logger.LogInfo($"[HarmonyOptimizer] GPU Instancing enabled on {enabledCount} materials.");
        }

        private IEnumerator UnloadUnusedRoutine(string sceneName)
        {
            _isCleaning = true;
            yield return null;

            long beforeMb = System.GC.GetTotalMemory(false) / (1024 * 1024);

            AsyncOperation unloadOp = Resources.UnloadUnusedAssets();
            while (!unloadOp.isDone)
            {
                yield return null;
            }

            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();

            long afterMb = System.GC.GetTotalMemory(false) / (1024 * 1024);
            Logger.LogInfo($"[HarmonyOptimizer @ {sceneName}] Managed RAM: {beforeMb} MB -> {afterMb} MB");

            _isCleaning = false;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    public static class LogSpamShieldPatches
    {
        private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        private const int MaxRepeats = 2;

        public static void ResetCounts() => Counts.Clear();

        public static bool ShouldAllow(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string key = text.Length > 65 ? text.Substring(0, 65) : text;

            if (Counts.TryGetValue(key, out int count))
            {
                if (count >= MaxRepeats) return false;
                Counts[key] = count + 1;
            }
            else
            {
                Counts[key] = 1;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Debug), nameof(Debug.LogError), new[] { typeof(object) })]
    public static class LogErrorPatch1
    {
        public static bool Prefix(object message) => message != null && LogSpamShieldPatches.ShouldAllow(message.ToString());
    }

    [HarmonyPatch(typeof(Debug), nameof(Debug.LogError), new[] { typeof(object), typeof(UnityEngine.Object) })]
    public static class LogErrorPatch2
    {
        public static bool Prefix(object message) => message != null && LogSpamShieldPatches.ShouldAllow(message.ToString());
    }

    [HarmonyPatch(typeof(Debug), nameof(Debug.LogException), new[] { typeof(Exception) })]
    public static class LogExceptionPatch1
    {
        public static bool Prefix(Exception exception) => exception != null && LogSpamShieldPatches.ShouldAllow(exception.Message);
    }

    [HarmonyPatch(typeof(Debug), nameof(Debug.LogException), new[] { typeof(Exception), typeof(UnityEngine.Object) })]
    public static class LogExceptionPatch2
    {
        public static bool Prefix(Exception exception) => exception != null && LogSpamShieldPatches.ShouldAllow(exception.Message);
    }

    [HarmonyPatch(typeof(GameObject), nameof(GameObject.Find), new[] { typeof(string) })]
    public static class FindCachePatches
    {
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        public static void ClearCache() => Cache.Clear();

        public static bool Prefix(string name, ref GameObject __result)
        {
            if (string.IsNullOrEmpty(name)) return true;

            if (Cache.TryGetValue(name, out GameObject found))
            {
                if (found != null)
                {
                    __result = found;
                    return false;
                }
                Cache.Remove(name);
            }
            return true;
        }

        public static void Postfix(string name, GameObject __result)
        {
            if (__result != null && !string.IsNullOrEmpty(name))
            {
                Cache[name] = __result;
            }
        }
    }
}
