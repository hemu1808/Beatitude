# Beatitude sound design

## Hear the five spaces

Run this from the repository root with .NET 8. The optional final argument sets a different output path.

```powershell
dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release
```

The renderer writes `artifacts/Beatitude.wav`, a 60-second 48 kHz stereo PCM file. It feeds scripted movement and interactions into the game's synthesizer. Each section is twelve seconds long. The final fade is specific to the preview.

| Start | Biome | Listen for |
|---|---|---|
| 0 s | Stone Sanctuary | A soft low fifth under a ceramic strike, with a slow pulse |
| 12 s | Hanging Garden | A quicker, woody third harmonic and a short gate response |
| 24 s | Crystal Cavern | High, glassy partials with longer reflections |
| 36 s | Obsidian Void | The lowest register, the longest tail and a sweeping portal phrase |
| 48 s | Cloud Citadel | Bright upper notes and a two-note turn on the wind platform |

The score is original. Its building blocks are a 64-pulse phrase, open fifths, a pentatonic line, detuned sustained voices, filtered noise and separate reverberant spaces for music and effects. No external recordings, sound banks or network requests are needed.

## Compose on the map

Select an island and open **Compose a melody**. Each of the eight pads cycles through Do, Re, Mi, Sol, La and a rest. The playhead follows the audio clock. Reduce motion disables the highlight. A tap sounds through the music bus, so effects can stay muted. During gameplay the custom eight beats alternate with eight beats of the procedural line. Each island's pattern is stored with its mastery data, including in manual cloud backups.

To render the same pattern in all five keys, pass the output path and eight digits to the preview tool. Zero is a rest, and 1–5 are the five notes.

```powershell
dotnet run --project Tools/ScorePreview/ScorePreview.csproj -c Release -- artifacts/IslandMelody.wav 10305402
```

## How play shapes the mix

- The pearl adds rolling grain as its speed increases. Extra notes fill selected rests during movement. Progress raises the response register and collisions briefly tighten the pulse.
- Impact strength changes both the tone and weight of a knock. A short cooldown prevents a wall from chattering. Impact and pickup positions are projected onto the camera's horizontal axis.
- Each pickup ascends a scale with a delayed overtone. Passage through a portal sweeps across the stereo field. The finish adds a staggered four-note resolution.
- Menus and pause duck the score. Master, music and effects faders apply independently after the reflections. Controls persist through the normal save path.

## Runtime and verification

`MusicParameterController` and `AmbienceController` translate MessagePipe events into `IAudioService` calls. In the default build, `FMODAudioService` routes these to `SanctuaryChimes`. A Unity AudioSource hosts the audio filter. The optional `FMOD_LIVE` build routes events to a separately configured FMOD installation.

`SanctuaryScore` runs on the audio thread. A bounded, single-producer queue carries gestures from the main thread. Voices, the sine table and feedback delays are allocated outside the callback. Each bus uses a damped four-line delay network. A device configuration change rebuilds sample-rate-dependent buffers while retaining the current controls. The engine folds down to mono or uses the front stereo pair for multichannel output.

On device, check phone speakers and headphones. Hold against a wall, cross a gate, jump through a portal and restart while a chord rings. Verify each fader independently, then switch output devices while paused. Profile callback duration, frame allocations and dropouts over a long session. The standalone render cannot measure the Unity mixer, hardware latency or interruptions.
