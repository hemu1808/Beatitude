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

