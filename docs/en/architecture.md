# Architecture & Performance Guide — Nusantara Heroes: Rise of the Archipelago

> **Created by Ariana Mischa Fadhila of Syubadubin Studios**
> [Baca dalam Bahasa Indonesia](../id/arsitektur.md)

## Solution Architecture

`NusantaraHeroes.slnx` follows a strict four-layer modular separation so gameplay logic stays deterministic, zero-UI, and 100% unit-testable while `Blitz.Net` handles high-throughput 2D software rasterization and `Avalonia UI` renders the royal Keraton interface.

```mermaid
flowchart TD
    Desktop["NusantaraHeroes.Desktop (Avalonia 11.3 + BlitzView)"]
    Engine["NusantaraHeroes.Engine (Blitz.Net 1.0: Lighting, Particles, Pose Animator)"]
    Audio["NusantaraHeroes.Audio (Blitz.Net.Audio + OpenAL Gamelan DSP)"]
    Core["NusantaraHeroes.Core (.NET 10 Pure Simulation & AOT Save/Load)"]
    Tests["NusantaraHeroes.Core.Tests (xUnit Verification Suite)"]

    Desktop --> Engine
    Desktop --> Audio
    Desktop --> Core
    Engine --> Core
    Engine --> Audio
    Tests --> Core
    Tests --> Engine
    Tests --> Audio
```

## Performance & Memory Optimizations

1. **Flat-Array Cache Locality (`ArchipelagoMap`)**:
   - The archipelago tile grid (`MapTile[]`) and Fog of War buffer (`byte[]`) are stored in contiguous 1D arrays indexed by `y * Width + x`, eliminating jagged-array indirection and GC object headers per tile.
2. **Value Types for Hot Math (`CoreTypes.cs`)**:
   - `TileCoord`, `HexCoord`, and `ResourceBundle` are `readonly record struct` value types with `[MethodImpl(MethodImplOptions.AggressiveInlining)]` operators and cube-coordinate distance math.
   - `HexCoord.FillNeighbors(Span<HexCoord>)` writes directly into stack memory (`stackalloc HexCoord[6]`) with zero heap allocations.
3. **Reusable Zero-Allocation Pathfinding & BFS**:
   - `ArchipelagoPathfinder` reuses `_gScore`, `_cameFrom`, and stamp-versioned `_visitStamp` arrays across queries so clearing visited state is an O(1) integer increment instead of `Array.Clear` or allocating new `HashSet`s.
   - `HexBattleEngine.FillReachableHexes` reuses fixed-size `_bfsDist` and `_bfsQueue` arrays (`15 × 11 = 165` slots).
4. **Shared Lazy Texture & Mirror Caching (`AssetBank` & `UiAssetCache`)**:
   - PNG textures are decoded once via `Texture2D.LoadPng` and horizontally flipped variants (for right-vs-left battlefield facing) are generated on demand and cached, avoiding duplicate disk files.
   - Runtime assets are trimmed and packed into horizontal 4-frame pose-to-pose strips (`160×160` per frame, `224×224` for Colossal Bosses) totaling ~12.5 MB across all 46 runtime files.
5. **Lifecycle-Aware Viewport Pacing (`BlitzView.IsRunning`)**:
   - Inactive screens pause their `BlitzView` game loop immediately so only the active screen runs software rasterization, lighting, and particle updates.
6. **Reflection-Free AOT-Friendly Persistence (`SaveGameSerializer`)**:
   - Campaign saves use `System.Text.Json` Source Generation (`NusantaraSaveJsonContext`), eliminating runtime reflection overhead.
7. **Procedural Bronze Gamelan DSP (`GamelanAudioEngine`)**:
   - Pelog & Slendro music loops and bronze gong/SFX clips are synthesized once in memory using inharmonic metallophone overtones and signature Javanese *ombak* beat modulation, streaming cleanly via `OpenALAudioOutput.CreateOrFallback`.
