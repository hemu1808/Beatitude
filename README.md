# Beatitude

## Internal playtest

See the [playtest guide](Documentation/PLAYTEST.md) for the five chapters, UTC daily maze, save compatibility, device checks and development builds. In PowerShell, run `./Tools/validate-beatitude.ps1 -PortableOnly` for the checks that work without an Editor license.

Gyroscope tilt-to-roll maze game for iOS/Android (Unity 6000.6, URP, VContainer, MessagePipe, UniTask).

### Try twelve mazes in a browser

Open `artifacts/Beatitude.html` after the portable checks, or download and extract **beatitude-mazes** from a successful GitHub Code Quality run. To build just this file with .NET 8, run `dotnet run --project Tools/MazePreview/MazePreview.csproj -c Release`.

Use the arrow keys, WASD, a tap or a swipe to move one cell. **Hint** marks the next steps and **Follow route** walks to the arch. Enable **Route via crystals** for a full collection run. Sound starts off. The file works offline and leaves saves and scores untouched. It shares the game's generator, crystal placement, solver, lantern and chimes. Use Unity to test rolling, tilt, surface forces and rendering. See the [playtest guide](Documentation/PLAYTEST.md#browser-walkthrough) to export other challenge codes.

## Recheck race timing and scoring

On Windows with an imported Unity checkout, run `./Tools/test-managed.ps1 -FullSweep`. The suite simulates five frame schedules and compares direct and collection routes against independent forward searches on 16,000 boards. The default managed run samples 160 boards. See [playtest evidence](Documentation/PLAYTEST.md#validation-evidence) for results and remaining device checks.

## Practice and replay coaching

In the Unity game, choose **Pause → Practice here** to mark a spot. Use **Retry checkpoint** after a difficult turn or from the results screen. **Move checkpoint** replaces the previous spot. Practice is unranked and lasts until you restart or leave the maze.

After a recorded run, open **Watch replay**. **Go to section** pauses at the start of the longest section or the biggest time loss against the comparison ghost. **Next section** steps through the other sections. Times are estimates from the recorded positions. Exploring a side passage adds time to its section.

In **Controls**, tap **Touch · Classic** or **Tilt · Classic** to change steering. **Precision** makes small corrections gentler. **Short reach** needs less thumb travel or tilt. The game remembers touch and tilt independently.

**Controls** includes separate **Larger text** and **High contrast** options. High contrast also changes the floor and walls when you return to the board.

## Chapter finales

Play through the journey or select a puzzle from **Challenges**. Open `artifacts/Finales.html` after portable validation to play just the finales. The command `dotnet run --project Tools/MazePreview/MazePreview.csproj -c Release -- artifacts/Finales.html --finales` builds this gallery separately.

| Maze | Finale | Direct moves | All crystals | Mechanic |
|---|---|---:|---:|---|
| 5 | Sun Vault | 30 | 48 | Choose a passage at each sun and explore the outer halls. |
| 10 | Bell Garden | 31 | 39 | Link a sliding wall to a turning bridge. |
| 15 | Prism Stair | 20 | 44 | Coast over ice and brake on stone before the hairpins. |
| 20 | Eclipse Well | 27 | 61 | Use a one-shot portal and retrace the hidden bend by lantern light. |
| 25 | Sky Loom | 32 | 76 | Navigate a four-way wind platform between icy runs and sand pads. |

## Hanging Garden campaign

Mazes 6 and 7 use generated layouts. The next three introduce the bridge, a remote switch, and a finale that combines both. A saved generated board keeps its place when you upgrade. After maze 10, the journey continues in Crystal Cavern.

| Maze | Puzzle | Direct moves | All crystals |
|---|---|---:|---:|
| 8 | Garden Duet | 16 | 16 |
| 9 | Reed Court | 21 | 25 |
| 10 | Bell Garden | 31 | 39 |

Only journey clears advance the chapter. Open **Challenges** to try any of the three puzzles separately, or replay a completed maze from the island map. These puzzles have no race ghosts or leaderboard entries.

Open `artifacts/HangingGarden.html` after portable validation to play the chapter offline. **Route via crystals** and **Follow route** show the full solution. The walkthrough remembers cleared puzzles until you replay the chapter or reload the page. To build just this file, run the following command.

```powershell
dotnet run --project Tools/MazePreview/MazePreview.csproj -c Release -- artifacts/HangingGarden.html --gardens
```

## Maze Designer and Bell Garden

For the other four islands, choose **Beatitude → Maze Designer → Stone, Crystal, Void and Cloud**. Toggle walls and paint crystals, ice, sand, sun forks, a portal pair or a wind hub. The editor checks connectivity and full collection par before export. Both designers use the same unranked Workshop slot in Challenges.

Play **Challenges → Bell Garden** in Unity. Find the blue switch on the west side to lower the sliding wall. Gather both crystals south of the river and return to the gold plate to turn the bridge. Each crystal opens a water lily. The shortest clear takes 31 moves. Detour to the northern crystal before the arch for a 39-move full collection.

In the Unity Editor, open **Beatitude → Maze Designer → Garden**. Start with any Garden template or a blank 5×5 to 12×12 board. Select two neighboring tiles to change a passage, then place the objectives and mechanisms. Step through **Direct** and **All crystals** to compare routes. The [designer playtest guide](Documentation/PLAYTEST.md#maze-designer-and-bell-garden) covers validation, file export and the Workshop slot.

## Garden Duet

Choose **Challenges → Garden Duet** in the game. Visit the two crystals in either order, then roll onto the gold diamond. As the melody resolves, a bridge turns across the water. Cross it and take either path to the arch. **Hint** points toward the next objective. The shortest solution takes 16 moves.

This offline puzzle leaves your journey, daily streak, mastery and race records unchanged. It supports restart, replay and Reduce motion. [Hear the 15-second audio preview](Documentation/AudioDesign.md#garden-duet).

## Offline challenges

Open **Challenges** to generate a board or paste a code. Try **B1-1GH1-Y9BD-3Z** for an 8×8 Obsidian Void maze. Choose **Copy** on the challenge card, pause screen or results screen to share the layout. The clipboard contains only the code.

In Obsidian Void the pearl reveals corridors up to four steps away. Explored paths stay dim and the arch remains visible. Choose **Controls → Show full Void maze** to see the whole board. Reduce motion also enables the full view.

The race clock advances with the pearl at 50 steps per second. For a quick clear, aim for the direct par. Collect every crystal and the efficiency bonus uses the shortest legal route through all of them. Try **B1-0000-7T80-5K** for a 10-move direct route and a 24-move crystal route. Compass still requires an unassisted clear at direct par.

Use **Race your time** after a clear to replay the same board with a white and violet ring following your fastest run. Use **Controls → Show best run** to hide it. **Reduce motion** also hides the ring. Playing by code or racing again leaves campaign progress, adaptive difficulty and daily streaks unchanged.

Choose **Watch replay** on results to review the latest run. Drag the timeline to seek or switch between 0.5×, 1× and 2×. When two recordings are available, the teal pearl shows your last run and the plum ring shows the rival or previous best. In Challenges, **Watch best** plays the saved record even after a slower rematch. The most recent ten boards keep their best runs across launches. Comparisons use the current session. In a results replay choose a section and **Practice this section**. The game restores the last half-second checkpoint at or before its start. Practice cannot change records or progress. Saved ghosts from previous sessions contain positions only.

Open **Controls** with gyro or accelerometer selected. Calibrate at a comfortable angle, then tilt each way. The dot and direction label show the steering signal. Return to neutral and check that the label reads **Centered**.

The journey introduces Sun Court at maze 4, Frost Bend at 13, Dusk Crossing at 18 and First Wind at 21. Existing attempts keep their saved layout. After the first five boards, generated campaign mazes adapt to route complexity and your recent play. Hints and repeated restarts keep a fast finish from immediately raising difficulty.

In Controls, use the visibility preset for larger text, high contrast and reduced motion. **Controls · Standard** cycles through left and right thumb layouts with short-reach touch steering. Returning to Standard moves the buttons back. Select your steering profile independently. Tilt players can reverse the vertical axis. Recalibrate after rotating the screen.

For optional server replay, see [verified weekly races](Server/README.md#verified-weekly-races). Both local and online ties favor fewer moves.

**Backing up a long journey** — Copy the entire save directory, including `save.history` and the three backup slots when present. Once either scores or times exceed 512 records, older builds cannot read the new local format. See [data and compatibility](Documentation/PLAYTEST.md#data-and-compatibility).

## Journey and sound

Open the chapter name to turn the island map. Choose a recorded board to replay, check eight mastery goals, or cycle through unlocked pearls and trails.

In play, **Hint** shows up to four steps for five seconds. The default route heads to the arch. Choose **Controls → Route via crystals** to visit every remaining crystal first. The dots update as you move, including after a plate or a portal. Changing the preference keeps the run eligible for ranking. Pressing **Hint** immediately marks the attempt as assisted, which keeps it out of ghost records and online standings.

Each crystal adds notes to an island theme. The Garden pressure plate changes the harmony. Reaching the arch completes the phrase and unlocks **Use island theme** in that island's music box. Previous clears count too. Loading a theme is optional, and **Undo edits** restores your own tune while the box is open.

Choose **Compose a melody** on any island and tap the eight pads to cycle through five pentatonic notes and rests. Your melody alternates with the island's original theme in play. **Undo edits** restores the pattern you opened, **Original score** clears it, and **Back** saves changes.

Open **Controls** to adjust the master, music and effects mix. To hear a one-minute [preview of all five soundscapes](Documentation/AudioDesign.md), run `dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release` with .NET 8. The generated file is `artifacts/Beatitude.wav`.

### Audio checks and listening room

With .NET 8, PowerShell and Node.js 22, run `./Tools/validate-beatitude.ps1 -PortableOnly -RequireNode` from the project root. Open `artifacts/AudioQuality.html` to switch between the complete soundtrack and isolated effects, seek by biome and review peak levels. Keep the HTML and audio files together. For an optional A/B comparison, copy an earlier 60-second render to `artifacts/Previous.wav` before running the checks.

The Code Quality workflow runs the same command on pushes and pull requests to main. The **beatitude-audio** artifact contains both WAVs and the HTML, Markdown and JSON results.

## Weekly race and optional online play

Choose **Challenges → Weekly race & online** for the weekly maze. It changes at midnight UTC on Monday and can be played offline. The optional [Node service](Server/README.md) adds shared top-50 boards, rival ghost races and manual cross-device backup and restore. To test on the same machine with Node 22 or later, run `node Server/server.mjs`. Nothing is uploaded automatically.

## First-time setup

1. Install **Unity 6000.6.10f1** via Unity Hub with the **Android Build Support** and **iOS Build Support** modules.
2. Install Git LFS (`git lfs install`), then clone.
3. Unity Hub → **Add → Add project from disk** → select this folder. The first import resolves packages (including git-URL packages, so git must be on PATH).
4. Open `Assets/_Project/Scenes/Main.unity` and press **Play** — select **Play** on the title screen and use WASD or the arrow keys to roll the pearl to the golden arch. Open **Controls** from the title or pause screen to choose an input method, calibrate tilt, adjust sensitivity and sound, or turn off haptics and camera shake. Select **Done** to save your preferences. Finishing a maze saves your progress before you choose **Next maze**. (To re-run or repair project setup at any time, use **Beatitude → Setup → Run Project Setup**.)

Headless alternative for step 4:

```
Unity -batchmode -projectPath . -executeMethod Beatitude.EditorTools.BeatitudeProjectSetup.RunFromCommandLine -logFile -
```

## CI secrets (GitHub → Settings → Secrets → Actions)

| Secret | Used by |
|---|---|
| `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | all Unity jobs ([activation guide](https://game.ci/docs/github/activation)) |
| `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` | Android CI and candidate builds |
| `IOS_CERTIFICATE_BASE64`, `IOS_CERTIFICATE_PASSWORD`, `IOS_PROFILE_BASE64` | iOS candidate signing in the mobile-release environment |

For a signed release candidate, see the [environment configuration and checks](Documentation/PLAYTEST.md#signed-mobile-candidates). The workflows archive packages and symbols without publishing to a store.

## Tests

With the .NET 8 SDK, run `dotnet test .github/build/tests/Beatitude.Core.Tests.csproj -c Release` to exercise the portable maze, state, scoring and utility tests.

On Windows, after importing this checkout in Unity, run `./Tools/test-managed.ps1` in PowerShell. It recompiles the project and runs the portable suite plus managed gameplay, input, audio and save tests without starting the Editor. See [Windows checks](Documentation/PLAYTEST.md#reproducible-checks-on-windows) for prerequisites and reports.

Run `./Tools/validate-beatitude.ps1` with a licensed Editor for the full Unity EditMode and PlayMode suites. These include a journey through the production Main scene and a relaunch using an isolated save directory.

## Adding assets outside the editor

Unity creates `.meta` files automatically. If you add files under `Assets/` without opening Unity, run
`pwsh Tools/generate-meta-files.ps1 -ProjectRoot .` — CI rejects missing or orphaned `.meta` files.

## Docs

- [Active engineering roadmap](Documentation/ROADMAP.md#active-roadmap) — Unity and device checks, campaign design, accessibility, verified races and release preparation
- [Documentation/Architecture.md](Documentation/Architecture.md) — layers, dependency rules, phase decisions
- [codex.md](codex.md) — engineering dossier and validation/implementation ledger
