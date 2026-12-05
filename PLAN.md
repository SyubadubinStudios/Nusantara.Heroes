# PLAN.md — Nusantara Heroes: Rise of the Archipelago

> *Turn-Based Fantasy Strategy RPG Terinspirasi Heroes of Might and Magic III dengan Jiwa Budaya Indonesia*
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

---

## Visi & Tujuan Proyek

Membangun solusi lengkap, playable, dan production-grade untuk **Nusantara Heroes: Rise of the Archipelago** di atas **.NET 10**, **Avalonia UI**, dan **Blitz.Net** dengan performa tinggi, efisiensi memori optimal, visual 2D & animasi *pose-to-pose* hasil kurasi Rodin MCP (`GenerateImageWithGptImageFlare`), musik Gamelan prosedural, serta dokumentasi lengkap dwibahasa (English & Bahasa Indonesia).

---

## Arsitektur Solusi

```text
NusantaraHeroes.slnx
├── src/NusantaraHeroes.Core        → Pure .NET 10 domain & simulation (0 UI dependencies)
├── src/NusantaraHeroes.Audio       → Blitz.Net.Audio + OpenAL procedural Gamelan & SFX engine
├── src/NusantaraHeroes.Engine      → Blitz.Net 2D rendering, LightingSystem, Particles, Pose-to-Pose Animator
├── src/NusantaraHeroes.Desktop     → Avalonia 11.3 UI host (BlitzView + Nusantara Royal HUD & Screens)
└── tests/NusantaraHeroes.Core.Tests→ xUnit verification suite (8/8 passing)
```

---

## Roadmap Pengembangan (Milestones)

### Fase 1: Fondasi Proyek & Arsitektur Solusi
- [x] Analisis desain (`Nusantara_Heroes_Rise_of_the_Archipelago.txt` & `solution-design.md`) dan API `Blitz.Net`
- [x] Pembuatan `PLAN.md`, `Progress.md`, `Directory.Build.props`, `global.json`, dan `NusantaraHeroes.slnx`
- [x] Integrasi paket NuGet: `Blitz.Net 1.0.0`, `Blitz.Net.Avalonia 1.0.0`, `Blitz.Net.Audio 1.0.0`, `Blitz.Net.Audio.OpenAL 1.0.0`, `Avalonia 11.3.22`
- [x] Setup bundel font SIL OFL (*Cinzel*, *Cinzel Decorative*, *Inter*) & lokalisasi dwibahasa (`ID` / `EN`)

### Fase 2: Aset Visual 2D & Animasi Pose-to-Pose (Rodin MCP — GPT Image Flare)
- [x] Key Art layar judul: panorama Kepulauan Dwipantara, Candi Majapahit, Garuda Emas & gerhana Batara Kala
- [x] Latar belakang Keraton/Kota (*Majapahit Citadel* & *Bali Raya Pura*)
- [x] Latar belakang Medan Perang (*Sawah & Candi Kuno* + *Kaldera Merapi Colossal Boss*)
- [x] Potret Pahlawan Legendaris (Gajah Mada, Si Pitung, Mpu Tantular, Calon Arang)
- [x] Lembar animasi *pose-to-pose* transparan (4 frame: Idle, Anticipation, Attack, Roar/Cast) untuk Garuda Emas, Pendekar Keris / Bhayangkara, Barong Agung, dan Batara Kala Colossal Boss
- [x] Atlas makhluk 7 Faksi, objek peta kepulauan, & ikon **Tujuh Pusaka Langit** + medali *Surya Majapahit* & *Gunungan Wayang*
- [x] Pemrosesan, pemotongan otomatis, & optimasi ukuran aset via Python Pillow (~12,5 MB total runtime)

### Fase 3: Core Strategy RPG Simulation (`NusantaraHeroes.Core`)
- [x] Katalog lengkap **7 Faksi × 7 Tier = 49 Makhluk** + **3 Colossal Boss**
- [x] **4 Hero Class** (Pendekar, Kesatria, Resi, Dukun Sakti) dengan 12 pahlawan legendaris Nusantara
- [x] **4 Mazhab Sihir** (*Ilmu Langit*, *Ilmu Alam*, *Ilmu Roh*, *Ilmu Pusaka*) dengan 16 mantra taktis
- [x] **Tujuh Pusaka Langit** & bonus set artefak
- [x] Peta Kepulauan (*Archipelago Map*) multi-pulau, pelabuhan Phinisi, Fog of War, & **A* Pathfinding** zero-allocation reusable
- [x] **4 Skenario Ekspansi**: *Rise of Majapahit*, *Secrets of Nusantara*, *The Southern Queen*, *Wrath of Batara Kala*
- [x] **Sistem Pertempuran Hex Taktis (15×11)** ala HoMM3 + **Colossal Creature Boss Battle** (2 hex, 3 fase)
- [x] **Fitur Modern**: *Living Kingdom*, *Hero Relationship System*, *Dynasty System*, *Mythological Events*, dan *Titah Raja / Sumpah Palapa*
- [x] Save/Load AOT-friendly berbasis `System.Text.Json` Source Generation

### Fase 4: Blitz.Net Rendering & Audio Gamelan (`Engine` & `Audio`)
- [x] `TitleDioramaGame`: diorama hidup Kepulauan Nusantara dengan lampu 2D & partikel bara Wayang
- [x] `AdventureMapGame`: kamera halus (`Camera2D`), Fog of War, pratinjau jalur A*, cahaya 2D (`LightingSystem`), & partikel musim
- [x] `HexBattleGame`: grid hex 15×11 layar penuh, animasi *pose-to-pose*, proyektil, pop-up damage, getaran kamera, & cahaya sihir
- [x] `CreditsWayangGame`: panggung *Wayang Kulit* dengan sorotan *blencong* & *Gunungan*
- [x] `GamelanAudioEngine`: sintesis tangga nada Pelog & Slendro, Gong Ageng, kendang perang, & SFX via `Blitz.Net.Audio` + OpenAL

### Fase 5: Antarmuka Avalonia Premium (`NusantaraHeroes.Desktop`)
- [x] Sistem desain *Nusantara Royal Lacquer & Gilded Brass* berbasis prinsip `frontend-design`
- [x] Layar Judul, Pemilih Ekspedisi/Ekspansi/Faksi/Pahlawan, HUD Peta Petualangan dengan Minimap & Medali *Surya Majapahit*
- [x] Layar Kota / Keraton interaktif (13 struktur & rekrutmen 7 tier), HUD Pertempuran Hex, Lontar Nusantara (Codex)
- [x] Modal Event Mitologi, Titah Raja, Dinasti & Relasi Pahlawan, dan Lemari Tujuh Pusaka Langit
- [x] Pengalih bahasa langsung (`ID` ↔ `EN`) & **Scrolling Credits** menghormati **Ariana Mischa Fadhila dari Syubadubin Studios**

### Fase 6: Pengujian, Optimasi & Screenshot Otomatis
- [x] 8/8 Unit test xUnit lulus di `NusantaraHeroes.Core.Tests`
- [x] Build `Release` bersih dengan **0 Warnings, 0 Errors**
- [x] Harness pengambilan screenshot otomatis (`--capture-screenshots`) & inspeksi visual seluruh 8 layar

### Fase 7: Dokumentasi Dwibahasa Lengkap
- [x] `README.md` (English) & `README.id.md` (Bahasa Indonesia) dengan galeri screenshot & kredit resmi
- [x] Dokumentasi mendalam di `docs/en/` dan `docs/id/`
- [x] Pembaruan akhir `PLAN.md` dan `Progress.md`

### Fase 8: Upgrade Peta HoMM3 HD, Kit Pemasaran & Rilis Lintas Platform (`v1.0.0`)
- [x] Compositor bioma mulus (`BakeSeamlessWorldTerrain`), *Jalan Batu Candi*, sungai jernih, prop isometrik tropis & animasi dunia hidup (`AdventureMapGame`)
- [x] 4 visual promosi media sosial Rodin MCP (`16:9`, `1:1`, `9:16`) & kit pemasaran dwibahasa di `docs/marketing/`
- [x] Installer lintas platform (`win-x64` Inno Setup `.exe` + `.zip`, `linux-x64` `.tar.gz` + `install.sh`, `osx-arm64` & `osx-x64` `.app` + `install-macos.sh`, `SHA256SUMS.txt`) & GitHub Release `v1.0.0`
