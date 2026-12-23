# Beatitude internal playtest • 22 December 2026

## What to play

Start with Play. Roll the pearl through Stone Sanctuary and approach the arch. Crystals are optional. The first five boards have 10, 14, 18, 24 and 30 moves on their shortest routes. Use the chapter name to view progress. Restart maze resets the board and timer. Main menu leaves the attempt without completing it. The journey resumes at the start of the current maze.

Daily maze uses a seven by seven Garden board shared by UTC date. A run keeps the date on which it began, including on restart. A second clear on the same day leaves the streak unchanged. Daily results return to the menu without advancing the campaign. Streaks are local to this device.

| Chapter | Starting maze | What to look for |
|---|---:|---|
| Stone Sanctuary | 1 | Pearl and wall clearance, crystal detours, golden arch |
| Hanging Garden | 6 | Gold plate opens a bonus passage. The original route stays valid |
| Crystal Cavern | 11 | Blue inlay lowers drag |
| Obsidian Void | 16 | The pearl lights connected passages. The violet portal jumps forward once and the return path stays open |
| Cloud Citadel | 21 | The teal platform turns between open paths and pushes while aligned. Amber slows the pearl |

The five chapters repeat. Adaptive boards are capped at 12 cells per side for readability. For generated mazes after the first five, the campaign screens fourteen layouts against chapter targets and ranks the seven closest using distance, forks, turns, branch depth, crystal detours and mechanisms. Try restarting twice or asking for a hint, then finishing quickly. Neither should increase difficulty. Leave for a daily challenge and return to check that the same campaign board is waiting. The current size cap, time targets and feedback effects are tuning choices pending observed play. These are initial biome mechanics with shared architecture and palette changes. Each biome still needs an art and game-feel review on a phone.

## Haptics on a phone

1. Enable Haptics. Pick up a crystal, then approach a wall gently, at medium speed and at full speed. Separate impacts by more than a quarter of a second. Check whether the cues feel distinct on each test phone. Holding against the wall should remain quiet.
2. Cross the arch immediately after an impact. The finish cue should still be requested. A retry from a checkpoint should never replay a pickup cue on its own.
3. Turn Haptics off and repeat. On Android, try the system touch feedback switch separately. Verify behavior on both sides of API 30 where possible. Suspend and resume during play, then check that feedback follows the active window.
4. On a Mac with Xcode, run `xcrun --sdk iphoneos clang++ -target arm64-apple-ios15.0 -fobjc-arc -fblocks -fsyntax-only Assets/_Project/Scripts/Audio/BeatitudeHaptics.mm`. In the Unity export, check that the plug-in is compiled into the player and the native symbol resolves. Check the three impact styles and success cue on a supported iPhone.

## Steering profiles

1. Choose Touch Joystick and set sensitivity to 1. Start a drag near either thumb. Compare Classic, Precision and Short reach. At half travel, Precision should give a quarter of the maximum response. Short reach should reach the limit at 60% of the normal drag.
2. Switch to a tilt sensor. The initial choice should still be Classic. Recenter and use the live reticle to check slow corrections, diagonal steering and full travel. Confirm the dead zone still suppresses small tremors. Repeat with gravity input where available.
3. Select different profiles for tilt and touch. Relaunch and check both choices. The keyboard should hide the profile selector and continue to respect sensitivity.

## Practice checkpoints, replay and readability

1. Pause a moving pearl and choose **Practice here**. Confirm the warning appears before marking and the HUD reads **PRACTICE** afterward. Pick up a crystal, retry and confirm it reappears with the previous count, combo and musical layers. Check both a moving and a stationary checkpoint.
2. Mark before using a portal, during a gate opening, on ice and while the Garden Duet bridge turns. Retry each twice. The portal should work again, the gate and deck should resume at the marked progress and collision should match the visible passage.
3. Replace the checkpoint and reach the arch. Choose **Retry checkpoint** from results. Verify the new point is used. Check that campaign level, best ghost, medals, daily streak and difficulty are unchanged. Restart and finish normally to confirm records work again.
4. Open **Watch replay** after an ordinary finish. Try **Go to section**, **Next section**, scrubbing, playback speed and Back. Check a solo run and a slower run against a prior best. Confirm endpoint markers, elapsed time and the comparison label agree. A sparse recording can omit sections.
5. Toggle **Larger text** and **High contrast** separately and together. Check the menu, HUD, Pause, Controls, results and replay in portrait and short landscape. Make sure every action is reachable, the maze remains legible after resuming and both options survive a relaunch.
6. In the Unity Profiler, watch `Beatitude.BoardEffects.Upload` on a stationary board with Reduce Motion enabled. It should disappear on unchanged frames and return after a hint, portal use or wind turn. Check animated weather, wake, hints and portal rings after switching back. Record CPU time and allocations on device before drawing performance conclusions.

## Chapter finales

Open `artifacts/Finales.html` to compare both routes in the offline gallery. In Unity use **Challenges** to replay an individual layout without changing progress. Then finish each finale in the journey, save, reload and replay it from the map. Check that the next slot remains selected and that a valid B1 attempt from an older build retains its original maze.

| Maze | Puzzle | Direct moves | All crystals | Unity checks |
|---|---|---:|---:|---|
| 5 | Sun Vault | 30 | 48 | Try both ways at each sun. Check the older generated save and the Hanging Garden unlock. |
| 10 | Bell Garden | 31 | 39 | Check wall and bridge checkpoints, then enter Crystal Cavern. |
| 15 | Prism Stair | 20 | 44 | Check the three icy straights, stone braking zones and upper detour. Retry on ice and enter Obsidian Void. |
| 20 | Eclipse Well | 27 | 61 | Mark before and after the jump. Turn right at the landing for the northern crystal. Verify the Cloud Citadel unlock. |
| 25 | Sky Loom | 32 | 76 | Rewind mid-turn. Try each side tower, check braking on all four sand pads and enter Stone Sanctuary at maze 26. |

## Hanging Garden campaign

Mazes 6 and 7 are adaptive. On the first visit to Hanging Garden, the next three slots teach the crossing in stages. A valid generated board saved by an earlier version stays in its original slot.

| Maze | Puzzle | What to try | Direct | All crystals |
|---|---|---|---:|---:|
| 8 | Garden Duet | Collect both southern notes in either order, then turn the deck. | 16 | 16 |
| 9 | Reed Court | Move right to the switch. Return left to the open gate and find the southern crystal. After crossing, turn right for the optional crystal or left for the arch. | 21 | 25 |
| 10 | Bell Garden | Find the remote switch and both southern crystals. The third crystal is northwest of the landing. | 31 | 39 |

1. Continue a journey from maze 8. Confirm the menu names the next puzzle. Ask for a hint, restart, save and reopen. The puzzle, retry count and assistance history should persist. Repeat with an older save that already has a generated maze in this slot. Confirm its original layout remains playable.
2. Clear each puzzle. Verify **Next maze** advances only one slot. Use **Play again** from results and finish the replay. Confirm the next campaign slot and mastery remain unchanged. These puzzles have no race ghost or copyable B1 code.
3. During Bell Garden, finish in practice and verify that Crystal Cavern stays locked. Restart normally and finish. Expect **Hanging Garden complete** and **Enter Crystal Cavern**. Continue, reopen the game and verify maze 11 is still selected.
4. Open the map, return to Hanging Garden and replay maze 10. Check that the original layout opens and the next journey board stays at 11. Launch an independent replay from **Challenges → Reed Court**. Check that its wall closes on restart.

For the offline walkthrough, open `artifacts/HangingGarden.html` after portable validation. Complete the three puzzles in any order. The next button should lead to an uncleared puzzle. **Replay chapter** resets the three progress markers. Browser progress lasts for the page session.

## Maze Designer and Bell Garden

### Play Bell Garden

1. Open **Challenges → Bell Garden**. Visit the gold plate before collecting the southern crystals. The bridge should stay closed. Try reaching the eastern crystal before hitting the blue switch on the west bank.
2. Step on the blue switch. The eastern wall should open after 25 active ticks (0.50 seconds). Pick up both southern crystals and return to the gold plate. The bridge should connect on tick 37 (0.74 seconds). Check that hints never cross a moving barrier early.
3. Finish directly in 31 moves with two crystals. Restart, enable the route via crystals and visit the northwestern crystal before the arch. Expect 39 moves and three open water lilies. Confirm the run leaves campaign progress, streaks and race records unchanged.
4. Try **Practice here** during the wall slide and again during the turn. Retry after each mechanism completes. Check the positions, remaining movement, collision, hints and flowers against the checkpoint. Repeat with Reduce motion enabled.

### Edit and share a Garden layout

1. Open **Beatitude → Maze Designer → Garden** in the Unity Editor. Select **Bell Garden**. Step through **Direct** and **All crystals**. Confirm 31 and 39 moves, 43 reachable floor cells and a difficulty estimate for the fully open layout.
2. Use **Crystal** on the gold plate. Expect an overlap warning and disabled export. Undo, redo and undo again. With **Switch**, move the switch to the bottom right cell behind its own wall. Expect an unreachable arch. Undo to recover the valid board.
3. Use **Passage** or **Wall** on a pair of adjacent bank cells. Escape cancels a pending pair. **Bridge** moves the crossing and its gold plate together. Keep at least one crystal south of the river and leave a route to every floor cell before the finish.
4. Use **Export...** to save a `BG1` text file, select a different template, then use **Open...** to reload the file. Compare the paths, markers and route lengths. Opening a malformed or unsolvable file should leave the current draft intact.
5. **Add to Challenges** writes the single Workshop slot at `Assets/_Project/Resources/Sanctuary/Workshop.txt`. Open **Challenges** on the next play session. Confirm the saved board loads and restarting restores its initial state. The designer prompts before replacing an existing slot.

To preview an exported file outside Unity, replace `path/to/layout.txt` with its path. Omit the last argument to preview all three built-in gardens. Open the resulting HTML file in a browser.

```powershell
dotnet run --project Tools/MazePreview/MazePreview.csproj -c Release -- artifacts/Workshop.html --gardens path/to/layout.txt
```

## Garden Duet

1. Choose **Challenges → Garden Duet**. Try the gold plate before collecting either crystal. The bridge should stay closed. Try again with one crystal.
2. Collect the other crystal. Return to the plate. Hold forward. Expect a single quarter-turn and a three-note answer after 0.74 seconds of active play. Pause partway through a turn and resume. Check both the near and far banks.
3. Try both crystal orders and either route around the far bank. Hint should lead to the next objective and update when the bridge opens, even if the pearl stays on the plate. A shortest clear takes 16 moves.
4. Restart mid-turn. Repeat with sound muted and Reduce motion enabled. The deck should snap into place when traversable. Check the result screen, Play again and Finish. Confirm that personal bests, campaign, mastery and daily streak remain unchanged. Return to a B1 challenge and check that the deck is gone and code copying works again.

## Music and crystal visibility

- Start with Effects muted. Collect a crystal and listen for a new note on the repeating music line. Pick up the last one, then restart. The extra notes should disappear. Complete a direct run and listen for the full answer. In Garden, step on the plate and wait for the next four-beat boundary to hear the harmony change.
- Clear an island and open its music box. Choose **Use island theme**, check the eight pads, edit a note and try **Undo edits**. Confirm that earning a theme preserves a prior composition. Check an older journey that already cleared an island. The theme should be available.
- Load **B1-0000-00M2-YE**. Look for two shared tiles. Check that the raised crystals leave the mechanism symbols visible and that the diagram shows the same distinction. Entering each tile should still collect the crystal. Repeat at the smallest supported phone size and with reduced motion.

## Timing and controls

- Check a run at 30, 60, 90 and 120 fps. The clock, mechanisms and movement advance together at 50 Hz. The finishing step counts. Pause should freeze movement, wind, combo decay and recording. Restart should reset them. Results show seconds in increments of 0.02 for new runs.
- In **Controls**, select gyro and calibrate in a comfortable posture. Check that the reticle reads **Centered**. Lower each edge in turn on Android and iOS. Compare the dot, direction label and actual steering after resuming. Check both directions on both axes and confirm a flat twist leaves the pearl still. Immediately after a hard turn, pause, recalibrate and resume at neutral. Check for drift. Repeat with the accelerometer and at high sensitivity.
- In touch mode, start a drag on **Hint** or **Pause** and slide onto the board. The gesture should never steer. Start on the board, add a second finger, then lift the first. Steering should stop. Interrupt a drag with pause or focus loss and check that movement requires a fresh drag.
- Hold the pearl against a straight wall for two seconds. Expect one impact. Pull away and strike it again, then slide along the wall into a corner. Check for one new impact per strike. Listen for quiet sliding only while moving along the wall. Stop, pause and teleport to check that the sound ends. Verify mute and reduced motion separately.

## Browser walkthrough

Open `artifacts/Beatitude.html` after a portable run, or extract the **beatitude-mazes** artifact from Code Quality. The single file includes five sample challenges, the three Garden puzzles, the other chapter finales, route maps and audio cues. Use **Sound off** to turn the chimes on. Try the arrow keys, WASD, a tap on a connected cell or a swipe. **Hint** stays on until toggled. **Follow route** heads to the arch. Enable **Route via crystals** to take the shortest route through all remaining crystals first. Pause it or move manually to explore. **Restart** resets the gate, portal, crystals and lantern memory.

To export the two Garden scoring examples into one file, run this from the repository root with .NET 8.

~~~powershell
dotnet run --project Tools/MazePreview/MazePreview.csproj -c Release -- artifacts/Garden.html B1-0000-6WH0-FN B1-0000-01H0-2Q
~~~

Check for 10 and 8 moves respectively. The walkthrough moves by cell and marks ice, wind and sand. Unity handles physics, tilt, live surface effects and the final 3D presentation. Browser play leaves progression, ghosts, settings and scores untouched.

## Obsidian Void lantern

Open Challenges and use `B1-1GH1-Y9BD-3Z`. Check that the gold arch stays visible and the pearl lights four steps along open paths. A neighboring corridor behind a wall should stay dark unless an open route reaches it in four steps. Roll back and check that earlier passages remain dim. Use Hint near the portal and check the light follows the landing. Restart to clear exploration.

Pause and choose **Controls → Show full Void maze**. Resume and check that all corridors are visible. Turn the setting off, enable Reduce motion and confirm the full view stays on. Turn Reduce motion off again to restore the previous choice. Only the preference persists across sessions. Replaying a ghost or switching views leaves the maze, score and leaderboard eligibility unchanged.

## Offline challenges and ghosts

From Challenges, change Biome or Size and shuffle until you find a layout you like. The preview shows initial passages, gold crystal dots and special tiles before mechanisms activate. Compare the colored diamonds to the same positions in play and replay. Check that a violet portal has a solid entrance and a hollow landing, that the pair disappears after use and that both marks return on restart. Entering a valid code rebuilds the board including crystal placement. Check that a mistyped character disables Play and Copy, and that Shuffle recovers. Compare these fixtures on two installations.

| Maze | Code | Size | Moves to arch | Moves via all crystals |
|---|---|---|---:|---:|
| Stone Sanctuary | B1-0000-7T80-5K | 5×5 | 10 | 24 |
| Hanging Garden | B1-0002-5P19-EJ | 7×7 | 12 | 34 |
| Crystal Cavern | B1-000D-RWJD-M4 | 8×8 | 22 | 54 |
| Obsidian Void | B1-1GH1-Y9BD-3Z | 8×8 | 18 | 34 |
| Cloud Citadel | B1-0006-1DMH-R0 | 9×9 | 58 | 84 |

B1 encodes a signed seed, biome, size and crystal count with a checksum. A code shares only the board. It carries no time, movement, player identity or proof of a result.

### Crystal detours

Play `B1-0000-7T80-5K` twice. A direct clear should show **Par 10**. Collect both crystals and expect **Crystal par 24**. An optimal full collection receives the maximum efficiency bonus. Add a two-move detour and the efficiency fraction should drop to 24/26. The time target stays the same. Compass still checks the unassisted direct route. Only completed collections can change the scoring par.

The golden arch ends the run on contact. On earlier builds a crystal could spawn in a branch reached only by crossing the arch. On those layouts the December 15 fix moves each inaccessible crystal to the next available reachable cell in the original shuffle. Existing reachable crystals keep their cells and IDs. Codes, passages, mechanisms, ghost coordinates and finish times stay the same. Two builds on opposite sides of this fix can show different locations for those previously unreachable crystals.

Try `B1-0000-00G0-0K` in Stone and collect both crystals before entering the arch. Then open `B1-0002-CC91-RY` in Garden. Step on the plate to reach the crystal just beyond the gate. Collect all three and finish. Check that the preview and the live board agree, and that restarting closes the gate and restores the same crystals.

In Unity, choose **Controls → Route via crystals**. Close and reopen the app to check the preference. Play a sample challenge and press **Hint**. Follow the gold dots. At a pickup the next hint may turn back down the corridor. Check that the dots and text change to the arch after the last crystal. Pause mid-hint, then resume. Hints last five seconds of play and pressing again extends them. Reduce motion keeps the dots still. The route preference leaves scoring and par unchanged. Only asking for a hint marks the current attempt as assisted.

### Personal bests and ranking

Unassisted generated campaign, daily and B1 rematch finishes update an on-device list of ten recently completed layouts. Each keeps the fastest time, the fewest moves at that time and, for times up to three minutes, a compressed path sampled at 12 Hz. Longer times still qualify for records. These local gameplay records are separate from optional statistics. The Show best run setting controls visibility. It does not disable recording. Only an explicit Copy writes to the clipboard.

Verify replay after relaunch, pause and restart. Check the pace ring disappears when the best time elapses, hides for reduced motion and jumps across portals. A failed save must block Race again until retry succeeds. A campaign or daily rematch can set a new personal record. It must never award another campaign clear or daily credit. Checkpoint practice, including practice launched from a replay section, is always unranked.

## Garden gate scoring

Try `B1-0000-6WH0-FN` in Challenges. The plate opens a gate toward the start. The shortest legal route takes 10 moves because you must reach the plate first. Then try `B1-0000-01H0-2Q`. That gate cuts the route from 10 to 8 moves. Revisit each plate and confirm that par stays the same. Check Hint on both sides of the opening.

## Reviewing a run

Finish the same layout twice, with a slower second time. Results should compare the slower run with the prior best. Open **Challenges → Watch best** before restarting the app and confirm the faster run plays on its own. Check again after relaunch. At 0.5× speed, scrub through the finish. A last jump must wait for the recorded time, including when the finish falls between two 12 Hz samples. Earlier saves retain their original path and duration.

After an unassisted clear of three minutes or less, select Watch replay. Pause the clock, drag to the middle and check 0.5×, 1× and 2× playback. Back should return to results without advancing progression. Race again and compare your teal pearl to the ring for your previous best or rival. Each stops when it reaches the finish. Portal jumps should leave a break in the trace. In the Garden, the gate opens on the first recorded plate visit by either runner. Verify that reduced motion starts paused and that a personal best is still viewable from Challenges after a relaunch.

## Atlas, wind and sound

1. Select the chapter name and rotate the map by dragging, tapping an island or using the arrows. The first 25 campaign layouts cleared with this version are kept for replay. A previously cleared maze with no saved layout stays disabled. Practice leaves campaign progress alone.
2. Check the eight mastery goals under the map. Each new badge alternates a pearl and a trail. Select a reward, go back and relaunch. Check the chosen finish in the next maze.
3. Use Hint near a gate and a portal. The next four steps should reroute with the pearl for five seconds. Assisted clears still advance a journey but cannot replace ghost records or be posted.
4. Play Cloud Citadel and wait on the teal platform. It pauses between turns and pushes only into open paths. Check the lighting over two minutes. Reduced motion should leave a static sky and snap the directional marker without changing the physics.
5. Pick an island and compose a melody. Check the note pads, undo, the original score and persistence after relaunch. Verify that a different island retains its own music. Inspecting the map without editing should leave the save file untouched.
6. Follow the [audio checklist](AudioDesign.md). Test independent volume sliders on the title and pause screens. Verify the end chord rings over the results screen.

## Weekly and cross-device checks

Follow the [server guide](../Server/README.md) using isolated test keys. Play the weekly board with the server stopped, then start the server and share the run. Race its ghost from a second installation. Confirm weekly standings are independent from per-maze standings. Compare, upload and restore progress. Change the remote revision before confirming another transfer and verify the conflict leaves both copies intact.

## Data and compatibility

The v2 JSON format adds optional difficulty, tilt dead zone, mastery, atlas and replay fields. Missing optional fields use defaults. An existing level index remains valid, but the new opening seeds and size policy can change an unfinished board on upgrade. A level starts over on relaunch. A save retains the adaptive rating, selected campaign board code, retries and hint use. The first hint and each restart queue a write. Leaving a paused campaign awaits that write and shows a retryable error on failure. Suspension queues a snapshot. Force-quitting during a write can still lose the last change. The rolling performance window, derivative and mastery streak restart on launch. New personal bests include integer ticks and a clock version. Older seconds-only records retain their original duration.

**Copy the entire local save directory when moving or backing up progress.** Above 512 level scores or 512 times the local file becomes a v3 envelope. It stores recent records inline and references immutable pages in `save.history`. The three rotating backups can share those pages. Each new page has an independently written, digest-checked spare. A successful subsequent save rebuilds missing replicas, including pages from earlier builds. Loss of both copies can still affect multiple generations. Older clients reject this envelope. The in-memory journey and cloud transfer still contain every record. A cloud upload over 512 KiB stops before submission.

Test with disposable data. Load a v2 journey above the threshold, change a setting and save. Restart and compare all scores and times. Damage a shared page in a disposable copy. Confirm the latest progress survives using its spare. Damage both copies and confirm recovery selects a readable backup or offers retry without replacing the damaged file. On threaded platforms, disk operations run in order on a worker. Wait for completion before exiting. WebGL uses a synchronous fallback.

Saves require numeric integer progression.currentLevel after migration. Missing progression, missing current level, invalid values or duplicate keys are rejected. This deliberately rejects settings-only files that used to look like a fresh journey. Recovery tries the rotating backups. If none are readable, keep all files and investigate before reset. A newer-version save is protected. Use disposable app data to simulate corruption. Do not overwrite a real journey to test recovery.

The local play statistics setting defaults off for new saves. Previously stored consent is respected. Opting out stops new session events and play totals. It preserves prior totals and the gameplay data used for progression, scores and streaks. No new external service or distribution was configured.

## Reproducible checks on Windows

From the repository root with Unity closed, run one command according to the desired scope.

~~~powershell
./Tools/validate-beatitude.ps1 -PortableOnly -RequireNode
./Tools/validate-beatitude.ps1
./Tools/validate-beatitude.ps1 -Target Android
./Tools/validate-beatitude.ps1 -Target iOS
~~~

The first command checks GUIDs, UI references and portable tests, renders the score and isolated effects, exports the walkthrough and runs the maze, WAV analyzer and service tests. Install Node.js 22 and .NET 8 for this workflow. See the [audio measurements](AudioDesign.md) and open `artifacts/AudioQuality.html` to compare the mixes. The second adds the project EditMode and PlayMode assemblies and checks NUnit XML. The mobile commands require both suites to pass and use the selected target for a development APK or unsigned Xcode export. Unity may change the active build target and reimport assets. The script uses the Editor version in ProjectSettings. Pass -Editor with the executable path if installed elsewhere. Reports go into artifacts and development builds into Builds. The Unity menu also offers Beatitude > Build > Development player for active mobile target.

For a wider .NET check on Windows, run `./Tools/test-managed.ps1` separately. It uses the SDK bundled with Unity 6000.6.10f1 and the package references in `Library/ScriptAssemblies` and `Library/PackageCache`. Import the checkout in Unity once and refresh it after package changes. Use `-Editor 'D:\path to\Editor\Unity.exe'` for a custom installation.

The script compiles the current C# sources into a new directory under `artifacts/managed-*` and writes `results/managed.trx` there. It runs selected tests under .NET 8 without launching Unity. Use the Editor commands above for scene loading, the Unity player loop and mobile builds.

### Race regression checks

Run `./Tools/test-managed.ps1 -FullSweep` for all 16,000 configurations. Without the switch, the suite uses the first seed for each combination of biome, size and crystal count for a total of 160. The longer run checks seeds 1 through 100 for each combination. The report records the board count per biome.

`RaceRegressionTests` schedules the opening route at 5, 30, 60, 90 and 120 FPS. It checks completion ticks, elapsed time, moves and encoded ghost data using the managed physics body and level. For each generated board, a forward search tracks collected crystals, gate access and one-use portal state independently of the route planner. It verifies legal direct and collection walks, then drives cell events with the time target met to isolate the scoring rule. The route check does not measure how fast a person can roll the pearl.

## Validation evidence

### 22 December 2026 — engineering follow-up

- The 12-assembly build and 455 managed tests include the 16,000-board sweep. The portable run passed 249 overlapping tests, 26 Node checks with replay fixtures, and ten audio checks. Six release-fixture tests and workflow lint passed. Android and iOS development symbols compiled against local desktop references, including the profiler scopes.
- Five consecutive weekly fixtures reproduced the client time, move count and ghost in the headless verifier. Repeat on IL2CPP devices before opening the verified leaderboard. A server replay validates a physically legal run under its rules. It cannot identify human input.
- A separate steering probe completed 180 full-collection cases across six fixed ratings at collection par with three internal stars. In a fast simulated campaign, full routes at mazes 20–22 measured 61, 28 and 60 moves. That simulation first reached the rating ceiling at maze 18. A run using 2.5 times the measured durations stayed below the ceiling for 30 mazes. These are synthetic tuning checks. Measure player times on phones before finalizing thresholds.
- The latest isolated Unity attempt exited with 198 before EditMode because the Editor has no valid license. Neither mobile module was installed. The new scheduled steering and replay-practice scene checks have compiled and still need execution. The signed packages, device controls, sustained performance, screen-reader behavior and audio need independent verification.

#### Focused regression checks

1. Clear mazes 4, 13, 18 and 21. The direct and collection move counts should be 24/38, 20/34, 19/37 and 18/28. Reload a legacy generated attempt and confirm its B1 identity survives. Clear an old generated chapter ending and check the finale melody without losing a custom composition.
2. Pause after a hint, leave and reopen. Check retry count and hint history. Simulate a failed write and retry from pause. Confirm a generated Garden gate disappears on connection and the authored door remains closed for 25 ticks.
3. Open a results replay, select a section and choose **Practice this section**. Verify prior pickups, gates, portal and wind state. Retry the checkpoint, restart the same board, then reload. The original clear should be the only campaign advancement. Previous-session ghosts should only offer playback.
4. Open **Beatitude → Maze Designer → Stone, Crystal, Void and Cloud**. Try each floor tool, isolate a cell and remove one portal endpoint. Check invalid export blocking, undo and redo. Round-trip a valid BW1 file and launch it from Workshop. Garden files still use the Garden editor.
5. Check Spanish and French on the map, composer, recovery, challenge, replay and online panels. Try left and right thumb layouts, larger text and contrast. Rotate during play and calibration, interrupt motion updates, and confirm old steering stops within 0.2 seconds. Resume should require a fresh reading.
6. Inspect Unity Profiler samples under `Beatitude.LoadSave`, `Beatitude.BootSettings`, `Beatitude.CampaignBoard`, `Beatitude.BuildLevel`, `Beatitude.CollectionRoute`, `Beatitude.Results` and `Beatitude.WriteSave`. Check reduced decoration under sustained load and gradual recovery. Confirm wind and hint changes remain immediate.

### 22 December 2026 — island presentation, music, language and mobile preparation

- Compiled twelve assemblies and passed 438 managed tests including the 16,000-board sweep. Passed 248 portable tests, 24 Node checks and ten audio quality checks. Validated 347 asset GUIDs and 253 literal UI references. These suites overlap.
- Completed and restarted the five illustrated finales with every crystal in Chrome at 390 × 844. Sun Vault took 48 moves, Bell Garden 39, Prism Stair 44, Eclipse Well 61 and Sky Loom 76. The center exit in Eclipse Well prompted moving the completion badge out of the maze. The browser preview uses Canvas drawings. Unity geometry, shader compilation, lighting and physical collisions still need scene tests.
- Rendered all five arrangements into the one-minute stereo `artifacts/FinaleMusic.wav` at 48 kHz. Peak 0.380 and RMS 0.081 on a normalized scale. Verified unlock persistence, preview safety and audio device restoration. Native speaker and listening reviews are pending.
- The English, Spanish and French journey tables have 122 entries each. Format and save reload checks passed. Run the short-panel PlayMode test for focus and scrolling once licensed.
- The synthetic 20-minute tests at 30, 60, 90 and 120 FPS each scheduled 36,000 ordinary decorative refreshes. Compiled the runtime with development and Android, iOS and WebGL symbols. Measurements on real devices, gyroscope tests, thermal behavior and sustained FPS are pending.
- The isolated Unity 6000.6.10f1 run exited with code 198 before PlayMode because no valid license was available. Android and iOS support modules were absent. Parsed the three updated workflows and checked shell syntax and five release fixture tests. [GitHub Code Quality](https://github.com/hemu1808/Beatitude/actions/runs/51093144997) passed. The [Unity](https://github.com/hemu1808/Beatitude/actions/runs/51093145068), [Android](https://github.com/hemu1808/Beatitude/actions/runs/51093144977) and [iOS](https://github.com/hemu1808/Beatitude/actions/runs/51093145122) runs stopped at credential checks. The runners lacked the Unity login and license secrets and the Android job also lacked keystore credentials. Actual mobile builds, the Android Editor extension, Apple signing, certificate verification and the production GitHub environments remain unverified.

### 21 December 2026 — Sun Vault and the full journey

- All 428 managed tests passed. `FullJourneySteersThroughAllFiveChaptersAndReopensAtMaze26` steered through 25 mazes with the default difficulty settings and collected every crystal at collection par. It saved after each clear, reloaded at 5, 10, 15, 20 and 25, compared the atlas entries, and resumed at a generated Stone maze. The independent regression sweep covered 3,200 generated boards in each biome.
- Sun Vault took 30 moves directly and 48 with its three crystals. The browser route checks confirmed both sun markers offer two shortest paths. The save test retained the previous fifth board with seed 56434. Chrome completed the collection route, restarted and passed the viewport checks.
- Portable validation passed 240 tests, 24 Node tests and ten audio checks. It checked 341 GUIDs and 223 UI references and built all three offline walkthroughs. The final gallery includes five finales and the main walkthrough includes twelve mazes.
- The twelve assemblies compiled against the local Unity references. Separate runtime compilations with Android, iOS and WebGL symbols passed. The isolated Editor run stopped before PlayMode with license error 198. Main scene rendering, player input, native builds and on-device performance remain open.

### 21 December 2026 — Sky Loom

425 managed tests, 240 portable tests and 23 Node tests passed. The 32-move direct route crosses the wind hub once and the 76-move collection route crosses it three times. Managed tests covered a mid-turn checkpoint, the next generated Stone maze and the stored campaign board. Chrome finished with four crystals. The browser marks surfaces and the hub. Wind force and drag need testing in Unity.

### 21 December 2026 — Eclipse Well

422 managed tests, 240 portable tests and 22 Node tests passed. Both managed routes reached the arch at par. Retrying on either side of the portal restored its state. Chrome collected all four crystals in 61 moves and restarted. Unity lantern rendering and device testing remain open.

### 21 December 2026 — Prism Stair

All 419 managed tests, 240 portable tests and 21 Node tests passed. Managed steering reached the arch in 20 moves directly and 44 with four crystals. Chrome completed the collection route and restarted the board. An independent search verified both route lengths. Unity scene and phone tests remain pending.

### 21 December 2026 — Hanging Garden campaign

- All 417 managed tests passed, including the 16,000-board sweep. Managed physics completed both routes for mazes 8–10 and advanced to the generated Crystal Cavern board. Tests covered the exact layouts, atlas entries, practice and replay isolation, retry and hint history, save reloads and older generated boards in the three slots.
- All 240 portable tests, 20 Node tests and ten rendered audio checks passed. Static checks covered 340 GUIDs and 219 literal UI references. The twelve assemblies compiled, and the runtime compiled separately with Android, iOS and WebGL symbols.
- Chrome completed the three full collection routes in 16, 25 and 39 moves. After **Replay chapter**, starting at the finale took 31 moves and led to the first uncleared puzzle. No script errors appeared. Layout checks included 1180×876, 320×700, 768×1024, 844×390 and 390×844.
- The Main scene test covers the chapter, save reload and map replay. Unity 6000.6.10f1 exited with license error 198 before PlayMode. Scene behavior, native builds, device input and performance remain unverified.

### 21 December 2026 — Maze Designer and Bell Garden

- All 404 managed tests passed, including the 16,000-board regression sweep. Managed steering reached Bell Garden's arch in 31 moves directly and 39 with all crystals. Tests exercised mid-slide and mid-turn practice restores, both template round trips, unreachable switches, overlaps and a crystal beyond the arch.
- The portable run passed all 237 tests, 18 Node tests and ten rendered audio checks. Static checks covered 339 GUIDs and 218 literal UI references. All twelve assemblies compiled against Unity references. Separate runtime compilations with Android, iOS and WebGL symbols passed. Platform builds and device tests remain open.
- Chrome loaded the offline gardens at 1180×876 and 390×844. The phone-sized viewport had no horizontal overflow. **Route via crystals → Follow route** completed Bell Garden with three crystals in 39 moves. Restart and switching to Garden Duet succeeded without script errors. A valid custom file generated a single playable preview. An overlapping marker was rejected without overwriting the previous HTML.
- Unity 6000.6.10f1 exited with code 198 in an isolated PlayMode attempt because the Editor license was unavailable. The designer window, Main scene, rendered mechanisms, live physics and physical phone input still need verification.

### 20 December 2026 — reproducible timing and route checks

- All 394 managed tests passed with the full sweep. Each of the five biomes reported 3,200 boards. Both route lengths agreed with the independent search. Full collection earned maximum efficiency and three stars at the test time. Each frame schedule produced ten moves, 320 ticks, 6.4 seconds and the same recorded ghost.
- All 230 portable tests passed. The 16 Node tests comprised six server tests, seven browser walkthrough tests and three audio analyzer tests. The ten rendered audio checks passed. Static checks covered 335 GUIDs and 216 literal UI references.
- The touch scene fixture now includes a valid level index. The PlayMode assembly compiled. Scene execution still requires a licensed Unity Editor.

### 20 December 2026 — mobile haptics

- All 388 managed tests passed, including impact strength, cooldown, pickup, finish, mute, disposal and Android version selection. The 230 portable tests, 16 Node tests and ten audio checks passed. Validation checked 334 GUIDs and 216 UI queries.
- All nine runtime assemblies compiled with Android, iOS and WebGL symbols. Clang parsed the Objective-C++ source with temporary UIKit and dispatch declarations. Generated LLVM IR contained the expected unmangled entry point. The installed WebGL toolchain could not emit an Apple ARM64 object. The Apple SDK, native linking, Unity scene tests and device feel remain unverified.

### 20 December 2026 — steering profiles

- All 383 managed tests passed, including the seven added touch, attitude, gravity and save cases. All 230 portable tests, 16 Node tests and ten audio checks passed. Validation checked 331 GUIDs and 216 UI queries.
- All nine runtime assemblies compiled with Android, iOS and WebGL symbols. Profile tuning and touch interaction still need device testing.

### 20 December 2026 — practice, replay and readability

- 376 managed tests passed outside Unity, including 230 portable tests. The 16 Node tests passed across the server, browser and audio suites. All ten existing audio checks passed. Static checks covered 330 GUIDs and 216 literal UI queries.
- A separate simulation ran the same 320 steps at 5, 30, 60, 90 and 120 FPS. All recorded 6.4 seconds and identical ghost data. Independent forward search confirmed both route lengths across 16,000 generated boards. Each full route earned three stars when it met the time target.
- All nine runtime assemblies compiled against cached references with Android, iOS and WebGL symbols. Unity exited with code 198 before PlayMode because it found no valid Editor license. Player builds, scene interaction, readability, on-device sensors and profiler measurements remain open.

### 20 December 2026 — Garden Duet

- All 362 managed tests passed, including 226 portable tests. Tests covered both pickup orders, blocked movement until the final tick, both hint preferences, restart, par and race isolation. All 16 Node tests and ten existing audio checks passed. Static checks covered 324 GUIDs and 202 literal UI queries. A separate scripted Garden Duet render produced 15 seconds of stereo PCM.
- All nine runtime assemblies compiled against cached references with Android, iOS and WebGL symbols. Unity exited with code 198 before PlayMode because no valid Editor license was available. The scene test, visual alignment, player controls and audio on device remain unverified.

### 19 December 2026 — island themes and shared tiles

- All 358 managed tests passed, including 226 portable tests. The 16 Node tests, ten audio checks, 322 asset GUIDs and 199 literal UI queries passed. All nine runtime assemblies compiled separately with each of the Android, iOS and WebGL defines. The audio checks use PCM rendered by the built-in synthesizer.
- The 16,000-board comparison identified 196 boards with at least one shared tile. The presentation rule matched every case, including 189 Cloud, four Void and three Crystal boards. All direct and collection routes and the five timing schedules still passed. Confirm legibility and music transitions in the Unity player.

### 19 December 2026 — saves, replay and campaign

- The managed suite passed 353 tests including 222 portable tests. All 16 Node tests and ten audio checks passed. Static checks covered 322 GUIDs and 198 literal UI queries.
- Roslyn compiled the 12 assemblies and also compiled the nine runtime assemblies separately with Android, iOS and WebGL platform symbols. These checks use cached references. Unity returned 198 before running tests because no valid Editor license was available. Device builds, real sensors, scene transitions, rendering and mobile profiling remain unverified.
- An independent .NET harness repeated the 16,000 route checks and reproduced identical clock and ghost results at all five frame schedules below.
- With constant initial ratings, comparing 0.55 against 0.70 and 0.75 against 1.00 changed all 20 post-introduction board seeds in the first 25 for both pairs. The first five remained fixed. Board variety is measured here. Player difficulty still needs playtesting.
- In a Windows .NET harness with nine repeat settings saves at 20,000 completed levels, median call time was 0.409 ms and median elapsed time through commit was 42.25 ms. The primary file was 4,603 bytes. All 39 archived page names stayed unchanged. All scores and times matched after reload. The snapshot still copies the live record dictionaries and validation reads older pages.

### 19 December 2026 — timing and routes

- Roslyn rebuilt all 12 assemblies. The managed suite passed 332 tests including 219 portable tests, also run separately. All 16 Node tests and ten audio checks passed. Static checks covered 319 asset GUIDs and 195 literal UI queries.
- A separate managed harness replayed the opening route with the same steering policy at simulated 5, 30, 60, 90 and 120 fps. Each schedule took 320 physics steps, recorded 6.40 seconds and produced identical ghost bytes. The harness modeled fixed steps outside the Unity player loop.
- Across all five biomes, sizes 5–12, seeds 1–100 and crystal counts 2–5, an independent forward search matched both route lengths on all 16,000 boards. Replaying the optimal collection as cell entries earned maximum efficiency and three internal stars on every board with the time target met.
- All difficulty metrics matched the previous analyzer for 4,000 generated layouts. Over 100 warm .NET calls on Garden 12×12, seed 5, allocation per analysis fell from 180,776 bytes to 224. This measures one stage of maze creation.
- Unity returned 198 before EditMode because no valid Editor license was available. The scene tests, actual sensor signs, pointer capture and mobile performance still need verification.

### Previous checks through 15 December 2026

- The portable suite passed 218 tests. The managed command passed 318 tests including the portable suite and additional coverage for saves, progression, analytics, audio, gameplay, input, accessibility and adaptive difficulty.
- All six Node service tests, three audio analyzer tests and seven walkthrough tests passed. The service accepts both original and extended final samples. The compiled C# client previously exchanged a 20-second weekly ghost and a progress snapshot over loopback, verified separate keys and rejected a stale write.
- Offline Chromium keyboard routes took 10, 12, 22, 18 and 58 moves on the five sample challenges. The two Garden scoring examples took 10 and 8. Additional checks covered pause, restart, automatic movement, backtracking through a used portal, simulated taps and swipes, reduced motion and 11 viewport sizes. Physical device checks remain open.
- Static validation checked 319 asset GUIDs and 194 literal UI references. All ten biome sections passed. The full journey rendered at a sample peak of 0.379 and RMS of 0.080. The isolated effects peaked at 0.208 with RMS of 0.027.
- All twelve project assemblies compiled using Roslyn and installed Unity references. Both Stone shader stages compiled in linear and gamma modes with DXC against cached URP includes and D3D11 defines. Metal and mobile Vulkan variants remain unverified.
- The lantern matched shortest-path distances for every pair of cells on three Void boards (5×5, 8×8 and 12×12). The managed visibility test allocated zero bytes after warmup. The Unity texture lifecycle and control tests await Editor execution.
- The shortest-path checks exercise disconnected boards, tied routes, rectangular grids, the 400-cell stack limit, a 1,024-cell corridor and allocation after warmup. Before and after the search change, a local comparison produced identical passage and route data for 512 layouts across the four algorithms. Phone profiling remains open.
- A managed sweep of Garden seeds 1–1000 at each size from 5 to 12 compared the efficiency bonus against the legal approach and exit routes. All 8,000 matched, including 230 shorter routes and 13 previously unreachable par targets.
- Compared crystal placement to the previous build on 160,000 challenges covering five biomes, seeds 1–1000, sizes 5–12 and counts 2–5. The 40,225 affected challenges had 65,973 unreachable crystals. All became reachable and all 494,027 previously reachable crystals retained their IDs and positions. Six managed steering tests earned full collection bonuses, including one Garden route that needs the plate. A separate Chromium run collected every crystal on those six boards and the five sample challenges.
- An independent forward search agreed with the crystal hint planner on 19,200 routes across 8,000 boards. Checks included 4,767 routes from positions after a gate opened or a portal fired. A .NET 8 allocation check measured zero bytes over 1,000 requests after building the route table. Managed steering and the browser walkthrough reached the arch with all crystals on each of the five samples. The Unity pulse, settings layout and on-device performance still need review.
- Physics regressions cover four illegal diagonals at three step sizes. Five guided routes were traversed with feedback-controlled input and no teleport. A separate simulation steered through each sample challenge in 20 ms steps using the gameplay physics and mechanisms. Each cell change followed a live passage except the single intended Void jump. At three difficulty settings the first 50 campaign levels generated reachable exits and identical connections on a second generation.
- Static browser layout previews approximate UXML and USS with the actual font and illustration. They do not prove Unity layout, focus or shader behavior.
- Editor startup returned 198 before import. No current Unity Test Runner report, signed package, phone capture or profiler result exists. Both mobile player modules were absent. The Android build check stopped at the Editor test prerequisite.

## Mobile frame sampling

In an Android or iOS **development build**, filter the device log for `BeatitudeFrames`. The gameplay runner reports a minute at a time and a cumulative 20-minute window. Leave the same session running through multiple boards. Menus, focus loss and pauses interrupt sampling. A scene reload resets the windows. Inspect loading and transition times separately in the Unity Profiler.

Each line contains the current refresh rate, measured active seconds and frames, mean FPS, p50, p95, p99 and worst interval in milliseconds. Percentiles round up to the nearest quarter millisecond and use the maximum for the 250 ms overflow bin. `over16ms67` counts intervals longer than 1/60 s. Use this as a pacing signal. Actual missed presentations, GPU time, allocations and thermal state need platform profiling.

Compare the same path with the default trail and a custom trail. The `Beatitude.BoardEffects.Upload` marker should appear around 30 times per second on mobile during steady play. Wind direction, active hints and changed puzzle states can refresh more often. Verify the pearl and race clock remain smooth, including after restoring a checkpoint. Repeat with Reduce Motion.

## Signed mobile candidates

Normal pushes still run the Android bundle and iOS Xcode project jobs. A candidate is an explicit **Run workflow** on **Build Android** or **Build iOS** from main or a release branch with a positive `build_number`. Choose a new store build number for each platform. Leaving this field empty keeps the normal build path.

1. Configure the GitHub **mobile-release** environment. Restrict deployment branches and require review before signing. Keep production signing secrets there. Use **android-ci** with separate Android CI credentials for ordinary pushes. Check for old signing secrets at repository level because actions can fall back to them. Unity jobs also need the [existing license secrets](../README.md#ci-secrets-github--settings--secrets--actions).
2. For Android, set `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME` and `ANDROID_KEYALIAS_PASS` as secrets. Set the environment variable `ANDROID_UPLOAD_SHA256` to the SHA-256 fingerprint of the expected upload certificate. The [GameCI builder](https://game.ci/docs/github/builder/) receives the version code and key. The Unity batch initializer enables the custom keystore and [embedded symbols](https://docs.unity3d.com/ja/current/ScriptReference/Android.UserBuildSettings.DebugSymbols-format.html). A candidate must pass its JAR signature check, signer comparison and ARM64 library and symbol checks. The workflow uses pinned bundletool to read the base manifest and compare the application ID and version code before recording a candidate. Both mobile builds depend on EditMode and PlayMode jobs for the same commit.
3. For iOS, set `IOS_TEAM_ID` as an environment variable. Store `IOS_CERTIFICATE_BASE64` (distribution certificate and private key in PKCS#12), `IOS_CERTIFICATE_PASSWORD` and `IOS_PROFILE_BASE64` (App Store profile for `com.hemu1808.beatitude`) as secrets. The macOS runner imports a [temporary signing keychain](https://docs.github.com/en/actions/how-tos/deploy/deploy-to-third-party-platforms/sign-xcode-applications), sets the app build number, archives and exports locally. Verify the IPA signature, bundle identity, build number and UnityFramework dSYM.
4. Download the **Beatitude-Android** or **Beatitude-iOS** artifact within 14 days. Match the SHA-256 digests and commit in `manifest.json`. Retain the AAB with embedded symbols, IPA and dSYMs in the release archive. Check symbolication against a test crash. The workflows do not upload to Play Console, App Store Connect or TestFlight.
5. Run the [device gates](#device-and-release-gates) before any distribution. The release fixture tests use simulated archives and signer output. Actual credentials, the Android toolchain, macOS and native device checks are still required.

## Device and release gates

1. Activate Unity 6000.6.10f1 with a valid entitlement. Install Android support with SDK, NDK and OpenJDK and install iOS support. Use a Mac with Xcode and the intended team for the Apple archive. Review the existing identifiers and signing ownership before changing them.
2. Run the validation script. Verify loading a legacy save, first clear without teleport, pause and restart, daily return, save retry after low storage, and upgrading over an installed earlier build. Inspect logs for unexpected errors.
3. On a small and large phone, capture title, map, controls, play, pause, results and recovery. Test touch release over the pause button, gyro and accelerometer calibration, sensor loss, interruptions, reduced motion, mute, vibration and notch insets. Check the visibility of shared tiles in the isometric view and on the map.
4. Profile a development build over 30 transitions and 20 minutes of play. Record device, OS, display refresh, frame-time percentiles, CPU/GPU, GC allocations, peak memory, transition duration and thermal state. Check sustained 60 fps where supported. Investigate a 30 fps option if necessary. Test shader variants and the new app icon on each platform.
5. Observe five new players. Record time to first movement, wall stalls, first clear, voluntary second start and any assistance. Initial internal target is four unassisted clears and three second starts. Retune before widening testing.
6. Before distribution review icon masking, font and artwork rights, localization and assistive navigation, store privacy disclosures, crash reporting, release signing, archived symbols, upgrade and rollback. Test store packages separately from development players. No upload or public release is included.
