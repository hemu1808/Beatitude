# Beatitude — Living Engineering Dossier

> 21 December 2026. [Internal playtest handoff](Documentation/PLAYTEST.md) supersedes the earlier readiness assessment. Unity import and mobile verification remain blocked.

## Implementation ledger — 21 December 2026, chapter finales

Maze 25 adds Sky Loom. Navigate a four-way wind platform between icy runs and sand pads. See the [finale playtest](Documentation/PLAYTEST.md#chapter-finales).

Maze 20 adds Eclipse Well. Use a one-shot portal and retrace the hidden bend by lantern light. See the [finale playtest](Documentation/PLAYTEST.md#chapter-finales).

The [finale gallery](Documentation/PLAYTEST.md#chapter-finales) uses the same layouts as campaign, Challenges and atlas replays. Prism Stair introduces multiple ice runs and stone braking zones at maze 15. Saved B1 attempts take priority over new layouts. See [validation evidence](Documentation/PLAYTEST.md#validation-evidence) for test results and the remaining Unity checks.

## Implementation ledger — 21 December 2026, Hanging Garden campaign

- **Goal** — Combine generated mazes with a sequence that teaches the bridge and remote switch before the finale.
- **Implementation** — [Hanging Garden](Documentation/PLAYTEST.md#hanging-garden-campaign) uses Garden Duet, Reed Court and Bell Garden at mazes 8–10. Journey clears grant mastery and advance to Crystal Cavern. Standalone replays from results, Challenges and the map leave progress unchanged.
- **Data** — [Campaign generation](Documentation/Architecture.md#campaign-generation) preserves existing generated attempts. G1 identities are scoped to their slots and tested against the original BG1 layouts.
- **Checks** — [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 417 managed tests, 240 portable tests, 20 Node tests and the browser chapter. The new scene test compiled. Unity license error 198 still blocks execution.

## Implementation ledger — 21 December 2026, Maze Designer and Bell Garden

- **Goal** — Author and test a puzzle with a remote switch, sliding wall and rotating bridge before adding it to a campaign.
- **Implementation** — The [Maze Designer](Documentation/PLAYTEST.md#maze-designer-and-bell-garden) edits Garden boards and checks both route lengths. Bell Garden links two required crystals to a bridge and rewards a northern detour with a third crystal. Water lilies reflect pickups and rewinds. The browser walkthrough includes both Garden templates.
- **Data** — [Authored gardens](Documentation/Architecture.md#authored-gardens) use validated BG1 files and an optional Workshop slot. Existing B1 codes and progression are unchanged.
- **Checks** — [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) records 404 passing managed tests, the 16,000-board sweep and the 39-move Chrome collection run. Unity exited with license error 198 before PlayMode. Editor interaction, scene rendering and device tests remain open.

## Implementation ledger — 20 December 2026, active roadmap

The [active roadmap](Documentation/ROADMAP.md#active-roadmap) tracks the remaining engineering, design and release work. Start with the Unity license and scene checks. Record results in the [playtest guide](Documentation/PLAYTEST.md#validation-evidence) as each item is verified.

## Implementation ledger — 20 December 2026, reproducible race checks

- **Goal** — Keep timing and crystal-route fairness measurable as the maze generator changes.
- **Implementation** — `RaceRegressionTests` exercises five frame schedules and checks the planner against a separate forward search. The managed suite covers 160 boards by default. Use `./Tools/test-managed.ps1 -FullSweep` for 16,000. The touch scene fixture supplies the level index required by migration.
- **Checks** — [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 394 managed tests with all 16,000 boards. No changes to gameplay, save data or deployment in this test pass.

## Implementation ledger — 20 December 2026, mobile haptics

- **Goal** — Give pickups, impacts and a successful finish distinct cues. Preserve the app preference and wall cooldown.
- **Implementation** — `HapticFeedbackService` routes requests to `MobileHaptics`. Android uses view feedback and iOS uses the UIKit bridge in `BeatitudeHaptics.mm`. The plug-in importer enables the source on iOS only.
- **Data and checks** — No save migration or new permissions. [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 388 managed tests. Mobile builds and physical feedback still require platform checks.

## Implementation ledger — 20 December 2026, steering profiles

- **Goal** — Offer gentle corrections and shorter one-handed drags while preserving existing controls.
- **Implementation** — `SteeringPanel` manages sensitivity, dead zone and profile selection. `SensorSettings` applies the chosen radial response before the sensitivity cap. The two tilt providers share a profile and touch has its own.
- **Data and checks** — Optional version 2 settings `tiltProfile` and `touchProfile` default to Classic. [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 383 managed tests. Touch and tilt tuning on phones remains open.

## Implementation ledger — 20 December 2026, practice and replay coaching

- **Goal** — Let players repeat a difficult section without affecting records and find where time went in a recorded run.
- **Implementation** — `PracticeSession` restores one in-memory checkpoint with the board graph, player, pickups and timed mechanisms. `ReplayCoach` compares ordered visits in existing ghosts. `RunPresenter` handles the HUD and results. `BoardEffects` caches triangle indices and skips unchanged reduced-motion frames.
- **Data and checks** — Larger text and high contrast are optional version 2 preferences. No new ghost format, server change or deployment. [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 376 managed tests, timing and route checks. Unity licensing still blocks scene validation.

## Implementation ledger — 20 December 2026, Garden Duet

- **Goal** — Introduce a musical crossing in a standalone, unranked challenge. Existing B1 race rules and records stay intact.
- **Implementation** — `GardenDuet` controls the authored board, notes, hints and connection timing. `GardenBridgeView` draws a reusable rotating deck and retractable stops. `SanctuaryScore` answers the pickups on the final tick. The score preview tool supports `--duet`.
- **Data and checks** — No new persistent fields, deployment or online integration. [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) covers 362 managed tests and the remaining PlayMode and device checks.

## Implementation ledger — 19 December 2026, island themes and shared tiles

- **Music** — `SanctuaryScore` reveals five-note island themes as crystals are collected. The plate changes the sustained interval and the arch completes the phrase. `IslandMusicBox` offers each unlocked theme as an editable starting point. Existing biome flags unlock prior clears without changing a saved composition. The optional FMOD banks are unchanged.
- **Presentation** — `MazeFeatures.HasFloorMarker` drives crystal offsets on the isometric board and in the diagram. Pickup cells, B1 seeds, routes and rankings are unchanged. No save migration or new data collection.
- **Checks** — [Playtest evidence](Documentation/PLAYTEST.md#validation-evidence) includes all 358 managed tests, a 16,000-board sweep, platform-symbol builds and audio checks. Inspect the shared tiles on a phone and verify the composer in PlayMode when the Editor is licensed.

## Implementation ledger — 19 December 2026, campaign and persistence

- **Gameplay** — `MazeRace` records clock metadata. `PlayerVisuals` and the ghost display interpolate positions. `TiltPreview` displays live input in Controls. Sliding drives a separate built-in sound. `CampaignSelector` evaluates seven layouts after the guided opening. Retry and assistance history damp difficulty increases.
- **Storage** — `LocalSaveService` queues detached snapshots and `LevelHistory` reuses unchanged pages. Journeys with more than 512 scores or times require the local v3 envelope and adjacent `save.history` folder. Existing v1/v2 journeys load. Cloud transfers retain v2 and the server size limit. No new analytics, deployment or competitive verification.
- **Evidence** — See [playtest results](Documentation/PLAYTEST.md#validation-evidence) for 353 managed tests, platform symbol compilation, stress measurements and route comparisons. Editor and device validation are pending. Profile snapshot copying, campaign preparation and UI response on mobile.

## Implementation ledger — 19 December 2026

- **Goal and decisions.** `GameplaySessionRunner` now drives `LevelController`, wind, `PlayerController` and ghost recording on a single 50 Hz clock. The final cell counts before completion. `PlayerPhysicsBody` resolves sustained wall pressure and emits impacts on new contact. `Gameplay/Input`, `ProjectLifetimeScope` and `SanctuaryView` apply calibrated tilt, restore smoothing, limit diagonal input and capture board drags.
- **Routes and performance.** `CrystalRoute` derives full-collection par from the existing reverse search. `LevelCompletedEvent` carries the efficiency target separately from the direct Compass target. `MazeDifficultyAnalyzer` computes all branch depths from one traversal seeded by the solution.
- **Data and deployment.** No new data collection, service changes, save migration, B1 code change or deployment. Existing times, scores and ghosts remain intact. New full-collection scores and finish times can differ from older builds. Mixed-version races remain casual. Time targets are unchanged.
- **Evidence and remaining work.** Updated managed fixtures, scene tests and playtest instructions. [Validation evidence](Documentation/PLAYTEST.md#validation-evidence) covers 332 managed tests, 16 Node tests, 16,000 routes and the allocation comparison. A licensed Editor and phones are still needed for scene and device checks.

## December playtest update

On Windows, `./Tools/test-managed.ps1` rebuilds all 12 assemblies from the current sources using locally imported package references. The [managed run](Documentation/PLAYTEST.md#reproducible-checks-on-windows) passed 318 tests including the 218 portable tests. Unity EditMode, PlayMode and mobile checks remain separate.

The optional **Route via crystals** setting guides players through all remaining pickups before the arch. The game and offline walkthrough share the route planner. A hint request immediately excludes the attempt from ranking. The saved preference alone leaves it eligible.

Crystal placement keeps the original B1 shuffle and moves only crystals that required crossing the finish. A Garden plate can open access before the arch. See [crystal detours](Documentation/PLAYTEST.md#crystal-detours) for compatibility and test boards.

Open `artifacts/Beatitude.html` after portable checks to try the five challenge examples in a browser. [Walkthrough instructions](Documentation/PLAYTEST.md#browser-walkthrough) include exporting custom boards. The browser uses discrete steps and leaves Unity saves untouched.

Obsidian Void now lights four connected steps from the pearl, remembers explored paths and offers a full-board view. Challenges opens the saved best while Results compares the last run. Replays preserve the exact finish time between recording ticks. See the [playtest checklist](Documentation/PLAYTEST.md) for verification and remaining Unity checks.

The current build includes deterministic challenges, recorded ghosts and replay comparisons, an interactive island map, mastery rewards, hints, weather, rotating platforms and an eight-beat music box. [Sound design](Documentation/AudioDesign.md) explains how to render the five biomes from the same synthesizer as the game.

The [audio verification guide](Documentation/AudioDesign.md) covers the material-dependent rolling sounds, pickup and mechanism variations, and ten per-biome WAV checks. The license-independent validation command is `./Tools/validate-beatitude.ps1 -PortableOnly -RequireNode`. Open `artifacts/AudioQuality.html` after it finishes.

The optional [race and save service](Server/README.md) supports weekly and per-maze leaderboards, asynchronous races and manual cloud transfers. Loopback checks passed. Public hosting, competitive score verification and mobile runtime validation remain open. See the [playtest guide](Documentation/PLAYTEST.md) for the current validation record. The original planning notes below are historical.

> Canonical project memory for analysis, implementation planning, walkthroughs, deployment and validation. Keep and update this file for the lifetime of the project.

## Document control

- Root: `D:/repos/Beatitude`
- Product: Unity maze game
- Initial audit: 2026-08-24
- Status: Internal playtest implementation. Managed checks pass. Unity 6000.6.10f1 requires activation and mobile modules.
- Safety: never delete, push, deploy or alter remotes without explicit authorization; preserve unrelated changes.
- Change mode: **implementation authorized** (user instruction 2026-11-23). Master production roadmap & sprint TODO lives in [Documentation/ROADMAP.md](Documentation/ROADMAP.md). Still no push/deploy without explicit request.

## Executive verdict

Promising structured Unity codebase; proposal-only by user instruction. A local build alone is not production readiness. Production requires secure identity/authorization, reproducible delivery, automated evidence, runtime observability, rollback and clear ownership.

## Current capabilities

Maze generation/difficulty analysis, game state, gameplay events, input system and EditMode tests.

## What is strong

Core/gameplay/infrastructure separation, moderate files and meaningful tests.

## Brutally honest weaknesses

Dirty input work; no verified headless Unity run; PlayMode, performance, save compatibility and target builds unproven.

## Production scorecard

| Area | Initial status | Enterprise exit requirement |
|---|---|---|
| Product | Needs journey review | Acceptance criteria and automated critical journeys |
| Architecture | Needs improvement | Bounded modules, explicit contracts and dependency direction |
| Security/privacy | Needs threat model | Server-enforced auth, schemas, secrets and abuse/audit controls |
| Reliability | Incomplete | Timeouts, retries, idempotency, recovery and failure tests |
| Performance | Unbudgeted | CI budgets plus production measurements |
| Accessibility | Unverified | WCAG 2.2 AA keyboard/screen-reader evidence |
| Testing | Uneven | Unit, integration, contract and E2E gates |
| Delivery | Incomplete | Immutable artifact, staged promotion, migration and rollback |
| Operations | Incomplete | Logs, metrics, traces, SLOs, alerts and runbooks |
| Documentation | Established here | Setup, architecture, API, decisions and walkthrough stay current |

## Immediate priorities

Do not change code. Stabilize input design; add PlayMode/deterministic tests; profile maze generation; formalize saves and build matrix.

## Enterprise engineering principles

1. Prove identity and enforce resource/tenant authorization on the server.
2. Validate every untrusted boundary with explicit schemas.
3. Keep UI, orchestration, domain logic and adapters independently testable.
4. Replace god files with cohesive modules and measurable complexity limits.
5. Use typed/versioned contracts and backward-compatible migrations.
6. Specify timeout, cancellation, retry, idempotency and recovery behavior.
7. Emit structured privacy-safe telemetry with correlation IDs and SLOs.
8. Build once and promote the same immutable artifact with routine rollback.
9. Apply least privilege to browser capabilities, tokens, cloud identities and data.
10. Record material decisions and actual results in this file.

## Proposed features

Seed sharing; daily challenges; accessibility presets; replays/ghosts; difficulty telemetry; level validator.

Every feature needs a user problem, owner, measurable outcome, privacy/security review, operational cost and removal strategy. Foundations come before feature volume.

## Implementation roadmap

### Phase 0 — Baseline and containment

- Classify the working tree and preserve existing changes.
- Make install/build/lint/typecheck/test commands reproducible.
- Add or repair honest CI gates; do not suppress known failures.
- Inventory secrets, environments, integrations and data classifications.
- Capture test, bundle, dependency and critical-path baselines.
- Fix release-blocking vulnerabilities before feature work.

### Phase 1 — Security and correctness

- Define identity, role, tenant and resource authorization.
- Add runtime schemas and centralized error contracts.
- Remove bypasses, unsafe defaults, browser-trusted authorization and source secrets.
- Test negative authorization and core domain invariants.
- Define privacy-safe audit events and logging.

### Phase 2 — Architecture and maintainability

- Split oversized files by domain responsibility.
- Introduce typed service interfaces/adapters.
- Consolidate network, state, error and loading conventions.
- Add architecture decisions and ownership.
- Enforce complexity, duplication and dependency-boundary budgets.

### Phase 3 — UX, accessibility and performance

- Specify loading, empty, error, offline and recovery states.
- Complete WCAG 2.2 AA keyboard/focus/contrast/assistive review.
- Add lazy loading, cache strategy and bundle/runtime budgets.
- Test slow networks, large data and dependency degradation.
- Add visual regression to valuable workflows.

### Phase 4 — Delivery and operations

- Pin Unity/packages; CI EditMode/PlayMode/platform builds; signed artifacts; staged channels; crash reporting; save migrations.
- Add dashboards, alerts, runbooks and incident ownership.
- Exercise backup/restore, rollback and migration/dependency failure.
- Maintain a release checklist, versioning and change communication.

### Phase 5 — Advanced capability

- Prioritize proposals by customer value, risk, cost and differentiation.
- Release behind observable feature flags with kill switches.
- Review actual outcomes and update this dossier.

## Definition of production-ready

- No known critical/high exploitable security issue.
- Negative-path authorization and tenant-isolation tests pass.
- Reproducible install and clean required gates.
- Critical journeys pass in production-like staging.
- Error, latency, availability and saturation telemetry is actionable.
- Secrets stay outside source and rotation/revocation is documented.
- Data/config changes are compatible and reversible.
- Accessibility and performance budgets pass.
- Deploy, rollback, backup and incident procedures have owners.
- Documentation matches deployed behavior.

## Validation ledger

### 2026-08-24 initial audit

See `D:/ENGINEERING_WORKSPACE_MEMORY.md`. Revalidate findings before changing affected code. Record future commands exactly with date, branch, result and metrics.

## Implementation ledger

For every material change append: objective, files, decision/alternatives, security/data impact, test evidence, deployment/migration notes and remaining debt. A proposal is never recorded as implemented.

## End-to-end walkthrough template

1. Actor, role, tenant and prerequisites.
2. Entry point and UI/API sequence.
3. Expected state transitions.
4. Authorization checks and audit events.
5. Failure/offline/retry behavior.
6. Data created, retained and deleted.
7. Observability signals.
8. Automated coverage.

## Open decisions

- Product owner, users, supported platforms and SLA/commercial expectations.
- Cloud accounts, regions, domains, compliance and data residency.
- Identity provider, tenant model, roles and support impersonation.
- Launch order and permitted integration-test environments.
- Downtime, recovery objectives and operating budget.

## Next action

Execute Phase 0, then the immediate priorities before broad feature expansion.

## Change log

- 2026-08-24: Created living dossier from workspace-wide senior engineering audit.

## Rigorous second-pass review - 2026-08-25

### Scope control

Per explicit user instruction this repository remains proposal-only. No Unity source, assets, assembly definitions, packages, or tests were changed by this audit. The existing dirty input-system work was preserved.

### Current verdict

The separation between core, gameplay, infrastructure, and tests is promising, but there is no current evidence for a shippable player build. EditMode coverage alone cannot prove input rebinding, scene lifecycle, save compatibility, frame-time stability, or controller behavior.

### Proposed production plan

1. Freeze an input action-map contract and test keyboard, controller, disconnect/reconnect, focus loss, and rebinding.
2. Add deterministic seed-based maze tests plus PlayMode tests for full start/pause/restart/complete journeys.
3. Version saved data and prove forward migration and corrupt-save recovery.
4. Establish target platforms, Unity version, build matrix, signing, crash reporting, and reproducible CI builds.
5. Profile representative maze sizes and set CPU, allocation, loading, and frame-time budgets.
6. Complete accessibility controls: remapping, reduced motion, contrast, text scale, audio cues, and difficulty assists.

### Feature proposals

Seed sharing, daily challenges, ghosts/replays, a level validator, accessibility presets, and opt-in difficulty telemetry are strong candidates after the deterministic core and save contract are stable.

### Go-live gate

No-go until at least one clean target build, PlayMode suite, device/input matrix, performance capture, save migration test, and crash/rollback process exist.

## Implementation ledger - 2026-11-23 blocking-issue fixes

Objective: make the repository an openable, buildable Unity project and give CI a chance to go green.

| Blocker | Fix | Files |
|---|---|---|
| No `ProjectSettings/` (Unity/GameCI cannot open project) | Added `ProjectVersion.txt` pinned to 2022.3.20f1; Unity generates the remaining settings on first open | `ProjectSettings/ProjectVersion.txt` |
| No `.meta` files (unstable GUIDs) | Generated 266 `.meta` files with deterministic GUIDs; generator kept for future use; CI now fails on missing/orphaned/duplicate metas | `Assets/**/*.meta`, `Tools/generate-meta-files.ps1`, `code-quality.yml` |
| `.asset/.unity/.prefab` routed through LFS | Moved Unity YAML to text + `unityyamlmerge`; binaries stay in LFS | `.gitattributes` |
| Missing built-in modules/packages (ParticleSystem used by VFX; uGUI; JSON, physics, etc.) | Added explicit module list + `com.unity.ugui` | `Packages/manifest.json` |
| `AddressableLoader` uses Addressables but asmdef lacked references | Added `Unity.Addressables`, `Unity.ResourceManager` | `Beatitude.Infrastructure.asmdef` |
| Test asmdefs lacked TestRunner references | Added `UnityEngine.TestRunner` (+ `UnityEditor.TestRunner` for EditMode) | test asmdefs |
| `IsometricCameraController.Construct(CameraSettings)` unresolvable (VContainer ignores C# default params) | `GameplayLifetimeScope` registers a `CameraSettings` instance (serialized asset or runtime default) | `GameplayLifetimeScope.cs` |
| `ProjectLifetimeScope` vs child `LifetimeScope` undefined `Awake()` order (`Parent.Container` NRE) | Pinned `[DefaultExecutionOrder(-5100)]` on `ProjectLifetimeScope` (child scopes inherit `-5000`) | `ProjectLifetimeScope.cs` |
| Nothing started, rendered, or ticked a maze level on Play + `TilemapMazeRenderer2D` spawned invisible cells | Added `GameplaySessionRunner` entry point (builds/renders maze, binds player & camera, ticks level, advances on completion) and procedural 2D floor/wall sprites in `TilemapMazeRenderer2D` | `GameplaySessionRunner.cs`, `GameplayLifetimeScope.cs`, `TilemapMazeRenderer2D.cs` |
| No scenes / prefabs / URP asset / build settings | Editor tool `Beatitude/Setup/Run Project Setup` (auto-prompts on first open; batch: `-executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.RunFromCommandLine`) creates URP asset, CameraSettings, placeholder orb sprite, `Main.unity` with Project/Gameplay/UI lifetime scopes + bootstrapper + player + camera, Build Settings, Input System handler, Android IL2CPP/ARM64, bundle id `com.hemu1808.beatitude` | `Assets/_Project/Scripts/Editor/*` |
| CI | `actions/cache@v4` with content-hash keys; `unityVersion` auto from ProjectVersion; explicit secret checks (UNITY_LICENSE/EMAIL/PASSWORD); Android signing passed as builder inputs + `androidExportType`; iOS moved to ubuntu (unsigned Xcode project); `checks: write` for test reports | `.github/workflows/*` |
| Old `D:/repos/Beatitude.zip` | Verified: snapshot of commit 953ec07 plus early drafts of input files that HEAD supersedes; deleted per user | - |

Not verified: no Unity editor or .NET SDK on this machine, so nothing was compiled or run. Remaining debt: FMOD package (still compiled out via `FMOD_LIVE`), real art/audio, scene-flow (states do not load scenes; single Main scene boots straight into gameplay), iOS signing.

## Implementation & validation ledger - 2026-11-24 Unity 6000.6.10f1 verification

- Upgraded project target to installed **Unity 6000.6.10f1** (`ProjectVersion.txt`, `Packages/manifest.json` URP 17.6.0 / InputSystem 1.20.1 / Addressables 2.11.2 / UGUI 2.6.0 / TestFramework 1.8.0 / MessagePipe 1.8.2).
- Fixed real compile errors uncovered by Unity's Roslyn build:
  - Added missing `AnalyticsConsentGranted` property on `PlayerAnalyticsSaveData` (`SaveData.cs`).
  - Added missing `using System;` in `StringExtensions.cs`.
  - Disambiguated `Beatitude.Gameplay.Rendering.RenderMode` vs `UnityEngine.RenderMode` across `PlayerController`, `IsometricCameraController`, `GameplaySessionRunner`, and `MazeRendererTests`.
  - Fixed `CellVisualState.Hidden` (was `Fogged`) in `TilemapMazeRenderer2D.cs`.
  - Fixed lambda discard parameter collision (`_` -> `evt`) and removed duplicate `.As<...>()` calls chained with `.AsImplementedInterfaces()` (VContainer `Conflict implementation type`) in `ProjectLifetimeScope.cs`.
  - Updated `BeatitudeProjectSetup.cs` to Unity 6 APIs (`NamedBuildTarget`, `AndroidApiLevel26`).
- Fixed real runtime/test bugs uncovered by Unity Test Runner:
  - Replaced 31-bit power-of-2 LCG in `SeededRandom.cs` with 64-bit Knuth LCG using upper 31 bits (eliminates period-4 `NextInt(4)` cycle that caused `WilsonsAlgorithm` to loop infinitely).
  - Set default `StartCell (0, 0)` and `EndCell (width - 1, height - 1)` when unset in all 4 maze generation algorithms (`RecursiveBacktracker`, `Prims`, `Wilsons`, `Kruskals`).
  - Fixed `GameplayHUDScreen_AutoHidesWhenMovingAndFadesInWhenStationary` to emit movement events while stepping during movement.
- Generated full Unity project assets via `BeatitudeProjectSetup.RunFromCommandLine`: `Main.unity`, URP pipeline/renderer/volume assets, `CameraSettings.asset`, `PlaceholderOrb.png`, `Packages/packages-lock.json`, and `ProjectSettings/*.asset`.
- Validation evidence (2026-11-24, branch `main`, Unity `6000.6.10f1`):
  - `BeatitudeProjectSetup.RunFromCommandLine`: **exit 0** (0 errors)
  - EditMode (`Beatitude.Tests.EditMode`): **195/195 passed** (0 failed, 0.59s)
  - PlayMode (`Beatitude.Tests.PlayMode`): **6/6 passed** (0 failed, 0.31s)
  - Core CI build (`dotnet build .github/build/Beatitude.Core.csproj -c Release -p:TreatWarningsAsErrors=true`): **0 warnings, 0 errors**
  - `.meta` integrity: **276 assets/folders, 0 missing, 0 orphans, 0 duplicate GUIDs**

## 2026-12-01 first playable journey

Added an authored title, HUD, controls, pause and results to Main, along with a framed 3D board, pickup and goal geometry, and native chimes. Existing saved progress determines the next maze. Boot loads one snapshot for settings and progression. The production container now supplies the default migration and biome unlocks. Saves replace an existing primary file atomically and search rotating backups when the primary is absent.

Validation ran on Windows using Unity 6000.6.10f1 tooling.

- Recompiled all 12 Beatitude assemblies with Roslyn using the installed Unity references. Compiled the stone shader vertex and fragment stages with DXC against the project URP includes.
- The portable .NET 8 test project passed 139 tests. An overlapping run using Unity’s bundled Mono and NUnit passed 149 managed tests, including migration, backup recovery and save retry. Both runs used the working-tree source.
- Checked 291 assets and directories for metadata integrity and validated the main scene references, UXML control names, theme, font and image. Unity batch mode exited with code 198 before importing the final project copy because the installed Editor had no valid license. No device capture, runtime performance measurement or signed build was produced.
- Added a PlayMode test covering the real menu, keyboard movement, pause, results, persistence and reopening. It places the player in the corridor adjacent to the exit before using keyboard input to finish. It uses a temporary save directory and loads a legacy save.

### Title illustration

The built-in image generator supplied `Assets/_Project/Resources/Sanctuary/StoneSanctuary.png`. Generation prompt

> Square title illustration for Beatitude, a serene marble maze game. A miniature rose sandstone labyrinth suspended on a single stepped plinth, a turquoise pearl and a tall sunlit brass arch, seen from an elegant isometric angle. Warm ivory sky, low terracotta terraces, long soft shadows, small distant sun. Architectural print with subtly grained gouache surfaces. Centered solitary monument with ample negative space. No text, borders or interface.
