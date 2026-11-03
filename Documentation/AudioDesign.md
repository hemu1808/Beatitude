# Beatitude Audio Architecture & Adaptive Soundscape

## Core Design Principle
Every sound in Beatitude is diegetic or procedural. The rolling orb *is* the instrument; wall impacts resonate in the current biome's musical scale; UI transitions sound like physical stone and ceramic mechanisms.

## FMOD Event Hierarchy (`Beatitude.Audio.AudioEvents`)

| Constant             | FMOD Path                   | Description                                           |
|----------------------|-----------------------------|-------------------------------------------------------|
| `Music_Ambient`      | `event:/Music/Ambient`      | Primary adaptive multi-layer score                    |
| `Music_Chase`        | `event:/Music/Chase`        | Timed-mode rhythmic accompaniment                     |
| `World_Roll`         | `event:/World/PlayerRoll`   | Continuous velocity-modulated marble roll             |
| `World_WallHit`      | `event:/World/WallHit`      | Scale-quantized tonal wall impact                     |
| `World_PortalEnter`  | `event:/World/PortalEnter`  | Harmonic shimmer on portal traversal                  |
| `World_ConveyorHum`  | `event:/World/ConveyorHum`  | Spatialized drone on conveyor tiles                   |
| `Collect_Orb`        | `event:/Collect/Orb`        | Bell harmonic pickup chime                            |
| `Collect_Key`        | `event:/Collect/Key`        | Mechanism unlock chord                                |
| `Level_Complete`     | `event:/Level/Complete`     | Ascending cadence resolution                          |
| `Level_Start`        | `event:/Level/Start`        | Warm introductory pad swell                           |
| `UI_MenuOpen`        | `event:/UI/MenuOpen`        | Diegetic stone slide                                  |
| `UI_ButtonTap`       | `event:/UI/ButtonTap`       | Ceramic tactile tap                                   |
| `UI_Transition`      | `event:/UI/Transition`      | Soft air transition                                   |

## Adaptive FMOD Parameters (`MusicParameterController`)

```text
  MessagePipe Gameplay Events
  ├── PlayerPositionChangedEvent ──► TargetSpeed & TargetProgress
  ├── WallCollisionEvent         ──► +TargetTension spike & World_WallHit
  ├── CollectiblePickedUpEvent   ──► -TargetTension relief & Collect_Orb
  ├── BiomeChangedEvent          ──► FMOD "Biome" [0..4]
  └── LevelCompletedEvent        ──► TargetTension=0, TargetProgress=1
                 │
                 ▼
  MusicParameterController.Step(dt)
  (Smooth exponential lerp + natural tension decay)
                 │
                 ▼
  IAudioService (FMODAudioService)
  ├── "Tension"  [0.0 .. 1.0]
  ├── "Progress" [0.0 .. 1.0]
  ├── "Speed"    [0.0 .. 1.0]
  └── "Biome"    [0 .. 4]
```
