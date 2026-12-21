# Beatitude sound design

## Hear the five spaces

Run this from the repository root with .NET 8. The optional final argument sets a different output path.

```powershell
dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release
```

This command writes `artifacts/Beatitude.wav`, a 60-second 48 kHz stereo PCM file. It feeds scripted movement and interactions into the game's synthesizer. Each section is twelve seconds long. The final fade is specific to the preview.

| Start | Biome | Listen for |
|---|---|---|
| 0 s | Stone Sanctuary | A soft low fifth under a ceramic strike, with a slow pulse |
| 12 s | Hanging Garden | A quicker, woody third harmonic and a short gate response |
| 24 s | Crystal Cavern | High, glassy partials with longer reflections |
| 36 s | Obsidian Void | The lowest register, the longest tail and a sweeping portal phrase |
| 48 s | Cloud Citadel | Bright upper notes and a two-note turn on the wind platform |

The score is original. Its building blocks are a 64-pulse phrase, open fifths, a pentatonic line, detuned sustained voices, filtered noise and separate reverberant spaces for music and effects. No external recordings, sound banks or network requests are needed.

For a 20-second version with only the game effects, run `dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release -- artifacts/Effects.wav --effects`. The sections begin every four seconds. Listen for two impacts of different strengths, the final crystal response and gate, an ice slide, a portal crossing and the transition from a wind platform onto sand.

## Hear a maze take shape

Each island has a distinct eight-beat pattern with five sounding notes. Pickups introduce notes immediately and add them to a repeating lower voice on the music bus. The final crystal fills the remaining beats on shorter boards. Reaching the arch also completes the phrase, so a direct run still resolves. The Garden plate shifts the pad from a fifth to a ninth on the next downbeat. Restart clears the added voice and restores the fifth.

The built-in score reads progress separately from its bounded queue of individual cues. Master and Music control the repeating notes. Effects controls the pickup sound. With a custom composition, the island answer waits until the second eight beats. The composer preview plays without the extra voice or the plate change. These arrangements use the procedural audio path. The optional live FMOD banks retain their existing sound.

## Garden Duet

Render a scripted 15-second run with the built-in score.

```powershell
dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release -- artifacts/GardenDuet.wav --duet
```

Listen for the west and east notes at 1.48 and 4.44 seconds. The plate sounds at 5.92 seconds. The deck locks at 6.66 seconds and answers with the final three notes of the Garden theme. The arch resolves at 10.36 seconds. Live timing depends on movement. The bridge always takes 37 simulation ticks, so muting audio leaves the puzzle playable. Live FMOD builds use the existing conveyor cue for the lock.

## Compose on the map

After a clear, choose **Use island theme** to load that island's pattern into the pads. The unlock uses the existing biome completion flags. Earlier clears count and an unlock leaves saved music untouched. **Undo edits** restores the pattern that was present when the music box opened.

Select an island and open **Compose a melody**. Each of the eight pads cycles through Do, Re, Mi, Sol, La and a rest. The playhead follows the audio clock. Reduce motion disables the highlight. A tap sounds through the music bus, so effects can stay muted. During gameplay the custom eight beats alternate with eight beats of the procedural line. Each island's pattern is stored with its mastery data, including in manual cloud backups.

To render the same pattern in all five keys, pass the output path and eight digits to the preview tool. Zero is a rest, and 1–5 are the five notes.

```powershell
dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release -- artifacts/IslandMelody.wav 10305402
```

## How play shapes the mix

- The pearl pans with its position. Stone produces rolling grain, ice adds a pitched glide, sand makes a dry brushing sound and moving air washes across the wind platform. The contact sounds crossfade as the pearl moves. Extra notes fill selected rests during movement. Progress raises the response register and collisions briefly tighten the pulse.
- Impact strength changes both the tone and weight of a knock. A short cooldown prevents a wall from chattering. Impact and pickup positions are projected onto the camera's horizontal axis.
- Short inharmonic partials give struck notes a bright attack that fades before the fundamental. The final pickup adds an answering interval. The gate knocks twice and the platform rises through three airy notes.
- A portal sweeps across the stereo field. Pickups, portals and the ending briefly lower the background music in proportion to the effects fader. Separate voice budgets and reserved event slots protect the four-note finish during bursts of input.
- Menus and pause duck the score. Master, music and effects faders apply independently after the reflections. Controls persist through the normal save path.

## Automated listening checks

Run `./Tools/validate-beatitude.ps1 -PortableOnly -RequireNode` with .NET 8 and Node.js 22. It runs the portable fixtures, renders both mixes, runs the analyzer and service tests, and inspects the exported PCM. The same checks run in Code Quality for main pushes and pull requests. On GitHub, download **beatitude-audio** and unpack it before opening `AudioQuality.html`. Locally the report lives in `artifacts`. A previous render named `Previous.wav` in that directory adds a comparison option. Only the two new mixes are scored.

`Tools/audio-quality.mjs` checks the exact PCM16 stereo 48 kHz header and duration. It measures each of five sections independently, carrying the last sample and silence counters across boundaries. These thresholds are regression limits for the two scripted demos.

| Measurement | Accepted range |
|---|---|
| Sample peak | At or below −1 dBFS |
| RMS across channels | −37 to −12 dBFS for the journey, −53 to −12 dBFS for effects |
| Absolute DC offset per channel | At most 0.005 of full scale |
| Left/right RMS imbalance | At most 5 dB |
| Side RMS relative to stereo RMS | At least 0.025 |
| RMS loss after averaging to mono | At most 6 dB |
| Largest adjacent sample change | At most 0.16 of full scale |
| Consecutive digital silence in either channel | Less than 15 ms |

The analyzer writes `AudioQuality.json` and `AudioQuality.md` and returns a failing exit code for violations. Synthetic tests inject format errors, dropout, phase inversion, channel loss, abrupt jumps and other defects. The .NET fixtures also exercise overload, muting, panning, changes of surface, speaker layouts and allocation after warmup. Listening on real devices is still needed to judge musical balance, latency and hardware output.

## Runtime and verification

`MusicParameterController` and `AmbienceController` translate MessagePipe events into `IAudioService` calls. In the default build, `FMODAudioService` routes these to `SanctuaryChimes`. A Unity AudioSource hosts the audio filter. The optional `FMOD_LIVE` build uses its own banks. It retains the standard pickup for the last crystal and leaves the new rolling textures to the procedural renderer.

`SanctuaryScore` runs on the audio thread. A bounded, single-producer queue carries gestures from the main thread. Voices, the sine table and feedback delays are allocated outside the callback. Each bus uses a damped four-line delay network. A device configuration change rebuilds sample-rate-dependent buffers while retaining the current controls. The engine folds down to mono or uses the front stereo pair for multichannel output.

On device, check phone speakers and headphones. Hold against a wall, cross a gate, jump through a portal and restart while a chord rings. Verify each fader independently, then switch output devices while paused. Profile callback duration, frame allocations and dropouts over a long session. The standalone render cannot measure the Unity mixer, hardware latency or interruptions.
