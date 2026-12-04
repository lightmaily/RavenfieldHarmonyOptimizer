using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace RavenfieldHarmonyOptimizer
{
    [BepInPlugin("com.custom.ravenfield.harmonyoptimizer", "Ravenfield Harmony Optimizer", "1.9.3")]
    public class HarmonyOptimizerPlugin : BaseUnityPlugin
    {
        private bool _isCleaning;
        private float _cleanupTimer;
        private float _nextDumpAllowedTime;

        private static Camera _cachedMainCamera;
        private static readonly HashSet<int> ProcessedMaterialIds = new HashSet<int>();
        private static readonly Dictionary<string, int> DiagnosticCounts = new Dictionary<string, int>(128);
        private static readonly List<KeyValuePair<string, int>> DiagnosticSortBuffer = new List<KeyValuePair<string, int>>(128);

        public static Camera MainCamera
        {
            get
            {
                if (_cachedMainCamera == null || !_cachedMainCamera.isActiveAndEnabled)
                {
                    _cachedMainCamera = Camera.main;
                }
                return _cachedMainCamera;
            }
        }

        private void Awake()
        {
            OptimizerConfig.Bind(Config);
            ApplyRuntimeTuning();

            var harmony = new Harmony("com.custom.ravenfield.harmonyoptimizer");
            harmony.PatchAll();

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Logger.LogInfo("[HarmonyOptimizer 1.9.3] Loaded.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8) && Time.unscaledTime >= _nextDumpAllowedTime)
            {
                _nextDumpAllowedTime = Time.unscaledTime + 2.0f;
                DumpSceneDiagnostics();
            }

            float interval = OptimizerConfig.ParticleTrimInterval.Value;
            if (interval > 0f)
            {
                _cleanupTimer += Time.unscaledDeltaTime;
                if (_cleanupTimer >= interval)
                {
                    _cleanupTimer = 0f;
                    TrimExcessParticles();
                }
            }
        }

        private void OnSceneUnloaded(Scene scene)
        {
            _cachedMainCamera = null;
            FindCachePatches.ClearCache();
            LogSpamShieldPatches.ResetCounts();

            if (ProcessedMaterialIds.Count > 8192)
            {
                ProcessedMaterialIds.Clear();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _cachedMainCamera = Camera.main;
            ApplyRuntimeTuning();
            ApplyGpuInstancing();
            TrimExcessParticles();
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
            Application.targetFrameRate = OptimizerConfig.TargetFpsCap.Value;

            if (GarbageCollector.isIncremental)
            {
                GarbageCollector.incrementalTimeSliceNanoseconds = 2_500_000;
            }

            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = OptimizerConfig.StreamingMipmapsMemoryBudget.Value;
            QualitySettings.streamingMipmapsMaxLevelReduction = 0;

            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowDistance = 150f;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.lodBias = 2.0f;
            QualitySettings.particleRaycastBudget = 48;
            QualitySettings.softParticles = false;

            QualitySettings.asyncUploadTimeSlice = 4;
            QualitySettings.asyncUploadBufferSize = 32;

            Time.fixedDeltaTime = 0.025f;
            Time.maximumDeltaTime = 0.05f;
        }

        private void TrimExcessParticles()
        {
            int cap = OptimizerConfig.MaxParticlesPerSystem.Value;
            if (cap <= 0) return;

            ParticleSystem[] systems = FindObjectsOfType<ParticleSystem>();
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null) continue;

                var main = ps.main;
                if (main.maxParticles > cap)
                {
                    main.maxParticles = cap;
                }
            }
        }

        private void DumpSceneDiagnostics()
        {
            MonoBehaviour[] behaviours = FindObjectsOfType<MonoBehaviour>();
            DiagnosticCounts.Clear();
            DiagnosticSortBuffer.Clear();

            int activeCount = 0;
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour b = behaviours[i];
                if (b == null || !b.enabled || !b.gameObject.activeInHierarchy) continue;

                activeCount++;
                string typeName = b.GetType().FullName ?? b.GetType().Name;
                if (DiagnosticCounts.TryGetValue(typeName, out int c))
                {
                    DiagnosticCounts[typeName] = c + 1;
                }
                else
                {
                    DiagnosticCounts[typeName] = 1;
                }
            }

            foreach (var kvp in DiagnosticCounts)
            {
                DiagnosticSortBuffer.Add(kvp);
            }
            DiagnosticSortBuffer.Sort((a, b) => b.Value.CompareTo(a.Value));

            int fps = Time.smoothDeltaTime > 0.0001f ? Mathf.RoundToInt(1f / Time.smoothDeltaTime) : 0;
            Logger.LogInfo($"[HarmonyOptimizer F8 Dump] Total: {behaviours.Length}, Active: {activeCount}, FPS: {fps}");

            int limit = Mathf.Min(15, DiagnosticSortBuffer.Count);
            for (int i = 0; i < limit; i++)
            {
                var item = DiagnosticSortBuffer[i];
                Logger.LogInfo($"   {item.Value,4}x | {item.Key}");
            }
        }

        private void ApplyGpuInstancing()
        {
            Material[] materials = Resources.FindObjectsOfTypeAll<Material>();
            int enabledCount = 0;

            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (mat == null) continue;

                int id = mat.GetInstanceID();
                if (!ProcessedMaterialIds.Add(id)) continue;

                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    enabledCount++;
                }
            }

            if (OptimizerConfig.DebugLogging.Value && enabledCount > 0)
            {
                Logger.LogInfo($"[HarmonyOptimizer] GPU Instancing enabled on {enabledCount} new materials.");
            }
        }

        private IEnumerator UnloadUnusedRoutine(string sceneName)
        {
            _isCleaning = true;
            yield return null;

            long beforeMb = GC.GetTotalMemory(false) / (1024 * 1024);

            AsyncOperation unloadOp = Resources.UnloadUnusedAssets();
            while (!unloadOp.isDone)
            {
                yield return null;
            }

            long afterUnloadMb = GC.GetTotalMemory(false) / (1024 * 1024);
            bool didCollect = false;

            if (OptimizerConfig.ForceGcOnThreshold.Value && afterUnloadMb >= OptimizerConfig.GcThresholdMb.Value)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                didCollect = true;
            }

            long finalMb = GC.GetTotalMemory(false) / (1024 * 1024);
            if (OptimizerConfig.DebugLogging.Value || didCollect)
            {
                Logger.LogInfo($"[HarmonyOptimizer @ {sceneName}] Managed RAM: {beforeMb} MB -> {finalMb} MB (GC: {didCollect})");
            }

            _isCleaning = false;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }
    }

    public static class LogSpamShieldPatches
    {
        private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>(128);
        private const int MaxDictionarySize = 512;

        public static void ResetCounts() => Counts.Clear();

        public static bool ShouldAllow(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            int maxRepeats = OptimizerConfig.LogSpamMaxRepeats.Value;
            if (maxRepeats <= 0) return false;

            string key = text.Length > 65 ? text.Substring(0, 65) : text;

            if (Counts.TryGetValue(key, out int count))
            {
                if (count >= maxRepeats) return false;
                Counts[key] = count + 1;
            }
            else
            {
                if (Counts.Count >= MaxDictionarySize)
                {
                    Counts.Clear();
                }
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
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>(128);
        private const int MaxCacheEntries = 512;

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
                if (Cache.Count >= MaxCacheEntries)
                {
                    Cache.Clear();
                }
                Cache[name] = __result;
            }
        }
    }
}
