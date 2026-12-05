<p align="center">
  <img src="assets/icons/items/surya_majapahit.png" width="110" alt="Nusantara Heroes Surya Majapahit Emblem" />
</p>

<h1 align="center">Nusantara Heroes: Rise of the Archipelago</h1>

<p align="center">
  <b>A Spiritual Successor to Heroes of Might and Magic III with Indonesian Soul</b><br/>
  <i>Created by Ariana Mischa Fadhila of Syubadubin Studios</i><br/>
  <a href="README.id.md">Baca dalam Bahasa Indonesia</a> &nbsp;•&nbsp;
  <a href="https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/tag/v1.0.0">Download Installers (v1.0.0)</a> &nbsp;•&nbsp;
  <a href="docs/marketing/README.md">Marketing &amp; Press Kit</a>
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4" />
  <img alt="Avalonia UI 11.3" src="https://img.shields.io/badge/Avalonia%20UI-11.3-8B44AC" />
  <img alt="Blitz.Net 1.0" src="https://img.shields.io/badge/Blitz.Net-1.0-D9A441" />
  <img alt="Bilingual EN/ID" src="https://img.shields.io/badge/Language-EN%20%7C%20ID-2D7A6E" />
  <img alt="Release v1.0.0" src="https://img.shields.io/badge/Release-v1.0.0-B83B2A" />
</p>

> *"When kingdoms fall, ancient heirlooms summon the heroes of Nusantara. Unite the archipelago, awaken legends, and conquer the darkness waiting since the dawn of time."*

**Nusantara Heroes: Rise of the Archipelago** is a turn-based fantasy strategy RPG built with **.NET 10**, **Avalonia UI**, and the **Blitz.Net** 2D game engine — celebrating Indonesian kingdoms, folklore, royal *Keraton* architecture, *Wayang Kulit* visual drama, and procedural bronze *Gamelan* music.

![Nusantara Heroes Title Screen](docs/screenshots/01_title_screen.png)

---

## Download & Installers (`v1.0.0`)

Pre-built **self-contained** installers (no .NET runtime required!) are published on [GitHub Releases v1.0.0](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/tag/v1.0.0):

| Platform | Package | Installation |
|---|---|---|
| **Windows (x64) — Recommended** | [`NusantaraHeroes-v1.0.0-win-x64-Setup.exe`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-win-x64-Setup.exe) | Run the Inno Setup wizard (Start Menu + Desktop shortcut + Uninstaller) |
| **Windows (x64) — Portable** | [`NusantaraHeroes-v1.0.0-win-x64-portable.zip`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-win-x64-portable.zip) | Extract and launch `NusantaraHeroes.Desktop.exe` |
| **Linux (x64)** | [`NusantaraHeroes-v1.0.0-linux-x64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-linux-x64-installer.tar.gz) | Extract & run `chmod +x install.sh && ./install.sh` (adds desktop launcher + `nusantara-heroes` CLI) |
| **macOS (Apple Silicon M1–M4)** | [`NusantaraHeroes-v1.0.0-osx-arm64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-osx-arm64-installer.tar.gz) | Extract & run `chmod +x install-macos.sh && ./install-macos.sh` (installs `Nusantara Heroes.app` to `/Applications`) |
| **macOS (Intel x64)** | [`NusantaraHeroes-v1.0.0-osx-x64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-osx-x64-installer.tar.gz) | Extract & run `chmod +x install-macos.sh && ./install-macos.sh` |
| **Checksums** | [`SHA256SUMS.txt`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/SHA256SUMS.txt) | Verify integrity of every downloaded package |

---

## Highlights & Features

| System | Details |
|---|---|
| **7 Kingdoms & 49 Creatures** | Full 7-tier HoMM3 rosters for **Majapahit**, **Pajajaran**, **Bali Raya**, **Dayak Borneo**, **Sriwijaya**, **Bone & Sulawesi**, and **Alam Gaib** |
| **4 Hero Classes** | **Pendekar** (*Si Pitung, Jaka Tingkir, Panji*), **Kesatria** (*Gajah Mada, Sultan Hasanuddin, Prabu Siliwangi, Laksamana Malahayati*), **Resi** (*Mpu Tantular, Dang Hyang Nirartha, Panglima Burung*), and **Dukun Sakti** (*Calon Arang, Ki Ageng Selo*) |
| **4 Magic Schools (16 Spells)** | **Ilmu Langit**, **Ilmu Alam**, **Ilmu Roh**, and **Ilmu Pusaka** |
| **Tujuh Pusaka Langit** | Legendary collectible Sky Relics (*Keris Mpu Gandring, Kujang Prabu Siliwangi, Tombak Kiai Plered, Badik Raja Bone, Mahkota Sriwijaya, Cakra Sudarsana, Genta Suci Bali*) with set bonuses |
| **Painterly Animated Archipelago Map** | Seamless biome-blended islands, winding cobblestone *Jalan Batu Candi* roads, sparkling rivers, layered tropical forests & karst mountains, fluttering banners, flickering *obor* braziers, drifting clouds, compass minimap, and pooled A* pathfinding |
| **15×11 Tactical Hex Combat** | Classic HoMM3 rules: Wait, Defend, Retaliation, No-Retaliation, Double Strike, Ranged Penalty, Morale & Luck procs, Hover Damage Preview, Auto-Combat AI, and pose-to-pose animated sprites |
| **Colossal Creature Battles** | Multi-hex 3-phase boss encounters (**Avatar of Batara Kala**, **Primordial Antaboga**, **Southern Ocean Leviathan**) with telegraphed AoE *Eclipse Shockwaves* |
| **Modern Strategy Systems** | **Living Kingdom** (Monsoon/Eclipse seasonal cycles), **Hero Relationships** (*Sumpah Sedarah* combat bonds), **Dynasty System** (*Trahing Dinasti* ranks & perks), **Mythological Events**, and weekly **Council Decrees** (*Titah Raja*) |
| **4 Expansion Chapters** | *Rise of Majapahit*, *Secrets of Nusantara*, *The Southern Queen*, and *Wrath of Batara Kala* |
| **Blitz.Net 2D Engine + Gamelan DSP** | Multithreaded software rasterizer, dynamic 2D `LightingSystem`, `ParticleSystem2D`, pose-to-pose sprite strips, and procedural Pelog/Slendro Gamelan music & SFX via `Blitz.Net.Audio` + OpenAL |
| **In-Game Bilingual Switch & Scrolling Credits** | Instant **Indonesian ↔ English** switching across all screens + theatrical Wayang Kulit scrolling credits |

---

## Screenshot Gallery

<table>
  <tr>
    <td><img src="docs/screenshots/02_expedition_setup.png" alt="Expedition Setup" /><br/><sub><b>Expedition Setup</b> — 4 Expansions, 7 Factions &amp; 4 Hero Classes</sub></td>
    <td><img src="docs/screenshots/03_adventure_map.png" alt="Archipelago Adventure Map" /><br/><sub><b>Painterly Animated Archipelago Map</b> — Seamless biomes, cobblestone roads, rivers, 2D lights &amp; Compass Minimap</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/04_keraton_town.png" alt="Keraton Town Screen" /><br/><sub><b>Keraton Trowulan Town Screen</b> — Construction ledger &amp; 7-tier recruitment</sub></td>
    <td><img src="docs/screenshots/05_tactical_hex_battle.png" alt="Tactical Hex Battlefield" /><br/><sub><b>15×11 Tactical Hex Combat</b> — Pose-to-pose Nusantara creatures &amp; Initiative bar</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/06_colossal_boss_battle.png" alt="Colossal Boss Battle" /><br/><sub><b>Colossal Boss Battle</b> — Multi-hex 3-phase Avatar of Batara Kala at Mount Merapi</sub></td>
    <td><img src="docs/screenshots/07_nusantara_codex.png" alt="Nusantara Codex" /><br/><sub><b>Lontar Nusantara Codex</b> — Encyclopedia of Factions, Magic, Heroes &amp; Sky Relics</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/screenshots/08_scrolling_credits.png" width="760" alt="Wayang Kulit Scrolling Credits" /><br/><sub><b>Wayang Kulit Scrolling Credits</b> — Blencong lighting &amp; Studio Tribute</sub></td>
  </tr>
</table>

---

## Build from Source

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows, Linux, or macOS desktop)

```bash
# Restore and build the entire solution
dotnet build NusantaraHeroes.slnx -c Release

# Run the xUnit verification suite
dotnet test NusantaraHeroes.slnx -c Release

# Launch the game
dotnet run --project src/NusantaraHeroes.Desktop -c Release

# Build cross-platform release installers locally (Windows)
pwsh -File installer/build-releases.ps1 -Version 1.0.0
```

---

## Documentation & Marketing Kit

![Nusantara Heroes Promo Launch Banner](docs/marketing/images/promo_hero_banner_16x9.png)

| Topic | English | Bahasa Indonesia |
|---|---|---|
| Architecture & Performance | [docs/en/architecture.md](docs/en/architecture.md) | [docs/id/arsitektur.md](docs/id/arsitektur.md) |
| Gameplay & Strategy Guide | [docs/en/gameplay-guide.md](docs/en/gameplay-guide.md) | [docs/id/panduan-bermain.md](docs/id/panduan-bermain.md) |
| Factions, Heroes, Magic & Relics | [docs/en/factions-and-lore.md](docs/en/factions-and-lore.md) | [docs/id/faksi-dan-lore.md](docs/id/faksi-dan-lore.md) |
| Social Media Marketing & Press Kit | [docs/marketing/README.md](docs/marketing/README.md) | [docs/marketing/README.id.md](docs/marketing/README.id.md) |
| Roadmap & Tracking | [PLAN.md](PLAN.md) | [Progress.md](Progress.md) |

---

## Credits

**Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**
*Created by Ariana Mischa Fadhila of Syubadubin Studios*

Built with [.NET 10](https://dotnet.microsoft.com/), [Avalonia UI](https://avaloniaui.net/), and [Blitz.Net](https://github.com/DotNetVibeCoderz/Vibe_Graphics/tree/main/Blitz.Net). Display typography uses SIL OFL Cinzel & Cinzel Decorative paired with Inter. 2D art, animated terrain textures, pose-to-pose sprite sheets, and social media visuals created with Rodin MCP (`GPT Image 2.5 Flare`). Licensed under [MIT](LICENSE).
