# Beatitude architecture

## Current runtime

Use [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) and [manifest.json](../Packages/manifest.json) to reproduce the development environment. This revision uses Unity 6000.6.10f1, URP 17.6.0, Input System 1.20.1, VContainer 1.19.0, MessagePipe 1.8.2 and UniTask 2.5.11. The active Sanctuary interface uses UI Toolkit. Its UXML and USS live in `Assets/_Project/Resources/Sanctuary`.

### Ownership

| Area | Entry points and responsibilities |
|---|---|
| Core | Pure C# maze generation, routes, scoring, adaptive difficulty, race clock, ghost encoding and procedural sound. Keep Unity types out of this assembly. |
| Infrastructure | `ProjectLifetimeScope` registers services, MessagePipe brokers and state transitions. Boot awaits load and campaign preparation before applying settings. The results transition awaits persistence. |
| Systems | `LocalSaveService` owns local generations. `MigrationService` validates the journey model. `ProgressionService` tracks campaign records. `JourneyClient` handles optional server transfers. |
| Gameplay | `JourneyPlan` selects the mode and board. `GameplaySessionRunner` connects the input, player, level, renderer, adaptive engine and race. `MazeRace` handles recording, replay and personal bests. |
| UI | `SanctuaryView` handles screen changes and controls. `RunPresenter` owns the HUD, results and post-run navigation. `PracticePanel` handles checkpoint actions. `RunReview` controls replay playback and section selection. `TiltPreview` draws calibrated input. |
| Audio | `MusicParameterController` consumes gameplay events. `SanctuaryChimes` plays the built-in procedural score and pearl effects. The optional live FMOD integration uses separate event mappings. |

Assembly definition files under `Assets/_Project` specify compile-time dependencies. See [the input pipeline](GyroPipeline.md) for sensor conventions and [the playtest guide](PLAYTEST.md) for current checks.

### Simulation and presentation

`GameplaySessionRunner.FixedTick` advances the level clock, mechanisms and player in order. Each tick is 20 ms. Crossing the arch records the final position once with the integer completion tick. New personal bests store the clock version and tick count alongside seconds. Legacy runs keep their original duration. The renderer interpolates the visible marble and ghost between ticks. Collision detection, scoring and recording use simulation state.

The direct route sets Compass par. When all crystals are collected, efficiency uses the shortest legal collection route, including one-use portals and plate state. Holding a wall suppresses extra impact events. Tangential speed controls a separate continuous sound.

### Mobile feedback

`HapticFeedbackService` receives new wall impacts, pickups and finishes through MessagePipe. It ignores impacts below 0.75, uses 1.5 and 4 as the medium and heavy thresholds, and spaces wall feedback by at least 250 ms. A pickup or finish can still play during that interval. The Haptics switch gates requests before native dispatch.

On Android, `MobileHaptics` uses [view feedback](https://developer.android.com/develop/ui/views/haptics/haptic-feedback) on the current window through [Unity's Android UI thread](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Android.AndroidApplication.InvokeOnUIThread.html). The four [feedback constants](https://developer.android.com/reference/android/view/HapticFeedbackConstants) are clock tick, virtual key, long press and confirmation. Android versions below API 30 use context click for confirmation. The OS controls the physical effect and can suppress it.

On iOS, the iOS-only `BeatitudeHaptics.mm` plug-in caches [impact generators](https://developer.apple.com/documentation/uikit/uiimpactfeedbackgenerator) on the main queue and sends a [success notification](https://developer.apple.com/documentation/uikit/uinotificationfeedbackgenerator) at the arch. The C entry point accepts the integer values of `HapticIntensity` from zero through three. Keep the managed enum and native mapping in sync. The Editor and desktop builds skip native dispatch.

### Music and shared tiles

The procedural score tracks revealed notes and Garden plate state from the existing arrival, pickup, gate and completion cues. The audio callback plays the island answer on its own beat clock. A biome clear unlocks the theme through `Mastery.Biomes`. The player can copy it to the eight composer pads without a new save field. No audio callback changes gameplay state.

`MazeFeatures.HasFloorMarker` tells both the isometric renderer and the map when to offset a crystal. The original cell remains authoritative for collisions, route planning, challenge codes and replay.

### Practice and replay review

`JourneyPlan` binds a `PracticeSession` after the player and board are ready. Marking a checkpoint cancels recording and ghost playback for that attempt. A practice finish bypasses campaign and daily progress, best times, mastery, difficulty updates and the results save. A retry from results reuses the loaded grid. Restart, menu exit and a different board invalidate the session.

`LevelController` snapshots ticks, moves, current cell, par, physics, combo, pickups, portals, gate, wind and bridge state. Restoring changes the graph in place and refreshes the player, visible pickups, HUD and musical layers. It suppresses duplicate pickup events and clears hints and the trail. The sound playback cursor and Void exploration history remain live. No checkpoint enters a save or a ghost.

`ReplayCoach` uses first visits to direct-route cells in increasing order in both recordings. It skips missing cells and avoids inferring visits between samples. Up to four sections share the exact start and finish times. Each section includes detours. A time loss must exceed two sample intervals at 12 Hz to become the suggested section. With no such loss the longest section takes priority. Without a usable interior marker the replay retains its ordinary timeline.

### Readability and rendering

Optional `largerText` and `highContrast` booleans in version 2 settings default to false. USS classes on the shell update as the player changes the controls. On resume a contrast change rebuilds the floor and wall meshes from a copy of the biome palette, preserving the board and active mechanisms.

`BoardEffects` reuses triangle indices and normals until the topology or rain batch changes. With Reduce Motion enabled the upload runs only after invalidation, such as a changed hint path, portal use or a new wind direction. The Profiler marker is `Beatitude.BoardEffects.Upload`.

### Authored gardens

`GardenBoard` defines a 5×5 to 12×12 square with two banks and a single bridge. The start and at least one crystal live on the south bank. The arch lives on the north bank. Up to five crystals, an optional south switch and one sliding wall can be placed. `GardenDesigner` edits copies of Garden Duet, Reed Court and Bell Garden or a blank board. **Add to Challenges** saves a single optional `Resources/Sanctuary/Workshop.txt` asset.

The unranked text format is `BG1|size|start|exit|bridgeColumn|switch|gateA|gateB|notes|paths`. Cell IDs start at zero in the southwest and increase east first. The switch and gate fields use `-1` when absent. Notes are comma-separated IDs. Each path digit holds the east (1) and north (2) bits for one cell. The bridge and gate own their connections. Import and export both require a valid board. Generated B1 challenges use their existing format.

`GardenReport` searches by cell, collected crystal mask and switch state. A breadth-first search measures the shortest direct and full collection routes. Entering the arch ends a route, so a crystal accessible only through the arch invalidates the board. The report also checks marker conflicts and reachable floor cells. Difficulty uses `MazeDifficultyAnalyzer` on the fully open layout. Waits affect elapsed time but add no moves to par.

`JourneyPlan.SelectGarden` selects a standalone puzzle. Campaign selection uses the same layouts. `GardenDuet` copies the layout and registers its notes. The optional switch latches once, and `MovingWallMechanism` connects the wall edge on tick 25. Generated walls keep their original timing. All south notes and the switch, when present, arm the gold plate. Entering it starts a 37-tick turn. The last tick connects both bridge edges and cues the musical response. Hints use the shared solver and stop at any edge still closed in the collision grid. Practice restores the mechanism progress, connections and pickups.

`GardenBridgeView` reuses the deck, stops and lily meshes. The flowers change with the pickup mask and bridge lock, including on rewind. Reduced motion skips intermediate deck rotation. The offline walkthrough uses exported next steps from the same solver with discrete movement. All authored gardens run without race recording or online submission. Only campaign clears award progression.

### Campaign generation

Maze 25 uses `A1-LOOM` for Sky Loom. A wind platform rotates between four open exits. The level loader, live collision and rendering code share 11 ice tiles and four sand pads. Practice restores the rotation and impulse. Maze 26 starts a fresh generated Stone layout without overwriting first-cycle atlas slots.

Maze 20 uses `V1-ECLIPSE` for Eclipse Well. The one-shot portal jumps across twelve steps of a spiral. A route search without required pickups accounts for the shortcut before setting the time target. Practice restores the spent state. A segmented halo marks the exit in the Void.

The first five boards are fixed. During the first Hanging Garden chapter, mazes 6 and 7 use generated layouts. `CampaignPuzzle.Gardens` defines mazes 8–10. Garden Duet teaches the bridge, Reed Court introduces the switch and optional detour, and Bell Garden combines both mechanics. Later visits to the biome use generated boards.

The zero-based slots 7–9 use `G1-DUET`, `G1-REEDS` and `G1-BELLS` in `Progression.AttemptBoard` and `Mastery.Atlas`. A valid saved B1 board for the slot's biome and size cap takes priority during upgrades. The atlas accepts each G1 identity only in its matching slot. Tests pin the exact serialized paths, markers and par values. Keep the corresponding layouts available when introducing new revisions.

`CampaignPuzzle.Finales` lists the closing puzzles in journey order. `FinaleLayout` draws orthogonal corridors from fixed corners and places authored crystals and mechanisms. Prism Stair uses `C1-PRISM` at slot 14. `MazeFeatures.IceCells` supplies all 11 ice tiles to the simulation, renderer and browser. The level loader builds a fresh grid and inventory for each run. The standard hint planner and crystal route table operate on this grid.

`JourneyPlan.ChapterPuzzle` distinguishes campaign play from a standalone puzzle selection. A campaign clear records progression, awards mastery, prepares the next slot and saves it before results. Preparing the next slot leaves the completed puzzle available to **Play again**. Both that action and the atlas launch standalone replays. Practice, replays and Workshop puzzles leave the journey unchanged.

Generated campaign boards after maze 5 use a deterministic ranking of seven seeds within the chapter size limit. Route length, forks, turns, branch depth, crystal detours and mechanisms contribute to rank. Hints and retries temper the difficulty adjustment on completion. The selected board code, retries and hint history travel with the current level at save time. Daily boards and challenges retain their own seeds.

### Persistence and compatibility

Each save freezes a detached copy before queueing work. The worker validates the existing generation, writes any new history pages, replaces the primary file and keeps up to three backups. It removes pages only after checking references in the remaining generations. Single-threaded WebGL runs the same operations synchronously.

Local journeys with more than 512 scores or 512 times use a version 3 envelope. The most recent range stays inline. Older ranges use immutable pages in the adjacent `save.history` directory. Keep that directory with the primary and backups. The live model still holds all records. Local reads also support previous v1 and v2 saves. Cloud transfer uses the complete v2 journey and rejects oversized uploads. Online results remain player-reported.

## Historical implementation notes

The phase records below describe earlier designs and completion checks. Use the runtime description above for current entry points, dependencies, storage and timing.

## Phase 0 Completion Summary
Phase 0 sets up the foundational framework for Beatitude. This includes configuring the Unity package manifest, establishing standard assembly definitions for layered architecture, laying out Git configuration, creating GitHub Actions pipelines for tests and builds across iOS and Android, and solidifying this architectural documentation.

## Phase 1 — Maze Core Engine

### Subsystem Architecture

```text
  Core/MazeGeneration/
  ├── Data Model
  │   ├── MazeCell      (readonly struct — grid coordinate value type)
  │   ├── MazeConnection (readonly struct — undirected passage)
  │   └── MazeGrid       (graph model — HashSet<MazeConnection>)
  │
  ├── Algorithms         (Strategy Pattern — IMazeAlgorithm)
  │   ├── RecursiveBacktrackerAlgorithm  (DFS — long corridors)
  │   ├── PrimsAlgorithm                 (frontier — organic branching)
  │   ├── WilsonsAlgorithm               (loop-erased walk — unbiased)
  │   └── KruskalsAlgorithm              (union-find — short paths)
  │
  ├── Analysis
  │   ├── MazeSolver              (BFS pathfinder)
  │   ├── MazeDifficultyAnalyzer  (weighted multi-factor scoring)
  │   └── MazeValidator           (connectivity + solvability checks)
  │
  └── Seed/
      ├── MazeSeedGenerator       (deterministic string hashing)
      └── DailySeedProvider       (UTC date-based daily challenge)
```

### Algorithm Selection Strategy

Each algorithm produces structurally different mazes:

| Algorithm              | Connection Count | Corridor Style     | Dead Ends | Use Case           |
|------------------------|------------------|--------------------|-----------|---------------------|
| RecursiveBacktracker   | N-1 (spanning)   | Long winding       | Few       | Story levels (MV feel) |
| Prim's                 | N-1 (spanning)   | Organic branching  | Many      | Forest biome        |
| Wilson's               | N-1 (spanning)   | Unbiased           | Moderate  | Crystal biome       |
| Kruskal's              | N-1 (spanning)   | Short winding      | Many      | Void biome          |

All algorithms produce **perfect mazes** (spanning trees: exactly N-1 connections for N cells).

### Difficulty Scoring Formula

The `MazeDifficultyAnalyzer` produces a normalized score [0.0, 1.0]:

```
Score = 0.30 × normalize(OptimalPathLength)
      + 0.25 × normalize(DeadEndCount)
      + 0.20 × normalize(LongestDeadEndDepth)
      + 0.15 × normalize(JunctionCount)
      + 0.10 × (1 - normalize(BranchingFactor))
```

### Decision Log (Phase 1)
- **Iterative DFS over Recursive:** RecursiveBacktracker uses explicit `Stack<MazeCell>` to avoid stack overflow on large grids (20x20+).
- **Union-Find with Path Compression:** Kruskal's uses path compression + union by rank for near-O(α(n)) per operation.
- **BFS over DFS for Solver:** BFS guarantees optimal (shortest) path, which is critical for accurate difficulty scoring.
- **MazeConnection Normalized Order:** Constructor normalizes cell order (lower X, then lower Y first) so `HashSet` equality works correctly for undirected edges.
- **Daily Seed via Date String Hash:** Uses `yyyy-MM-dd` formatted string through a stable hash (multiply-add chain) — same date produces identical seed worldwide regardless of timezone.

## Phase 2 — Gyro Input Pipeline

### Subsystem Architecture

```text
  Gameplay/Input/
  ├── Abstraction & Routing
  │   ├── IMotionInputProvider       (unified [-1, 1] tilt vector contract)
  │   ├── InputRouter                (priority auto-selection, settings override, fallback)
  │   └── SensorSettings             (serializable tuning parameters)
  │
  ├── Signal Processing
  │   ├── GyroCalibrator             (multi-frame quaternion averaging & inverse offset)
  │   └── SensorSmoothingFilter      (Exponential Moving Average low-pass filter)
  │
  └── Concrete Providers
      ├── GyroscopeInputProvider     (Priority 100 — AttitudeSensor)
      ├── AccelerometerInputProvider (Priority 75  — GravitySensor / Accelerometer)
      ├── TouchJoystickInputProvider (Priority 50  — DPI-scaled virtual thumbstick)
      └── KeyboardInputProvider      (Priority 25  — WASD / Arrow keys for Editor)
```

### Decision Log (Phase 2)
- **EMA Filter First-Sample Initialization:** `SensorSmoothingFilter` initializes its internal state from the first sample rather than `(0,0)` to eliminate startup ramp lag.
- **Hemisphere-Consistent Quaternion Averaging:** `GyroCalibrator.FinishCalibration()` checks `Vector4.Dot` sign before accumulating quaternion components so antipodal representations (`q` and `-q`) do not cancel out.
- **Radial Dead Zone with Continuous Remapping:** Instead of hard-clipping values below `DeadZone` (which creates a step discontinuity), magnitudes in `[DeadZone, 1.0]` are linearly remapped to `[0.0, 1.0]`.
- **Settings-Aware InputRouter:** `InputRouter` accepts an optional `ISettingsService` to honor the player's saved `InputMode` preference while automatically falling back to the highest-priority available hardware sensor if unavailable.

## Phase 3 — Art & Audio Polish

### Subsystem Architecture

```text
  Audio/ (Beatitude.Audio)
  ├── IAudioService & FMODAudioService  (FMOD Studio wrapper + deterministic test state)
  ├── AudioEvents                       (FMOD event paths, parameter names, VCA paths)
  ├── MusicParameterController          (MessagePipe subscriber -> lerped Tension/Progress/Speed)
  ├── AmbienceController                (Biome ambience & pause ducking crossfader)
  ├── SpatialAudioEmitter               (3D/2D world positional emitter MonoBehaviour)
  └── HapticFeedbackService             (Impact-scaled mobile haptics honoring ISettingsService)

  Gameplay/Level & Tiles/ (Visual Themes)
  ├── BiomeDefinition                   (5 Monument Valley biome palettes, URP lighting & post-FX)
  ├── MazeTileDefinition                (Addressable keys, friction/drag, surface audio event)
  ├── TileTheme                         (TileKind -> MazeTileDefinition & palette tint resolver)
  └── TileAnimator                      (Staggered SmoothStep entrance & emissive idle pulse)

  VFX/ (Beatitude.VFX)
  ├── ParticleLibrary                   (Addressable VFX catalog & burst presets)
  ├── TrailRenderer2D                   (Velocity-modulated player orb ribbon trail)
  ├── CollectiblePickupVFX              (Event-driven #FFD166 gold burst)
  ├── LevelCompleteVFX                  (Event-driven radial celebration motes)
  └── PortalVFX                         (Soft violet #C77DFF vortex & teleport burst)
```

### Decision Log (Phase 3)
- **Dedicated `Beatitude.Infrastructure.Events` Assembly:** Extracted pure C# event structs into `Beatitude.Infrastructure.Events.asmdef` (`noEngineReferences: true`) so `Beatitude.Audio` and `Beatitude.VFX` can subscribe to events while `Beatitude.Infrastructure` (`ProjectLifetimeScope`) registers `FMODAudioService` with zero circular assembly references.
- **Dual-Mode `FMODAudioService`:** Wraps `FMODUnity.RuntimeManager` behind `#if FMOD_LIVE` while maintaining an in-memory parameter/VCA/event-history store, enabling 100% deterministic EditMode unit testing in CI without native FMOD binaries.
- **Reactive Lerped Music Parameters:** `MusicParameterController` decouples gameplay logic from audio modulation via MessagePipe and interpolates `Tension`, `Progress`, and `Speed` with natural tension decay (`0.15/s`).

## Phase 4 — Production Systems

### Subsystem Architecture

```text
  Systems/ (Beatitude.Systems)
  ├── Save/
  │   ├── ISaveService & LocalSaveService   (Atomic temp->final write + 3-backup rotation)
  │   ├── SaveData                          (Versioned Newtonsoft.Json root DTO, v2)
  │   ├── MigrationService                  (Sequential schema upgrader)
  │   └── SaveMigrations/Migration_v1_to_v2 (Upgrades v1 saves with daily/analytics/smoothing)
  │
  ├── Analytics/
  │   ├── AnalyticsEvents                   (Typed event constants & parameter builders)
  │   └── UnityAnalyticsService             (MessagePipe subscriber & structured event buffer)
  │
  ├── Settings/
  │   ├── GameSettings                      (Pure C# POCO)
  │   └── SettingsService                   (Range-clamped settings backed by ISaveService)
  │
  ├── Localization/
  │   ├── LocaleDefinition                  (Built-in en, ja, fr, es string tables)
  │   └── LocalizationService               (Parameter formatting & fallback to English)
  │
  └── Progression/
      ├── UnlockDefinition                  (Milestone descriptor)
      ├── BiomeProgressionTree              (Evaluates biome unlock thresholds 0/5/10/15/20)
      └── ProgressionService                (Tracks best scores/times & publishes unlock events)

  Infrastructure/AssetManagement/
  ├── IAddressableLoader & AddressableKeys  (Canonical Addressables key catalog)
  └── AddressableLoader                     (Ref-counted handle cache + test asset registry)
```

### Decision Log (Phase 4)
- **Atomic Write + Rolling 3-Backup Rotation:** `LocalSaveService` serializes to `save.tmp.json`, shifts `save.backup1..3.json`, and moves the temp file into `save.json` so power loss or app crashes mid-write never corrupt the player's save.
- **JObject-Based Schema Migration Pipeline:** `MigrationService` parses raw JSON into a `JObject` and chains `ISaveMigration` steps (`v1 -> v2`) before deserializing into the strongly-typed `SaveData` v2 DTO.
- **Testable AddressableLoader:** `AddressableLoader` supports pre-registering in-memory assets via `RegisterAsset`, allowing EditMode and PlayMode tests to verify reference counting and asset lifecycles without requiring built Addressable bundles.

## Phase 5 — 2D/3D Dual Renderer

### Subsystem Architecture

```text
  Gameplay/Rendering/
  ├── RenderMode & CellVisualState  (Mode2D / Mode3D enum + cell fog/highlight states)
  ├── IMazeRenderer                 (Stateless visual presenter contract over MazeGrid)
  ├── TilemapMazeRenderer2D         (XY-plane 2D renderer + staggered TileAnimator reveal)
  ├── MeshMazeRenderer3D            (XZ-plane procedural batched floor & wall mesh builder)
  └── RendererFactory               (Runtime 2D<->3D hot-swap without scene reload + analytics)
```

### Decision Log (Phase 5)
- **Single Source of Truth (`MazeGrid`):** Neither `TilemapMazeRenderer2D` nor `MeshMazeRenderer3D` owns gameplay state; both are pure visual projections of `MazeGrid`, enabling instant runtime hot-swapping via `RendererFactory.SwitchModeAsync`.
- **Batched Procedural 3D Meshes:** `MeshMazeRenderer3D` combines all cell floor quads into a single dynamic `Mesh` (`MazeFloorMesh3D`) and all missing-connection walls into a single dynamic `Mesh` (`MazeWallMesh3D`) to minimize draw calls on mobile GPUs.

## Phase 6 — Gameplay Systems

### Subsystem Architecture

```text
  Core/ (Pure C# — zero UnityEngine refs)
  ├── Scoring/
  │   ├── IScoreCalculator & ScoreCalculator  (Base, time, efficiency, collectible & combo scoring)
  │   ├── ScoreRecord & ComboMultiplier       (Streak tracking & decay window)
  │   └── LeaderboardEntry & Repository       (Per-level top-N sorted score storage)
  ├── Collectibles/
  │   ├── ICollectible & CollectibleData      (LightOrb, ResonantKey, StarShard)
  │   └── CollectibleRegistry & Spawner       (Dead-end prioritized deterministic placement)
  └── Pathfinding/
      └── IPathfinder, PathNode & AStarPathfinder (Manhattan heuristic A* over MazeGrid)

  Gameplay/ (Beatitude.Gameplay)
  ├── Player/
  │   ├── IPlayerController & PlayerController (Wires IMotionInputProvider -> PlayerPhysicsBody)
  │   ├── PlayerPhysicsBody                    (Deterministic tilt force, drag & surface modifiers)
  │   └── PlayerVisuals, Animator & TrailEffect
  ├── Camera/
  │   ├── ICameraController & IsometricCameraController (SmoothDamp follow + bounds clamp)
  │   └── CameraSettings, CameraShake (Trauma²) & CameraTransition
  ├── Tiles/SpecialTiles/
  │   └── PortalTile, IceTile, SandTile & ConveyorTile
  ├── Mechanisms/
  │   └── IMechanism, MovingWall, RotatingPlatform & PressurePlateMechanism
  └── Level/
      └── LevelData, LevelLoader, LevelCompleteEvaluator & LevelController
```

### Decision Log (Phase 6)
- **Pure C# `PlayerPhysicsBody` Inside `PlayerController`:** Separating the velocity/drag/impulse integrator (`PlayerPhysicsBody`) from `Rigidbody2D` allows deterministic EditMode testing of tilt acceleration, ice/sand friction modifiers, and max-speed clamping while still driving `Rigidbody2D.MovePosition` in PlayMode.
- **Dead-End Prioritized `CollectibleSpawner`:** Collectibles are placed first into degree-1 dead-end cells (excluding Start/End) using `SeededRandom.Shuffle`, rewarding players for exploring off the main solution path.
- **Quadratic Trauma Camera Shake:** `CameraShake` computes offset amplitude as `Trauma²` modulated by Perlin noise and honors `CameraSettings.ReducedMotion` for accessibility.

## Phase 7 — UI System

### Subsystem Architecture

```text
  UI/ (Beatitude.UI)
  ├── ScreenNavigator               (Stack-based async Push/Pop/Replace + diegetic audio)
  ├── Screens/
  │   ├── IScreen                   (OnEnterAsync, OnExitAsync, OnPause, OnResume)
  │   ├── MainMenuScreen            (Story Journey, Daily Sanctuary, Settings, Leaderboards)
  │   ├── GameplayHUDScreen         (Sundial TimerArc, Collectible Glyphs, velocity auto-hide)
  │   ├── PauseScreen               (Overlay pause & resume publisher)
  │   ├── LevelCompleteScreen       (1–3 star rating & ScoreRecord presentation)
  │   ├── SettingsScreen            (Volume, GyroSensitivity, InputMode, Locale bindings)
  │   ├── CalibrationScreen         (3-step Hold -> Sample Countdown -> Confirmed workflow)
  │   └── LeaderboardScreen         (Per-level top score table)
  └── Components/
      └── AnimatedButton, ScoreDisplay, TimerDisplay, VirtualJoystick, TransitionOverlay, ToastNotification
```

### Decision Log (Phase 7)
- **Auto-Hiding Diegetic HUD (`GameplayHUDScreen`):** Subscribes to `PlayerPositionChangedEvent` and fades `CanvasGroupAlpha` to `0.0` whenever player speed exceeds `0.25 u/s`, then smoothly restores `1.0` after `0.6s` stationary so UI elements never obscure the maze during movement.
- **3-Step `CalibrationScreen` State Machine:** Guides the user from `HoldDeviceGuide` → `SamplingCountdown` → `Confirmed`, driving `GyroCalibrator` sample collection and finishing automatically once `CalibrationFrameCount` samples are captured.

## Phase 8 — Adaptive Difficulty Engine

### Subsystem Architecture

```text
  Core/Difficulty/ (Pure C# — zero UnityEngine refs)
  ├── IDifficultyProvider        (Contract returning DifficultySettings & recording LevelResult)
  ├── DifficultySettings         (MazeWidth, MazeHeight, AlgorithmName, TargetDifficultyScore, TimeLimit)
  ├── PlayerPerformanceTracker   (Rolling window of recent LevelResult metrics)
  └── AdaptiveDifficultyEngine   (Proportional controller scaling grid 5x5..20x20 & algorithm)
```

## Phase 9 — Accessibility & Final Integration

### Subsystem Architecture

```text
  Systems/Settings/
  └── AccessibilitySettings      (ColorBlindMode WCAG 2.1 matrix transforms, ReducedMotion,
                                  GyroSensitivity [0.3, 2.0], GyroSmoothing [0.1, 0.9], TextScale [0.8, 1.5])

  Tests/PlayMode/
  ├── PlayerMovementTests        (Integration test: IMotionInputProvider -> PlayerController)
  ├── LevelCompleteTests         (Integration test: LevelController -> ProgressionService)
  ├── SaveLoadTests              (Integration test: SettingsService + ProgressionService disk round-trip)
  └── InputRouterIntegrationTests(Integration test: Concrete sensor providers + InputRouter)
```

### Decision Log (Phases 8 & 9)
- **Deterministic Proportional Controller (`AdaptiveDifficultyEngine`):** Adjusts difficulty rating in `[0.1, 1.0]` using explicit gameplay signals (`+0.08` for beating target time, `+0.05` for collecting all orbs, `-0.12` for exceeding `2x` target time, `-0.15` for `>3` retries) and maps the score to grid size (`5x5` to `20x20`) and algorithm complexity (`RecursiveBacktracker` → `Prims` → `Kruskals` → `Wilsons`).
- **WCAG 2.1 Colorblind Compensation (`AccessibilitySettings`):** Combines Daltonization-inspired channel mixing (`Deuteranopia`, `Protanopia`, `Tritanopia`) with distinct glyph shapes so color is never the sole carrier of gameplay information.








