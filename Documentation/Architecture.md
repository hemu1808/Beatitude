# Beatitude Architecture Document

## Project Overview
Beatitude is a puzzle/maze game built with Unity. It emphasizes a clean, modular architecture separating pure logic from Unity-specific components.

## Architecture Layers

```text
  ┌─────────────────────────────────────────┐
  │              UI Layer                   │
  │  Screens, Components, ScreenNavigator   │
  ├─────────────────────────────────────────┤
  │           Gameplay Layer                │
  │  Player, Input, Camera, Rendering       │
  ├─────────────────────────────────────────┤
  │         Infrastructure Layer            │
  │  DI, Events, Bootstrapper, Extensions   │
  ├─────────────────────────────────────────┤
  │           Systems Layer                 │
  │  Save, Analytics, Settings, Progression │
  ├─────────────────────────────────────────┤
  │            Audio Layer                  │
  │  FMOD Service, Music Controller         │
  ├─────────────────────────────────────────┤
  │            Core Layer                   │
  │  MazeGen, GameState, Scoring, Utils     │
  │  *** PURE C# — NO UNITY ENGINE ***      │
  └─────────────────────────────────────────┘
```

## Dependency Rules
- **Core Layer:** References nothing. It contains pure C# logic (e.g., maze generation algorithms, generic state machines, math utils). It has no dependency on `UnityEngine`.
- **Systems Layer:** References Core. Contains higher-level managers like Save/Load and progression that might use basic Unity constructs (like `Application.persistentDataPath`).
- **Infrastructure Layer:** References Core + Systems. Handles Dependency Injection (VContainer), messaging (MessagePipe), bootstrapping, and custom extensions.
- **Gameplay Layer:** References Core + Infrastructure. Contains the actual Unity Monobehaviours, input handling, and rendering logic.
- **UI Layer:** References everything (Core, Gameplay, Infrastructure, Systems). Handles user interfaces, screens, HUD, and navigation.
- **Audio Layer:** References Core + Infrastructure. Manages game audio, FMOD integration, or Unity Audio integrations.

## Decision Log
- **VContainer over Zenject:** VContainer is chosen for its performance, reliance on source generators rather than heavy reflection, and being more idiomatic for modern C# development in Unity.
- **MessagePipe:** Chosen for being zero-allocation and strongly typed, providing an efficient publish/subscribe system for events and commands across the application.
- **Result<T,E> Pattern:** Used to avoid exceptions for normal control flow in the Core layer, ensuring pure methods and deterministic outcomes.
- **Custom LCG (Linear Congruential Generator):** Used for PRNG to guarantee consistent reproducibility of maze generation across all platforms, decoupled from `UnityEngine.Random`.

## Technology Stack

| Component               | Technology / Package                               |
|-------------------------|----------------------------------------------------|
| Engine                  | Unity 2022.3.20f1 (LTS)                            |
| Scripting Backend       | IL2CPP / .NET Standard 2.1                         |
| Dependency Injection    | VContainer (v1.19.0)                               |
| Event Messaging         | MessagePipe (v1.8.1)                               |
| Asynchronous Operations | UniTask (v2.5.11)                                  |
| UI System               | Unity UI (uGUI) & TextMeshPro                      |
| Input                   | Unity Input System (v1.7.0)                        |
| CI/CD                   | GitHub Actions (game-ci)                           |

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








