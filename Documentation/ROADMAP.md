# Beatitude engineering roadmap

## Active roadmap

Updated 22 December 2026 · Unity `6000.6.10f1` · [Playtest guide](PLAYTEST.md) · [Runtime architecture](Architecture.md#current-runtime)

**Start with the Unity license.** The last Editor run exited with code 198 before PlayMode. The [managed test results](PLAYTEST.md#validation-evidence) include a sweep of 16,000 generated boards. Gameplay in the Unity scene and on phones still needs verification.

Keep each item open until its check passes. Record the build, device or test environment and outcome in the playtest guide. The older sprint plans below are historical.

### Unity and phone validation

- [ ] **Activate the Unity 6000.6.10f1 license — blocked at last attempt.** Activate a valid Editor entitlement, open the checkout and confirm the project imports. Run [the Unity validation script](PLAYTEST.md#reproducible-checks-on-windows) and retain the EditMode and PlayMode reports.
- [ ] **Verify actual gameplay, rendering and physics — pending.** Play the Main scene from first movement to a saved clear. Check collision, ice, wind, portal jumps, moving walls, bridge timing and practice retries. Verify that visible passages match the collision grid and that replay and HUD controls remain usable in both orientations.
- [ ] **Test gyroscope calibration on physical devices — pending.** On Android and iOS, calibrate in a comfortable pose and check all four directions against the reticle and pearl. Repeat after recalibration, rotation and suspend/resume. Check for drift and stale input, then compare accelerometer and touch fallback. Use the [controls checklist](PLAYTEST.md#timing-and-controls).

### Campaign and puzzle design

- [ ] **Advanced maze designer — Garden tools implemented, Editor review pending.** Follow the [designer checklist](PLAYTEST.md#maze-designer-and-bell-garden). Verify undo, both route previews, blocked export, file round trips and loading a custom Workshop board in Challenges.
- [ ] **Advanced environmental puzzles — Bell Garden implemented, scene review pending.** Check the remote switch, sliding wall, crystal order and rotating bridge in the [Main scene playtest](PLAYTEST.md#play-bell-garden). Compare hints, collisions and practice retries while each mechanism is moving.
- [ ] **Handcrafted campaign progression — Hanging Garden implemented.** Complete the [campaign playtest](PLAYTEST.md#hanging-garden-campaign) for mazes 8–10, including older saves and replay from the map. Review the learning curve with players and extend the approach to the other chapters.
- [ ] **Chapter finales — all five implemented, Unity review pending.** Run the [finale checks](PLAYTEST.md#chapter-finales) in the Main scene and on phones. Verify the older maze 5 save, map replays, hint readability, biome unlocks, checkpoints and the return to Stone Sanctuary at maze 26.

- [ ] **Finale music — implemented, listening review pending.** Run `dotnet run --project Tools/ScorePreview -- artifacts/FinaleMusic.wav --finales` to hear the five arrangements. In Unity, collect all crystals to hear the answering notes, reach the arch, then open the map music box. Check that Use finale melody and Undo preserve the original composition. Practice and standalone clears must leave locked music locked.

### Biomes and presentation

- [ ] **Fog of war in Obsidian Void — implemented, awaiting visual verification.** Check the [existing lantern](PLAYTEST.md#obsidian-void-lantern) in Unity and on phones. It should illuminate corridors up to four open steps from the moving pearl, leave explored paths dim and keep the arch visible. Check walls, portal landings, restart, Reduce Motion and Show full Void maze.
- [ ] **Biome-specific artwork — perimeter relief and preview skylines implemented.** Inspect the terracotta towers, draped planters, ice spires, suspended stones and tiered roofs at the corners and check the wall friezes in Unity. Compare all five at phone size and check that the pearl, crystals, mechanisms and exit remain easy to distinguish.
- [ ] **Living environments — reactive weather and Garden lilies implemented.** Verify the garden rain clears on full collection, Void motes rise and Cloud wisps drift. Check pickups and rewinds with effects reduced.
- [ ] **Advanced visual effects — responsive sun, material highlights and passage lights implemented.** In Unity, inspect the pearl, gate, rotating bridge and final arch with partial and full collections. Check that lantern masking remains intact and no light carries across restarts. Check visual clarity, frame cost and reduced-motion behavior on the same boards.

### Accessibility and competition

- [ ] **Accessibility and localization — core journey in English, Spanish and French.** Cycle Language in Controls and verify saved selection, tilt labels, hints, results, visible focus and scrolling with large text. Check small screens and keyboard navigation. Translate the remaining atlas, music box, online, challenge and replay panels and verify Japanese glyph coverage before offering Japanese. Assistive technology and native speaker review remain open.
- [ ] **Server-verified ghost competitions.** Online scores are currently player-reported. Version the rules, board definition and tick input stream. Replay submissions on the server to derive the finish tick and score. Test valid runs, altered times, illegal movement and incompatible versions. Keep unverified ghosts separate from competitive rankings.

### Mobile optimization and release preparation

Use the [device and release checklist](PLAYTEST.md#device-and-release-gates) to record evidence for each item.

- [ ] **Mobile profiling and optimization — decorative mesh cadence and development frame reports implemented.** Follow the [sampling instructions](PLAYTEST.md#mobile-frame-sampling). Profile CPU, GPU, allocations, memory and thermal behavior on supported Android and iOS devices. Include large campaign boards, effect-heavy scenes, saving and 30 level transitions. Recheck the same scenarios after fixes.
- [ ] **Verify sustained 60 FPS.** Run 20 minutes of gameplay on each supported device. Record display refresh rate, frame-time percentiles, dropped frames and thermal slowdown against the 16.67 ms frame budget. Document any device that misses the target.
- [ ] **Configure release signing and mobile CI/CD — manual candidate workflows implemented.** Configure [signing environments](PLAYTEST.md#signed-mobile-candidates), run both platforms, inspect package identities and validate symbolication. Verify clean installation, upgrades and rollback before distribution.
- [ ] **Conduct real-player usability testing.** Observe five new players using touch and tilt. Record time to first movement, wall stalls, assistance, first clear and voluntary second starts. Compare with the initial targets of four unassisted clears and three second starts, then retest the main points of friction.

---

## Historical plans

The December 2 and November 24 snapshots and original sprint sequence describe earlier builds. Use the [active roadmap](#active-roadmap) for current priorities.

> 15 December 2026. The [playtest guide](PLAYTEST.md) records the current implementation, validation evidence and open device gates. Earlier milestones below are historical.

> **Owner:** Project Lead & Engineering
> **Last Updated:** 2026-12-02
> **Engine Target:** Unity `6000.6.10f1` (URP 17.6, Input System 1.20, VContainer 1.19, MessagePipe 1.8.2, UniTask 2.5.11, UI Toolkit)
> **North Star:** *Monument Valley*-caliber architectural aesthetics, diegetic UI, musical procedural/adaptive soundscape, tactile mobile game feel, and clean reusable SOLID/MVVM architecture.

---

## Playable Stone Sanctuary as of December 2

The main scene now contains an inspectable UI Toolkit document. The title screen opens a five-by-five first maze. The isometric board uses a turquoise pearl, visible crystals, a brass exit arch and one material for the floor and walls. Controls support live movement sensitivity, tilt calibration, volume, haptics and reduced camera shake. On short screens the preferences scroll above the action buttons. The HUD shows crystals collected and the total placed in the current maze. Completion saves progress, offers retry on write failure, and waits for the player to continue.

Startup checks the primary save, then available backups in recovery order. If the selected generation was written by a newer build, the player sees an update message and can retry. A damaged primary can be replaced after recovery while retaining the readable backup.

The local verification pass compiled all 12 assemblies against Unity’s cached references. The .NET run passed 140 tests, and a separate Mono/NUnit run passed 156 managed tests with overlapping coverage. The asset check resolved 291 assets and folders, including the main scene’s UI references. Unity exited with code 198 before starting PlayMode because the workstation had no Editor entitlement.

**Next release gates**

1. Run the EditMode and PlayMode suites with a licensed Unity 6000.6.10f1 editor. The main-scene fixture covers the first tilt journey, controls in a short panel, restarting after a settings change, newer-save recovery and completing a maze.
2. Capture the title, in-game HUD and controls on a notched phone in portrait and landscape. Check touch and tilt, background and resume, and persistence across relaunch on Android and iOS.
3. Profile a 20×20 maze on target hardware, then build signed release candidates and verify installation and upgrade over the previous version.

## 1. November 24 baseline

### Completed & Verified Foundations
- [x] **Layered Clean Architecture (11 assemblies):** `Core` (pure C#, zero `UnityEngine`), `Infrastructure.Events`, `Systems`, `Audio`, `VFX`, `Infrastructure`, `Gameplay`, `UI`, `Infrastructure.DI`, `EditorTools`, `Tests` (`EditMode` + `PlayMode`).
- [x] **Core Logic & Algorithms:** 4 maze generators (`RecursiveBacktracker`, `Prims`, `Wilsons`, `Kruskals`), `MazeSolver` (BFS), `AStarPathfinder` (array-backed binary heap), `MazeDifficultyAnalyzer`, `AdaptiveDifficultyEngine`, `ScoreCalculator`, `ComboMultiplier`, `GameStateMachine`, `Result<T,E>` / `Option<T>`, deterministic 64-bit `SeededRandom`.
- [x] **Unity 6000.6.10f1 Project & CI Readiness:** `ProjectVersion.txt`, `Packages/manifest.json` + `packages-lock.json`, 276 deterministic `.meta` files, `.gitattributes` (Unity YAML text + binary LFS), `BeatitudeProjectSetup` automated bootstrap, `Main.unity`, URP assets, GitHub Actions CI workflows (`code-quality`, `unit-tests`, `build-android`, `build-ios`).
- [x] **Critical Runtime & Compile Bugs Fixed:**
  - Fixed VContainer `Conflict implementation type` duplicate `.As<I...>()` registrations and `[DefaultExecutionOrder(-5100)]` scope ordering.
  - Fixed `SeededRandom` 31-bit LCG low-bit period-4 bug (caused `WilsonsAlgorithm` infinite loop).
  - Fixed unset `StartCell` / `EndCell` in all 4 maze algorithms so levels are solvable and completable.
  - Fixed `SaveData.AnalyticsConsentGranted`, `RenderMode` ambiguity, `CellVisualState.Hidden`, `StringExtensions`, and Unity 6 APIs.
- [x] **Automated Test Baseline:** **195/195 EditMode tests** (0.59s), **6/6 PlayMode tests** (0.31s), and **Core CI build** (`0 warnings, 0 errors`).

### Presentation issues recorded on November 24

The original review identified five issues. The December 2 status above tracks the fixes and the checks still due.
1. **Visuals are flat 2D untextured squares:** `GameplaySessionRunner` defaults to `TilemapMazeRenderer2D` (1×1 solid color quads). Even `MeshMazeRenderer3D` uses default URP Lit, which ignores mesh vertex colors and renders flat grey with no architectural depth, bevels, pedestals, fog, lighting, or post-processing.
2. **Zero rendered UI exists:** All 7 `IScreen` classes (`MainMenuScreen`, `GameplayHUDScreen`, `PauseScreen`, `LevelCompleteScreen`, `SettingsScreen`, `CalibrationScreen`, `LeaderboardScreen`) are pure C# state models with **no UI Toolkit `.uxml`/`.uss` or Canvas views** attached.
3. **100% silent:** `FMODAudioService` compiles out audio behind `#if FMOD_LIVE` with no sound banks and no Unity runtime fallback synthesizer.
4. **Missing world objects & VFX:** Collectibles exist in `CollectibleRegistry` data only (never spawned visually), special tiles/mechanisms aren't placed or animated in the world, orb has no glow/shadow/trail/squash-stretch, and there is no URP Post-Processing Volume (Bloom, Vignette, Color Grading).
5. **Controls & Camera feel raw:** Camera doesn't frame the maze cleanly in isometric 3D, and in Editor `TouchJoystickInputProvider` (priority 50) masks `KeyboardInputProvider` (priority 25) instead of seamlessly accepting both keyboard and pointer/touch.

---

## 2. Senior Engineering & Quality Standards (Enforced Across All Sprints)

Every new component must follow these production rules:
1. **Strict MVVM / Headless Logic Separation:** Domain logic and UI state stay in pure testable C# (`Core` / `UI/Screens`). Visual MonoBehaviours and UI Toolkit Views are thin, stateless binders driven by events and data.
2. **Data-Driven via ScriptableObjects (`ThemeSO`, `ChapterSO`, `AudioPaletteSO`, `VfxPaletteSO`):** Never hardcode colors, timing curves, audio pitches, or layout numbers in scripts. Every biome palette, lighting rig, post-processing preset, and musical scale must be tweakable live in the Inspector.
3. **Zero-Allocation Hot Paths & Pooling:** Use `UnityEngine.Pool.ObjectPool<T>` for particles, ripples, collectibles, and floating toasts; use `MaterialPropertyBlock` instead of instantiating materials; target **0 B GC alloc/frame** during rolling gameplay.
4. **Reusable Component Library (`Assets/_Project/Scripts/Shared/` & `UI/Toolkit/`):**
   - Reusable UI controls: `DiegeticButton`, `SundialArcElement` (custom vector `VisualElement`), `GlyphBarElement`, `FrostedCard`, `AnimatedModal`, `ThemeBinder`.
   - Reusable visual utilities: `SpringMotion`, `SmoothValue`, `ShaderPropertyIds` (hashed `Shader.PropertyToID`), `PooledVfxInstance`, `CameraFramingUtility`.
5. **Test Guardrails:** Every new system adds EditMode unit tests, plus a **PlayMode scene-boot smoke test** loading `Main.unity` to verify zero VContainer exceptions, zero console errors, valid maze geometry, and non-zero frame rendering.
6. **Performance Budgets (Mid-range Mobile Target — 60 FPS):**
   - Draw calls: `< 40` (batched procedural maze mesh + instanced collectibles/decor)
   - Triangles: `< 50k` per level
   - Frame time: `< 12 ms` CPU+GPU (headroom for 60 FPS; `< 7 ms` for 120 Hz devices)
   - Cold boot to interactive menu: `< 2.5 s`

---

## 3. Master Plan of Action (Execution Sprints)

---

### SPRINT 1 — Monument Valley Isometric 3D Visuals, Custom Shaders & Lighting
**Goal:** Pressing Play immediately looks like a serene, luminous, hand-crafted *Monument Valley* architectural diorama — not flat squares.

#### How (Technical Design)
- **Switch default presentation to Orthographic Isometric 3D (`RenderMode.Mode3D`):**
  - Camera angle: true isometric `Quaternion.Euler(35.264f, 45f, 0f)` (orthographic), auto-framed via `CameraFramingUtility` to fit the entire maze + architectural plinth with breathing room, plus subtle damped follow & tilt-parallax.
- **Custom URP Monument Valley Shader (`Assets/_Project/Shaders/BeatitudeArchitectural.shader`):**
  - Custom HLSL URP Lit/Stylized shader (no fragile ShaderGraph version drift) supporting:
    - Per-vertex colors (`COLOR`) for batched single-draw-call rendering.
    - **Tri-tone directional face shading** (crisp illuminated top face, warm mid-tone left face, cool shaded right face — the exact *Monument Valley* palette separation).
    - **Vertical height gradient** (soft pastel mist/void fade along the bottom of deep architectural columns).
    - **Crevice ambient occlusion** baked directly into floor/wall base vertex colors during mesh generation.
    - **Soft rim highlight & subtle paper/stone micro-grain** so surfaces feel tactile, never plastic.
- **Architectural 3D Maze Builder (`MeshMazeRenderer3D` upgrade):**
  - Beveled top-cap wall prisms + deep floating architectural plinth/foundation extending downward into pastel mist (so the maze floats like an island monument in the sky).
  - Raised carved start pedestal (mint glow ring) and tiered **Sanctuary Goal Altar** (pulsing amber beacon + rising light spire).
  - Decorative architectural accents at maze corners & dead ends (slender obelisks, recessed arches, floating stepping blocks — purely visual, zero gameplay obstruction).
  - Staggered spring-eased **tile/monument rise animation** when a level loads.
- **Luminous Marble Player Orb (`PlayerVisuals` + `PlayerAnimator` + `PlayerTrailEffect`):**
  - 3D glossy translucent pearl/cyan sphere (`BeatitudeOrb.shader` with Fresnel rim glow + inner core) + real-time **soft contact shadow decal** on the floor directly underneath + `Point Light` illuminating nearby walls + tapered luminous ribbon trail + velocity-driven roll rotation & wall-impact squash-and-stretch.
- **Visible Collectibles in 3D:**
  - Spawn rotating, bobbing golden **octahedron harmonic crystals** (`CollectibleView` pooled via `ObjectPool<CollectibleView>`) with soft halo glow at every cell in `CollectibleRegistry`, synced to `CollectiblePickedUpEvent`.
- **URP Post-Processing & Sky Backdrop:**
  - Dedicated `Global Volume` driven by `BiomeDefinition.PostProcessing` (soft warm Bloom `threshold=0.9`, subtle rounded Vignette, filmic ACES Tone Mapping + gentle Color Grading).
  - Custom gradient skybox/backdrop shader (`BeatitudeSkyGradient.shader`) smoothly crossfading between biome palettes when changing chapters/biomes.

#### Sprint 1 Checklist
- [ ] Create `BeatitudeArchitectural.shader`, `BeatitudeOrb.shader`, and `BeatitudeSkyGradient.shader` (URP 17 HLSL).
- [ ] Upgrade `MeshMazeRenderer3D` with beveled walls, deep floating monument plinth, baked vertex AO, corner pillars, start pad, and goal sanctuary altar.
- [ ] Add `CollectibleVisualSpawner` (pooled rotating/bobbing golden octahedrons + glow halos).
- [ ] Upgrade `Player` in `Main.unity` to 3D marble orb with Fresnel shader, contact shadow, point light, ribbon trail, and squash/stretch + roll animation.
- [ ] Configure true isometric orthographic camera (`35.264° × 45°`), `CameraFramingUtility` auto-fit, subtle follow, and `Global Volume` (Bloom, Vignette, Color Grading).
- [ ] Switch `GameplaySessionRunner` default to `RenderMode.Mode3D` with live 2D/3D hot-swap toggle and smooth biome backdrop transitions.
- [ ] Author 5 `BiomeDefinition` ScriptableObject assets (`Stone`, `Garden`, `Crystal`, `Void`, `Cloud`) under `Assets/_Project/Settings/Biomes/`.

---

### SPRINT 2 — God-Tier Diegetic UI System (Unity UI Toolkit + Custom Vector Controls)
**Goal:** Replace "no UI" with a serene, architectural, museum-grade UI system inspired by *Monument Valley*, built on reusable UI Toolkit components bound cleanly to the existing `IScreen` ViewModels.

#### How (Technical Design)
- **Why UI Toolkit (`.uxml` + `.uss` + `UIDocument`) for Unity 6:**
  - Resolution-independent vector styling, Flexbox layout, crisp SDF typography, CSS-like transitions, theme variables (`--bg-surface`, `--accent-gold`, `--text-primary`), and zero Canvas rebuild overhead on mobile.
- **Reusable UI Component Kit (`Assets/_Project/Scripts/UI/Toolkit/Components/`):**
  - `SundialArcElement : VisualElement` — custom `Painter2D` vector arc representing elapsed/target time smoothly on the screen edge (no noisy digital countdown!).
  - `CollectibleGlyphBar : VisualElement` — diamond/star architectural glyphs that illuminate with golden bloom as collectibles are gathered.
  - `ArchitecturalButton : VisualElement` — geometric pill/diamond button with spring press scale, hairline gold border, subtle shimmer, and tactile audio/haptic feedback.
  - `TransitionCurtain : VisualElement` — full-screen soft pastel/obsidian geometric wipe with chapter title card ("I · STONE SANCTUARY") between levels.
  - `BiomeThemeStyler` — listens to `BiomeChangedEvent` and swaps USS theme classes cleanly across all screens.
- **7 Complete Bound Views (`Assets/_Project/UI/Screens/*.uxml` + thin `*View.cs` binders):**
  1. **Main Menu (`MainMenuView`):** Floating serene title (`B E A T I T U D E`, generous letter-spacing, thin geometric emblem) rendered **over a live slowly-orbiting 3D miniature sanctuary diorama** in the background — primary *Begin Journey*, *Daily Sanctuary*, *Chapters*, and subtle corner icons for *Settings*, *Calibration*, *Leaderboard*.
  2. **Gameplay HUD (`GameplayHUDView`):** Diegetic & ultra-minimal — top-left chapter/level Roman numeral + `CollectibleGlyphBar`, edge `SundialArcElement`, subtle top-right pause glyph & 2D/3D/hint icons; **auto-fades to 0 opacity while rolling** (`GameplayHUDScreen.CanvasGroupAlpha`) so the maze owns 100% of the screen.
  3. **Pause Overlay (`PauseView`):** Translucent warm frosted backdrop (`rgba(20,15,10,0.78)`), *Resume*, *Restart*, *Calibrate Gyro*, *Settings*, *Return to Sanctuary*.
  4. **Level Complete (`LevelCompleteView`):** Celebratory harmonic summary — glowing collectible glyphs, animated score count-up, star/efficiency emblem, *Next Sanctuary* & *Replay*.
  5. **Settings (`SettingsView`):** Clean sliders for Master/Music/SFX, Input Mode selector (`Auto / Gyro / Touch / Keyboard`), Gyro Sensitivity & Smoothing, Render Mode (`3D Isometric / 2D Classic`), Accessibility toggles (Reduced Motion, High Contrast, Colorblind Palette, Large Text), Language selector.
  6. **Gyro Calibration (`CalibrationView`):** Visual 3-step animated phone-tilt guide bound to `CalibrationScreen`.
  7. **Leaderboard & Daily Sanctuary (`LeaderboardView`):** Clean architectural ranking cards for local best runs and daily challenge streak.
- **Clean Typography:** Bundle a free SIL-OFL geometric sans/serif font pair (e.g., *Cormorant Garamond* or *Cinzel* for chapter titles + *Inter* / *Plus Jakarta Sans* for clean UI labels) in `Assets/_Project/Art/Fonts/`.

#### Sprint 2 Checklist
- [ ] Add SIL-OFL Monument Valley-style fonts (`Cinzel`/`Cormorant` + `Plus Jakarta Sans`) and base `BeatitudeTheme.uss` design tokens.
- [ ] Build reusable UI Toolkit controls: `SundialArcElement`, `CollectibleGlyphBar`, `ArchitecturalButton`, `TransitionCurtain`.
- [ ] Build `UIRootPresenter` connecting `ScreenNavigator` + `GameStateMachine` to `UIDocument` in `Main.unity` (switch `_skipToGameplay = false` once Main Menu is live!).
- [ ] Author `.uxml` + view binders for all 7 screens (`MainMenu`, `GameplayHUD`, `Pause`, `LevelComplete`, `Settings`, `Calibration`, `Leaderboard`).
- [ ] Wire live rotating 3D diorama camera mode while in `MainMenuState`, smoothly swooping into gameplay framing when tapping *Begin Journey*.
- [ ] Verify responsive layout across 16:9 desktop, 19.5:9 portrait mobile (with safe-area notch insets), and tablet 4:3.

---

### SPRINT 3 — Musical Procedural Soundscape, VFX & Tactile Game Feel
**Goal:** Every interaction feels alive and musical — rolling the orb sounds like a warm marble on carved stone, wall taps chime in a pentatonic scale, pickups play harmonic chords, and impacts ripple visually.

#### How (Technical Design)
- **Real-Time Musical Audio Engine (`ProceduralAudioService : IAudioService`):**
  - Swappable 1:1 with `FMODAudioService` via DI (`#if FMOD_LIVE` uses FMOD; otherwise uses `ProceduralAudioService` so the game sounds incredible out of the box with zero proprietary dependencies!).
  - Synthesizes clean PCM `AudioClip`s at startup + real-time modulated `AudioSource` voices:
    - **Biome Musical Scales:** Each biome maps to its own pentatonic/modal scale (Stone = D Major Pentatonic, Garden = F Lydian, Crystal = A Minor 9th, Void = C Phrygian, Cloud = G Major 7th).
    - `World_WallHit`: Soft woody marimba/kalimba harmonic pluck whose note cycles melodically through the biome's scale and whose volume/brightness scales with `ImpactForce`.
    - `Collect_Orb`: Shimmering ascending bell/harp dyad that rises in pitch with `ComboMultiplier`!
    - `Level_Complete`: Lush 4-note ascending sanctuary resolution chord with warm reverb tail.
    - `World_Roll`: Continuous filtered low-frequency marble-on-stone hum modulated smoothly by orb speed.
    - `Music_Ambient`: Warm evolving multi-oscillator pad drone crossfading chord voicings per biome and responding to `Tension` & `Progress` parameters.
    - `UI_ButtonTap` / `UI_MenuOpen` / `UI_Transition`: Soft ceramic click, carved stone slide, airy whoosh.
- **Pooled VFX System (`VfxManager` + `ObjectPool<T>`):**
  - **Wall Impact Ripple:** Expanding translucent ring + 6–10 soft terracotta dust sparks at contact point.
  - **Collectible Pickup Burst:** Golden radial starlight burst + upward floating light wisps.
  - **Level Complete Celebration:** Vertical sanctuary light beam + rising golden motes + gentle camera zoom/lift.
  - **Ambient Atmosphere:** Biome-matched floating dust motes / blossom petals / crystal glints / mist wisps (respects `AccessibilitySettings.ReducedMotion`).
- **Seamless Controls & Tactile Feel:**
  - Upgrade `InputRouter` with an **Editor Hybrid mode** (or composite provider) so **WASD / Arrow keys AND mouse-drag AND touch** all work simultaneously without fighting each other, while mobile prioritizes Gyro → Accelerometer → Touch Joystick.
  - Add subtle micro-haptics, crisp orb acceleration/deceleration curve, gentle corner-assist sliding (so the orb glides cleanly into narrow corridors instead of snagging on wall corners!).

#### Sprint 3 Checklist
- [ ] Implement `ProceduralAudioService : IAudioService` with per-biome musical scales, ambient pad synth, rolling foley, melodic wall chimes, pickup chords, and ceramic UI sounds.
- [ ] Wire `FMODAudioService` vs `ProceduralAudioService` selection in `ProjectLifetimeScope` (`#if FMOD_LIVE`).
- [ ] Build pooled VFX prefabs/generators: `WallImpactRippleVFX`, `CollectiblePickupVFX`, `LevelCompleteVFX`, `AmbientAtmosphereVFX`, `PortalVFX`.
- [ ] Add corner-assist corridor sliding to `PlayerPhysicsBody` so rolling through tight turns feels buttery smooth.
- [ ] Add seamless Editor hybrid input (WASD/Arrows + Mouse Drag simultaneously) while preserving mobile priority & existing `InputRouterTests`.
- [ ] Add EditMode tests for `ProceduralAudioService` scale mapping/volume control and `PlayerPhysicsBody` corner-assist.

---

### SPRINT 4 — Gameplay Depth, Special Tiles, Escher Mechanisms & 5-Biome Campaign
**Goal:** Turn the procedural maze into a genuinely memorable puzzle game with distinct biome identities, interactive mechanisms, and replayability.

#### How (Technical Design)
- **Campaign & Level Authored Progression (`ChapterCatalogSO` + `LevelBlueprintSO`):**
  - 5 distinct chapters matching the 5 biomes (25 handcrafted/seeded levels + Endless & Daily Sanctuary mode).
  - Progressive mechanic introduction:
    - Ch 1 (*Stone Sanctuary*): Pure navigation, collectibles, learning tilt/momentum.
    - Ch 2 (*Hanging Garden*): **Pressure Plates & Sliding Stone Gates** (`PressurePlateMechanism` + `MovingWallMechanism` with smooth 3D rising/sinking stone blocks + glowing floor rune conduits connecting plate → gate!).
    - Ch 3 (*Crystal Cavern*): **Ice Tiles** (crystalline glazed floor, momentum slides) + **Paired Portals** (`PortalTile` with swirling violet vortex shader & harmonic warp effect).
    - Ch 4 (*Obsidian Void*): **Fog of War** (orb point-light reveals dark obsidian corridors dynamically) + **Conveyor Tiles** (moving luminous chevron tracks).
    - Ch 5 (*Cloud Citadel*): **Rotating Bridges/Platforms** (`RotatingPlatformMechanism`) + combined puzzles.
- **Diegetic Hint System:**
  - Uses existing `AStarPathfinder` to send a flowing ribbon of golden light motes 4–5 cells ahead along the optimal path (no ugly arrows!).
- **Daily Challenge & Seed Sharing:**
  - Wire `DailySeedProvider` into the *Daily Sanctuary* mode with streak persistence in `SaveData.DailyChallenge` and 6-character shareable seed codes.

#### Sprint 4 Checklist
- [ ] Build 3D visualizers for `IceTile`, `SandTile`, `ConveyorTile`, `PortalTile`, `PressurePlateMechanism` (with glowing conduit lines), `MovingWallMechanism`, and `RotatingPlatformMechanism`.
- [x] Share deterministic B1 mechanisms through `MazeFeatures` and place crystals reachable before the exit. Keep the five examples consistent across gameplay, diagrams and the [offline walkthrough](PLAYTEST.md#browser-walkthrough).
- [x] Light four connected steps in *Obsidian Void* with `LanternField` and `VoidLantern`. Preserve a full view for accessibility. Device checks remain open.
- [x] Pulse the gold hint dots along the arch route or the optional full collection route. `MazeSolver` and `CrystalRoute` use breadth-first search on equal-cost moves. Check the pulse and reduced motion on device.
- [x] Wire the daily maze, UTC streak tracking and B1 challenge code entry.
- [ ] Add PlayMode integration tests verifying special tile physics, portal teleportation, mechanism animation, and Daily Challenge persistence.

---

### SPRINT 5 — Code Quality, Reusable Engineering Rigor & Production Ship Readiness
**Goal:** Harden the codebase to 10-year senior studio standards so it ships cleanly to iOS & Android with automated gates.

#### How (Technical Design)
- **Full-Project Code Quality & Static Analysis:**
  - Add PlayMode **DI & Scene Boot Smoke Test** (`MainSceneBootTests.cs`) that loads `Main.unity`, builds `ProjectLifetimeScope` + `GameplayLifetimeScope` + `UILifetimeScope`, steps 10 frames, asserts zero `LogType.Error`/`Exception`, verifies maze mesh vertex count > 0, and verifies player movement.
  - Eliminate all remaining compiler warnings (`AccelerometerInputProvider._isCalibrated`, etc.) and run Roslyn analyzers across all assemblies.
- **Performance & Memory Profiling:**
  - Profile 20×20 mazes on target Android/iOS hardware (or Unity Profiler): enforce `< 40` draw calls, `0 B` per-frame GC alloc in `FixedUpdate`/`Update`, `< 150 MB` total memory.
- **Persistence & Migration Safety:**
  - Add automated forward-migration tests (`v1 → v2 → v3`) and corrupt-file + atomic-backup recovery tests in PlayMode.
- **CI/CD & Mobile Delivery:**
  - Configure GitHub Secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, Android keystore) and verify all 4 GitHub Actions workflows go green on `main`.
  - Add `-assemblyNames Beatitude.Tests.EditMode` / `Beatitude.Tests.PlayMode` filtering in `.github/workflows/unit-tests.yml` so CI doesn't waste time running Unity's internal package tests.
  - Run physical-device gyro calibration & battery/thermal test on Android + iOS.

#### Sprint 5 Checklist
- [x] Add `MainSceneJourneyTests.cs` PlayMode coverage for scene boot, input, pause, completion, persistence and recovery. Licensed execution is pending.
- [ ] Fix remaining minor compiler warnings and audit hot loops for 0 B/frame GC allocations.
- [x] Filter `.github/workflows/unit-tests.yml` to the Beatitude test assemblies and use the Unity version from project settings.
- [ ] Configure GitHub Actions secrets and verify green CI builds (EditMode, PlayMode, Android AAB, iOS Xcode project).
- [ ] Physical device test pass: Android & iOS gyro calibration, safe-area UI, 60 FPS frame pacing, accessibility presets, save/resume across app backgrounding.

---

## 4. Original sprint sequence

| Order | Sprint | User-Visible Impact | Risk Retired |
|---|---|---|---|
| **1** | **Sprint 1 — Isometric 3D Monument Valley Renderer & Shaders** | Transforms the game overnight from flat 2D squares into a luminous 3D architectural diorama | Proves visual bar & mobile URP shader performance early |
| **2** | **Sprint 2 — Diegetic UI Toolkit System** | Gives Beatitude a real Main Menu, HUD, Pause, Level Complete, and Settings experience | Retires UI architecture & responsive mobile layout risk |
| **3** | **Sprint 3 — Musical Procedural Audio, VFX & Game Feel** | Makes rolling, wall taps, pickups, and transitions feel tactile and mesmerizing | Eliminates silence & makes the core loop genuinely fun |
| **4** | **Sprint 4 — Mechanics, Special Tiles & 5-Biome Campaign** | Adds real puzzle depth, progression, portals, gates, and Daily Sanctuary | Proves retention & content pipeline |
| **5** | **Sprint 5 — Hardening, Profiling & Mobile Ship** | Green CI, zero regressions, 60 FPS device builds | Production release gate |
