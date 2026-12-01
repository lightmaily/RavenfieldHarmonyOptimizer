[English](#english) | [Русский](#русский)

---

<a name="english"></a>
# Ravenfield Harmony Optimizer

A BepInEx + Harmony plugin designed to reduce CPU overhead in *Ravenfield* during large battles with heavy bot counts, squads, and vehicles.

## What It Does

* **Squad optimization (`Squad`):** throttles strategic checks and follower updates for AI squads.
* **Vehicle optimization (`Vehicle` / `ArcadeCar`):** reduces unnecessary physics work on idle/sleeping vehicles and caches wheel data.
* **Combat, navigation & audio (`Weapon`, `Pathfinding.Seeker`, `SoundBank`):** throttles distant bot weapon visual updates, rate-limits frequent pathfinding requests, and culls distant sound playback.
* **Engine tuning & diagnostics:** enables GPU Instancing on scene materials, sets frame/physics time limits, prevents repetitive error log spam, and allows dumping active components to `LogOutput.log`.

> Note: The plugin provides noticeable smoothness and stability improvements in CPU-bound scenarios, though gains remain moderate on huge maps with hundreds of actors and heavy Lua mods.

## Installation

1. Install **BepInEx 5** for *Ravenfield*.
2. Download `RavenfieldHarmonyOptimizer.dll` from the **Releases** tab (or build from source with `dotnet build -c Release`).
3. Place `RavenfieldHarmonyOptimizer.dll` into `BepInEx\plugins\`.

## Building from Source

```bash
dotnet build -c Release