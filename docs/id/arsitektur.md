# Panduan Arsitektur & Performa — Nusantara Heroes: Rise of the Archipelago

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**
> [Read in English](../en/architecture.md)

## Arsitektur Solusi

`NusantaraHeroes.slnx` menerapkan pemisahan empat lapis modular agar simulasi strategi tetap deterministik, bebas ketergantungan UI, dan mudah diuji secara menyeluruh, sementara `Blitz.Net` menangani rendering 2D multithread dan `Avalonia UI` menyajikan antarmuka Keraton Nusantara.

```mermaid
flowchart TD
    Desktop["NusantaraHeroes.Desktop (Avalonia 11.3 + BlitzView)"]
    Engine["NusantaraHeroes.Engine (Blitz.Net 1.0: Lighting, Particles, Pose Animator)"]
    Audio["NusantaraHeroes.Audio (Blitz.Net.Audio + OpenAL Gamelan DSP)"]
    Core["NusantaraHeroes.Core (.NET 10 Simulasi Murni & Save/Load AOT)"]
    Tests["NusantaraHeroes.Core.Tests (Suite Pengujian xUnit)"]

    Desktop --> Engine
    Desktop --> Audio
    Desktop --> Core
    Engine --> Core
    Engine --> Audio
    Tests --> Core
    Tests --> Engine
    Tests --> Audio
```

## Optimasi Performa & Efisiensi Memori

1. **Lokalitas Cache Array Datar (`ArchipelagoMap`)**:
   - Peta kepulauan (`MapTile[]`) dan lapisan *Fog of War* (`byte[]`) disimpan dalam array 1D kontinu (`y * Width + x`), menghilangkan alokasi objek per petak serta mempercepat iterasi kamera.
2. **Struct Value-Type untuk Operasi Panas (`CoreTypes.cs`)**:
   - `TileCoord`, `HexCoord`, dan `ResourceBundle` dirancang sebagai `readonly record struct` dengan metode `[MethodImpl(MethodImplOptions.AggressiveInlining)]`.
   - `HexCoord.FillNeighbors(Span<HexCoord>)` memanfaatkan `stackalloc HexCoord[6]` tanpa alokasi heap sama sekali.
3. **Pathfinding A* & BFS Tanpa Alokasi Ulang**:
   - `ArchipelagoPathfinder` menggunakan ulang buffer `_gScore`, `_cameFrom`, dan penanda generasi `_visitStamp` sehingga reset antar-pencarian berjalan O(1).
   - `HexBattleEngine.FillReachableHexes` menggunakan ulang buffer tetap 165 elemen (`15 × 11`).
4. **Cache Tekstur & Cermin Horizontal Terpadu (`AssetBank` & `UiAssetCache`)**:
   - Setiap berkas PNG didekode satu kali lalu disimpan di cache; variasi arah hadap musuh pada medan perang dibuat sekali di memori tanpa menggandakan berkas aset di disk.
   - Animasi *pose-to-pose* dikemas dalam strip horizontal 4-frame (`160×160` per frame, `224×224` untuk Boss Kolosal) dengan total ukuran runtime hanya ~12,5 MB.
5. **Penjadwalan Loop Render Efisien (`BlitzView.IsRunning`)**:
   - Layar yang tidak sedang aktif langsung menjeda loop `BlitzView`-nya sehingga penggunaan CPU tetap sangat ringan.
6. **Save/Load Tanpa Refleksi (`SaveGameSerializer`)**:
   - Memanfaatkan `System.Text.Json` Source Generation (`NusantaraSaveJsonContext`) yang siap Native AOT dan super cepat.
7. **Sintesis Gamelan Prosedural (`GamelanAudioEngine`)**:
   - Tangga nada Pelog & Slendro, *ombak* Gong Ageng, dan kendang perang disintesis secara matematis ke `AudioClip` melalui `Blitz.Net.Audio` + `OpenALAudioOutput.CreateOrFallback` (aman pada perangkat tanpa perangkat audio).
