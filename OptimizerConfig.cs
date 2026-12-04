using BepInEx.Configuration;

namespace RavenfieldHarmonyOptimizer
{
    public static class OptimizerConfig
    {
        public static ConfigEntry<int> TargetFpsCap;
        public static ConfigEntry<bool> DebugLogging;
        public static ConfigEntry<int> LogSpamMaxRepeats;
        public static ConfigEntry<float> StreamingMipmapsMemoryBudget;

        public static ConfigEntry<int> GcThresholdMb;
        public static ConfigEntry<bool> ForceGcOnThreshold;
        public static ConfigEntry<int> MaxParticlesPerSystem;
        public static ConfigEntry<float> ParticleTrimInterval;

        public static ConfigEntry<float> SquadAiInterval;
        public static ConfigEntry<float> SquadPlayerInterval;
        public static ConfigEntry<float> SquadFollowerInterval;

        public static ConfigEntry<bool> ThrottleEmptyVehicles;
        public static ConfigEntry<float> EmptyVehicleFixedInterval;

        public static ConfigEntry<float> BotWeaponVisualDistance;
        public static ConfigEntry<float> BotWeaponVisualInterval;
        public static ConfigEntry<float> SoundCullDistance;
        public static ConfigEntry<bool> FixGlobalModAudioSources;
        public static ConfigEntry<float> PathThrottleInterval;

        public static ConfigEntry<bool> EnableLuaScriptThrottling;
        public static ConfigEntry<bool> ThrottleLuaFixedAndLateUpdate;
        public static ConfigEntry<float> LuaThrottleDistance;
        public static ConfigEntry<float> LuaThrottleInterval;

        public static void Bind(ConfigFile config)
        {
            TargetFpsCap = config.Bind("General", "TargetFpsCap", 120,
                "Target FPS cap (-1 for unlimited).");
            DebugLogging = config.Bind("General", "DebugLogging", false,
                "Enable verbose scene/RAM/GPU instancing logs.");
            LogSpamMaxRepeats = config.Bind("General", "LogSpamMaxRepeats", 2,
                "Maximum repeated identical error/exception logs per scene.");
            StreamingMipmapsMemoryBudget = config.Bind("General", "StreamingMipmapsMemoryBudget", 4096f,
                "Texture streaming memory budget in MB (4096 recommended for 16 GB RAM).");

            GcThresholdMb = config.Bind("Memory", "GcThresholdMb", 500,
                "Managed RAM threshold (MB) above which GC.Collect runs on scene change.");
            ForceGcOnThreshold = config.Bind("Memory", "ForceGcOnThreshold", true,
                "Run GC.Collect when Managed RAM exceeds GcThresholdMb during scene transitions.");
            MaxParticlesPerSystem = config.Bind("Memory", "MaxParticlesPerSystem", 150,
                "Cap maxParticles on active ParticleSystems (150 preserves rocket smoke trails).");
            ParticleTrimInterval = config.Bind("Memory", "ParticleTrimInterval", 15f,
                "Seconds between periodic ParticleSystem caps.");

            SquadAiInterval = config.Bind("CPU.Squad", "SquadAiInterval", 0.45f,
                "Update interval (seconds) for AI-only squads.");
            SquadPlayerInterval = config.Bind("CPU.Squad", "SquadPlayerInterval", 0.10f,
                "Update interval (seconds) for the player's squad.");
            SquadFollowerInterval = config.Bind("CPU.Squad", "SquadFollowerInterval", 0.18f,
                "UpdateFollowers interval (seconds) for AI-only squads.");

            ThrottleEmptyVehicles = config.Bind("CPU.Vehicles", "ThrottleEmptyVehicles", true,
                "Throttle FixedUpdate on empty, stationary, non-burning vehicles.");
            EmptyVehicleFixedInterval = config.Bind("CPU.Vehicles", "EmptyVehicleFixedInterval", 0.25f,
                "FixedUpdate interval (seconds) for empty stationary vehicles.");

            BotWeaponVisualDistance = config.Bind("CPU.Combat", "BotWeaponVisualDistance", 50f,
                "Distance (meters) beyond which bot Weapon.Update is throttled.");
            BotWeaponVisualInterval = config.Bind("CPU.Combat", "BotWeaponVisualInterval", 0.16f,
                "Update interval (seconds) for distant bot weapons.");
            SoundCullDistance = config.Bind("CPU.Audio", "SoundCullDistance", 250f,
                "Distance (meters) beyond which distant 2D AudioSource and SoundBank calls are culled.");
            FixGlobalModAudioSources = config.Bind("CPU.Audio", "FixGlobalModAudioSources", true,
                "Cull distant 2D AudioSource Play calls without muting 3D explosions, vehicles, or nearby gunfire.");
            PathThrottleInterval = config.Bind("CPU.Pathfinding", "PathThrottleInterval", 0.25f,
                "Minimum interval (seconds) between pending Seeker.StartPath calls.");

            EnableLuaScriptThrottling = config.Bind("CPU.LuaMods", "EnableLuaScriptThrottling", true,
                "Throttle Update() on distant mod Lua.ScriptedBehaviour instances.");
            ThrottleLuaFixedAndLateUpdate = config.Bind("CPU.LuaMods", "ThrottleLuaFixedAndLateUpdate", false,
                "Also throttle FixedUpdate() and LateUpdate() on distant mod Lua.ScriptedBehaviour instances.");
            LuaThrottleDistance = config.Bind("CPU.LuaMods", "LuaThrottleDistance", 160f,
                "Distance (meters) beyond which mod Lua.ScriptedBehaviour methods are throttled.");
            LuaThrottleInterval = config.Bind("CPU.LuaMods", "LuaThrottleInterval", 0.12f,
                "Execution interval (seconds) for distant mod Lua.ScriptedBehaviour instances.");
        }
    }
}
