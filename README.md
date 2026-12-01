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
```
The compiled DLL will be generated at `bin\Release\net472\RavenfieldHarmonyOptimizer.dll`.

<a id="ru"></a>
# Ravenfield Harmony Optimizer

BepInEx-плагин на базе Harmony для снижения CPU-нагрузки в *Ravenfield* при большом количестве ботов, отрядов и техники.

## Что делает плагин

* **Оптимизация отрядов (`Squad`):** прореживает стратегические проверки и обновление ведомых для ИИ-отрядов.
* **Оптимизация техники (`Vehicle` / `ArcadeCar`):** снижает лишнюю физическую активность у неподвижной/спящей техники и кэширует данные колёс.
* **Бой, навигация и звук (`Weapon`, `Pathfinding.Seeker`, `SoundBank`):** прореживает визуальные обновления оружия у ботов вдали от камеры, ограничивает частые повторные запросы поиска пути и отсекает лишние дальние звуки.
* **Тюнинг движка и диагностика:** включает GPU Instancing на материалах при загрузке сцен, задаёт лимиты времени кадра/физики, защищает лог от спама повторяющихся ошибок и позволяет снять дамп активных компонентов в `LogOutput.log`.

> Примечание: плагин даёт заметную прибавку в стабильности и плавности в CPU-bound сценах, но на огромных картах с сотнями ботов и множеством тяжёлых Lua-модов прирост остаётся умеренным.

## Установка

1. Установите **BepInEx 5** для *Ravenfield*.
2. Скачайте `RavenfieldHarmonyOptimizer.dll` со страницы **Releases** (или соберите проект сами через `dotnet build -c Release`).
3. Поместите `RavenfieldHarmonyOptimizer.dll` в папку `BepInEx\plugins\`.

## Сборка из исходников

```bash
dotnet build -c Release
```

Готовая библиотека появится в `bin\Release\net472\RavenfieldHarmonyOptimizer.dll`.