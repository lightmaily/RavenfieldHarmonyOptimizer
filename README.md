[English](#en) | [Русский](#ru)



---



<a id="en"></a>

# Ravenfield Harmony Optimizer



A BepInEx + Harmony plugin designed to reduce CPU overhead in *Ravenfield* during large battles with heavy bot counts, squads, and vehicles.



## What It Does



* **Squad optimization (`Squad`):** throttles strategic checks and follower updates for AI squads.

* **Vehicle optimization (`Vehicle` / `ArcadeCar`):** reduces unnecessary physics work on idle/sleeping vehicles and caches wheel data.

* **Combat, navigation & Lua mods (`Weapon`, `Pathfinding.Seeker`, `Lua.ScriptedBehaviour`):** throttles distant bot weapon visual updates, rate-limits frequent pathfinding requests, and throttles distant Lua script updates while pausing throttling when keys are pressed so hotkeys and mutator menus remain responsive.

* **Audio culling (`SoundBank`, `AudioSource`):** culls distant 2D audio playback while preserving 3D audio for nearby gunfire, vehicles, and explosions.

* **Engine tuning & diagnostics:** enables GPU Instancing on scene materials, sets frame/physics time limits, maintains balanced LOD/particle settings, prevents repetitive error log spam, and allows dumping active components to `LogOutput.log`.



## Requirements & Downloads



1. **BepInEx 5** (x64 release for Windows): download from the official repository — [BepInEx Releases on GitHub](https://github.com/BepInEx/BepInEx/releases).

2. **Plugin DLL (`RavenfieldHarmonyOptimizer.dll`):** download from the [Releases](https://github.com/lightmaily/RavenfieldHarmonyOptimizer/releases) tab of this repository or build it from source.



## Installation



1. Install **BepInEx 5** into your *Ravenfield* game folder and launch the game once so BepInEx generates its folders.

2. Download `RavenfieldHarmonyOptimizer.dll` from **Releases**.

3. Place `RavenfieldHarmonyOptimizer.dll` into `Ravenfield\BepInEx\plugins\`.



## When It May Not Work or Help Much



* **Missing or wrong BepInEx version:** the plugin targets **BepInEx 5**; without it or with the DLL placed outside `BepInEx\plugins\`, the mod will not load.

* **Missing game installation or mismatched build:** Ravenfield must be installed locally; custom, outdated, or modified game builds (`Assembly-CSharp.dll`, `AstarPathfindingProject.dll`) may alter internal methods and break individual patches.

* **Game version / assembly mismatch:** major *Ravenfield* updates or modified game assemblies (`Assembly-CSharp.dll`, `AstarPathfindingProject.dll`) can change internal methods and prevent specific Harmony patches from applying.

* **Mod and Lua conflicts:** heavy Lua scripts, mutators, or other BepInEx plugins that alter AI, vehicles, or audio can override behavior or add their own frame cost.

* **GPU or extreme scale bottlenecks:** FPS gains remain moderate on huge maps with hundreds of actors, thousands of cover points, heavy custom mods, or when performance is limited by graphics settings and GPU load rather than CPU logic.



## Building from Source



```bash

dotnet build -c Release

```



The compiled DLL will be generated at `bin\Release\net472\RavenfieldHarmonyOptimizer.dll`.



---



<a id="ru"></a>

# Ravenfield Harmony Optimizer



BepInEx-плагин на базе Harmony для снижения CPU-нагрузки в *Ravenfield* при большом количестве ботов, отрядов и техники.



## Что делает плагин



* **Оптимизация отрядов (`Squad`):** прореживает стратегические проверки и обновление ведомых для ИИ-отрядов.

* **Оптимизация техники (`Vehicle` / `ArcadeCar`):** снижает лишнюю физическую активность у неподвижной/спящей техники и кэширует данные колёс.

* **Бой, навигация и Lua-моды (`Weapon`, `Pathfinding.Seeker`, `Lua.ScriptedBehaviour`):** прореживает визуальные обновления оружия у ботов вдали от камеры, ограничивает частые запросы поиска пути и троттлит дальние Lua-скрипты, временно отключая троттлинг при нажатии клавиш, чтобы хоткеи и меню мутаторов срабатывали без пропусков.

* **Фильтрация звука (`SoundBank`, `AudioSource`):** отсекает лишние дальние 2D-звуки, сохраняя слышимость 3D-взрывов, техники и близких выстрелов.

* **Тюнинг движка и диагностика:** включает GPU Instancing на материалах при загрузке сцен, задаёт лимиты времени кадра/физики, защищает лог от спама повторяющихся ошибок и позволяет снять дамп активных компонентов в `LogOutput.log`.



## Нужные компоненты и ссылки для скачивания



1. **BepInEx 5** (сборка x64 для Windows): скачайте на официальной странице — [BepInEx Releases на GitHub](https://github.com/BepInEx/BepInEx/releases).

2. **Файл плагина (`RavenfieldHarmonyOptimizer.dll`):** скачайте во вкладке [Releases](https://github.com/lightmaily/RavenfieldHarmonyOptimizer/releases) этого репозитория или соберите из исходников.



## Установка



1. Установите **BepInEx 5** в папку с *Ravenfield* и один раз запустите игру, чтобы создались рабочие папки.

2. Скачайте `RavenfieldHarmonyOptimizer.dll` из раздела **Releases**.

3. Поместите `RavenfieldHarmonyOptimizer.dll` в `Ravenfield\BepInEx\plugins\`.



## В каких случаях может не работать или дать слабый эффект



* **Не установлен BepInEx 5 или неверный путь:** плагин рассчитан на **BepInEx 5**; если файл лежит не в `BepInEx\plugins\`, он не загрузится.

* **Нет установленной игры или другая сборка:** сама игра Ravenfield должна быть установлена на ПК; на устаревших, кастомных или изменённых сборках (`Assembly-CSharp.dll`, `AstarPathfindingProject.dll`) внутренняя структура методов может отличаться, из-за чего часть патчей не сработает.

* **Несовпадение версии игры / сборок:** после обновлений *Ravenfield* или при изменённых игровых библиотеках (`Assembly-CSharp.dll`, `AstarPathfindingProject.dll`) сигнатуры методов могут измениться, из-за чего часть патчей не применится.

* **Конфликты с модами и Lua-скриптами:** тяжёлые Lua-моды, мутаторы или другие плагины, меняющие логику ботов, техники или звука, могут конфликтовать либо сами создавать основную нагрузку на кадр.

* **Упор в видеокарту или сверхбольшой масштаб:** на гигантских картах с сотнями ботов, тысячами точек укрытий и обилием модов прирост будет умеренным, а если упор идёт в графику/GPU, снижение числа ботов и настроек графики даст больший эффект.



## Сборка из исходников



```bash

dotnet build -c Release

```



Готовая библиотека появится в `bin\Release\net472\RavenfieldHarmonyOptimizer.dll`.
