<p align="center">
  <img src="assets/icons/items/surya_majapahit.png" width="110" alt="Lambang Surya Majapahit Nusantara Heroes" />
</p>

<h1 align="center">Nusantara Heroes: Rise of the Archipelago</h1>

<p align="center">
  <b>Penerus Spiritual Heroes of Might and Magic III dengan Jiwa Budaya Indonesia</b><br/>
  <i>Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios</i><br/>
  <a href="README.md">Read in English</a> &nbsp;•&nbsp;
  <a href="https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/tag/v1.0.0">Unduh Installer (v1.0.0)</a> &nbsp;•&nbsp;
  <a href="docs/marketing/README.id.md">Kit Pemasaran &amp; Media Sosial</a>
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4" />
  <img alt="Avalonia UI 11.3" src="https://img.shields.io/badge/Avalonia%20UI-11.3-8B44AC" />
  <img alt="Blitz.Net 1.0" src="https://img.shields.io/badge/Blitz.Net-1.0-D9A441" />
  <img alt="Dwibahasa ID/EN" src="https://img.shields.io/badge/Bahasa-ID%20%7C%20EN-2D7A6E" />
  <img alt="Rilis v1.0.0" src="https://img.shields.io/badge/Rilis-v1.0.0-B83B2A" />
</p>

> *"Ketika kerajaan jatuh, pusaka-pusaka kuno memanggil para pahlawan Nusantara. Satukan kepulauan, bangkitkan legenda, dan taklukkan kegelapan yang telah menunggu sejak awal zaman."*

**Nusantara Heroes: Rise of the Archipelago** adalah game *turn-based fantasy strategy RPG* yang dibangun menggunakan **.NET 10**, **Avalonia UI**, dan game engine 2D **Blitz.Net** — mengangkat kekayaan kerajaan Nusantara, mitologi Indonesia, arsitektur Keraton, panggung *Wayang Kulit*, serta musik *Gamelan* prosedural.

![Layar Judul Nusantara Heroes](docs/screenshots/01_title_screen.png)

---

## Unduh & Installer Lintas Platform (`v1.0.0`)

Seluruh paket bersifat **self-contained** (tidak perlu memasang .NET runtime terpisah) dan tersedia di [GitHub Releases v1.0.0](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/tag/v1.0.0):

| Platform | Paket Unduhan | Cara Instalasi |
|---|---|---|
| **Windows (x64) — Disarankan** | [`NusantaraHeroes-v1.0.0-win-x64-Setup.exe`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-win-x64-Setup.exe) | Jalankan wizard Inno Setup (otomatis membuat pintasan Start Menu, Desktop & Uninstaller) |
| **Windows (x64) — Portabel** | [`NusantaraHeroes-v1.0.0-win-x64-portable.zip`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-win-x64-portable.zip) | Ekstrak lalu jalankan `NusantaraHeroes.Desktop.exe` |
| **Linux (x64)** | [`NusantaraHeroes-v1.0.0-linux-x64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-linux-x64-installer.tar.gz) | Ekstrak lalu jalankan `chmod +x install.sh && ./install.sh` (memasang menu aplikasi & perintah `nusantara-heroes`) |
| **macOS (Apple Silicon M1–M4)** | [`NusantaraHeroes-v1.0.0-osx-arm64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-osx-arm64-installer.tar.gz) | Ekstrak lalu jalankan `chmod +x install-macos.sh && ./install-macos.sh` (memasang `Nusantara Heroes.app` ke `/Applications`) |
| **macOS (Intel x64)** | [`NusantaraHeroes-v1.0.0-osx-x64-installer.tar.gz`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/NusantaraHeroes-v1.0.0-osx-x64-installer.tar.gz) | Ekstrak lalu jalankan `chmod +x install-macos.sh && ./install-macos.sh` |
| **Verifikasi Hash** | [`SHA256SUMS.txt`](https://github.com/SyubadubinStudios/Nusantara.Heroes/releases/download/v1.0.0/SHA256SUMS.txt) | Cek integritas SHA-256 setiap berkas rilis |

---

## Fitur Utama

| Sistem | Rincian |
|---|---|
| **7 Faksi & 49 Makhluk** | Daftar 7 tier lengkap untuk **Kerajaan Majapahit**, **Pajajaran**, **Bali Raya**, **Dayak Borneo**, **Kesultanan Laut Sriwijaya**, **Bone dan Sulawesi**, serta **Alam Gaib** |
| **4 Kelas Pahlawan** | **Pendekar** (*Si Pitung, Jaka Tingkir, Panji*), **Kesatria** (*Gajah Mada, Sultan Hasanuddin, Prabu Siliwangi, Laksamana Malahayati*), **Resi** (*Mpu Tantular, Dang Hyang Nirartha, Panglima Burung*), dan **Dukun Sakti** (*Calon Arang, Ki Ageng Selo*) |
| **4 Mazhab Sihir (16 Mantra)** | **Ilmu Langit**, **Ilmu Alam**, **Ilmu Roh**, dan **Ilmu Pusaka** |
| **Tujuh Pusaka Langit** | Artefak legendaris (*Keris Mpu Gandring, Kujang Prabu Siliwangi, Tombak Kiai Plered, Badik Raja Bone, Mahkota Sriwijaya, Cakra Sudarsana, Genta Suci Bali*) dengan bonus set kerajaan |
| **Peta Kepulauan Lukisan Hidup & Beranimasi** | Bioma menyatu alami tanpa batas kotak, *Jalan Batu Candi*, sungai jernih, hutan tropis & pegunungan karst berlapis, bendera berkibar, obor menyala, bayangan awan bergerak, minimap kompas `N/E/S/W`, & pathfinding A* |
| **Pertempuran Hex Taktis 15×11** | Mekanik klasik HoMM3: Tunggu, Bertahan, Serangan Balik, Tanpa Balas, Tebasan Ganda, Penalti Jarak Jauh, Moral & Keberuntungan, Pratinjau Damage, Otomatis AI, serta animasi *pose-to-pose* |
| **Colossal Creature Battle** | Pertarungan Boss Kolosal multi-hex 3 fase (**Avatar Batara Kala**, **Antaboga Purba**, **Penjaga Samudra Selatan**) dengan serangan area *Gelombang Gerhana Kala* |
| **Fitur Strategi Modern** | **Living Kingdom** (siklus Musim Kemarau/Hujan/Purnama/Gerhana), **Hero Relationship System** (*Sumpah Sedarah*), **Dynasty System** (*Trahing Dinasti*), **Mythological Events** interaktif, serta **Titah Raja** mingguan |
| **4 Babak Ekspansi** | *Rise of Majapahit*, *Secrets of Nusantara*, *The Southern Queen*, dan *Wrath of Batara Kala* |
| **Blitz.Net 2D + Audio Gamelan DSP** | Rasterizer 2D multithread, `LightingSystem` 2D dinamis, `ParticleSystem2D`, strip animasi *pose-to-pose*, serta musik Gamelan Pelog/Slendro & SFX prosedural via `Blitz.Net.Audio` + OpenAL |
| **Dwibahasa ID/EN & Kredit Wayang** | Pengalih bahasa instan **Bahasa Indonesia ↔ English** di seluruh layar + *scrolling credits* panggung Wayang Kulit |

---

## Galeri Screenshot

<table>
  <tr>
    <td><img src="docs/screenshots/02_expedition_setup.png" alt="Persiapan Ekspedisi" /><br/><sub><b>Persiapan Ekspedisi</b> — 4 Ekspansi, 7 Faksi &amp; 4 Kelas Pahlawan</sub></td>
    <td><img src="docs/screenshots/03_adventure_map.png" alt="Peta Petualangan Kepulauan" /><br/><sub><b>Peta Kepulauan Lukisan Hidup</b> — Bioma menyatu, Jalan Batu Candi, sungai, cahaya 2D &amp; Minimap Kompas</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/04_keraton_town.png" alt="Layar Keraton Trowulan" /><br/><sub><b>Layar Keraton Trowulan</b> — Pembangunan Struktur &amp; Rekrutmen 7 Tier</sub></td>
    <td><img src="docs/screenshots/05_tactical_hex_battle.png" alt="Pertempuran Hex Taktis" /><br/><sub><b>Medan Perang Hex 15×11</b> — Makhluk animasi pose-to-pose &amp; pita inisiatif</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/06_colossal_boss_battle.png" alt="Pertarungan Boss Kolosal" /><br/><sub><b>Pertempuran Boss Kolosal</b> — Avatar Batara Kala 3 fase di Kaldera Merapi</sub></td>
    <td><img src="docs/screenshots/07_nusantara_codex.png" alt="Lontar Nusantara" /><br/><sub><b>Lontar Nusantara</b> — Ensiklopedia Faksi, Ilmu Sihir, Pahlawan &amp; Tujuh Pusaka</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/screenshots/08_scrolling_credits.png" width="760" alt="Kredit Bergulir Wayang Kulit" /><br/><sub><b>Kredit Bergulir Wayang Kulit</b> — Sorotan Blencong &amp; Penghormatan Studio</sub></td>
  </tr>
</table>

---

## Build dari Source Code

### Prasyarat
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows, Linux, atau macOS)

```bash
# Build seluruh solusi mode Release
dotnet build NusantaraHeroes.slnx -c Release

# Jalankan seluruh unit test xUnit
dotnet test NusantaraHeroes.slnx -c Release

# Jalankan aplikasi game
dotnet run --project src/NusantaraHeroes.Desktop -c Release

# Bangun seluruh installer lintas platform secara lokal (Windows)
powershell -ExecutionPolicy Bypass -File installer/build-releases.ps1 -Version 1.0.0
```

---

## Dokumentasi & Kit Pemasaran

![Banner Peluncuran Promosi Nusantara Heroes](docs/marketing/images/promo_hero_banner_16x9.png)

| Topik | Bahasa Indonesia | English |
|---|---|---|
| Arsitektur & Optimasi Performa | [docs/id/arsitektur.md](docs/id/arsitektur.md) | [docs/en/architecture.md](docs/en/architecture.md) |
| Panduan Bermain & Strategi | [docs/id/panduan-bermain.md](docs/id/panduan-bermain.md) | [docs/en/gameplay-guide.md](docs/en/gameplay-guide.md) |
| Ensiklopedia Faksi, Ilmu & Pusaka | [docs/id/faksi-dan-lore.md](docs/id/faksi-dan-lore.md) | [docs/en/factions-and-lore.md](docs/en/factions-and-lore.md) |
| Kit Pemasaran & Media Sosial | [docs/marketing/README.id.md](docs/marketing/README.id.md) | [docs/marketing/README.md](docs/marketing/README.md) |
| Roadmap & Progres | [PLAN.md](PLAN.md) | [Progress.md](Progress.md) |

---

## Kredit

**Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

Dibangun menggunakan [.NET 10](https://dotnet.microsoft.com/), [Avalonia UI](https://avaloniaui.net/), dan [Blitz.Net](https://github.com/DotNetVibeCoderz/Vibe_Graphics/tree/main/Blitz.Net). Tipografi judul memakai font SIL OFL Cinzel & Cinzel Decorative dipadukan dengan Inter. Ilustrasi 2D, tekstur peta, animasi *pose-to-pose*, dan materi promosi media sosial dibuat bersama Rodin MCP (`GPT Image 2.5 Flare`). Berlisensi [MIT](LICENSE).
