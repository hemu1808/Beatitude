# Beatitude Art Direction & Visual Specification

## Visual Philosophy
Inspired by *Monument Valley*, Beatitude combines warm architectural minimalism, tactile surfaces, soft directional illumination, and diegetic feedback.

## Canonical Color Palette (Biome 1 — Stone Sanctuary)

| Element            | Hex / RGBA                  | Role                                               |
|--------------------|-----------------------------|----------------------------------------------------|
| Primary Background | `#F5EFE6`                   | Warm off-white parchment backdrop                  |
| Path Color         | `#E8D5C4`                   | Warm sand corridor floor                           |
| Wall Color         | `#C9A882`                   | Warm terracotta clay top face                      |
| Wall Shadow        | `#A07850`                   | Deep terracotta side extrusion                     |
| Player Orb         | `#7EC8E3`                   | Soft cyan marble                                   |
| Player Glow        | `#A8DFEF`                   | Luminous cyan point-light halo & trail             |
| Collectible        | `#FFD166`                   | Warm gold harmonic light mote                      |
| Start Tile         | `#B8E1C3`                   | Mint green origin pad                              |
| End Tile           | `#F4A259`                   | Warm amber sanctuary goal                          |
| Portal             | `#C77DFF`                   | Soft violet spatial gateway                        |
| UI Background      | `rgba(20, 15, 10, 0.85)`    | Translucent dark warm overlay                      |
| UI Text            | `#FAF0E6`                   | Cream typography                                   |
| UI Accent          | `#FFD166`                   | Warm gold accent matching collectibles             |

## Biome Palette & Algorithm Pairing

1. **Biome 0 — Stone Sanctuary (`BiomeType.Stone`)**
   - Algorithm: `RecursiveBacktrackerAlgorithm` (long winding corridors)
   - Palette: Warm parchment, sand, and terracotta clay
2. **Biome 1 — Hanging Garden (`BiomeType.Garden`)**
   - Algorithm: `PrimsAlgorithm` (organic branching, high dead-end density)
   - Palette: Sage greens (`#8FB996`), deep moss shadows (`#5B8C65`), blossom pink exit (`#F497B6`)
3. **Biome 2 — Crystal Cavern (`BiomeType.Crystal`)**
   - Algorithm: `WilsonsAlgorithm` (unbiased crystalline spanning trees)
   - Palette: Glacial blues (`#9BB1E5`), cobalt shadows (`#6C82C4`), amethyst exit (`#B892FF`)
4. **Biome 3 — Obsidian Void (`BiomeType.Void`)**
   - Algorithm: `KruskalsAlgorithm` (short, sparse pathways)
   - Palette: Inverted obsidian (`#16141C`), slate walls (`#3D364D`), golden beacon exit (`#FFD166`)
5. **Biome 4 — Cloud Citadel (`BiomeType.Cloud`)**
   - Algorithm: `RecursiveBacktrackerAlgorithm` + impossible geometry enabled
   - Palette: Alabaster whites (`#FAFBFD`), mist walls (`#D9E2EC`), pastel coral exit (`#FFADAD`)

## URP 2D Lighting & Post-Processing Specification

- **Lighting (`BiomeLightingSettings`)**
  - Global Ambient Light: Soft directional top-left warm white (`Intensity: 0.85`)
  - Player Orb Light: Point Light 2D (`Radius: 3.0 tiles`, `#A8DFEF`)
  - Collectibles: Point Light 2D with `2.2 Hz` gold flicker
  - End Tile: Area Light 2D with `1.2 Hz` gentle breathing pulse
- **Post-Processing (`BiomePostProcessingSettings`)**
  - Bloom: `Intensity = 0.4`, `Threshold = 0.9`, `Scatter = 0.7`
  - Vignette: `Intensity = 0.3`, `Rounded = true`
  - Color Grading: `Contrast = +10`, `Saturation = -5`
