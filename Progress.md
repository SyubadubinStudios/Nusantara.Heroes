# Progress.md — Nusantara Heroes: Rise of the Archipelago

> Log pelacakan progres pengembangan — **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

## Ringkasan Status

| Fase | Status | Catatan |
|---|---|---|
| 1. Fondasi Proyek & Arsitektur | ✅ Done | Solusi `.NET 10` (`NusantaraHeroes.slnx`), Blitz.Net 1.0.0, Avalonia 11.3.22, font OFL |
| 2. Aset Visual 2D & Animasi Pose-to-Pose | ✅ Done | 10 generasi Rodin MCP (`GPT Image 2.5 Flare`) → 46 aset runtime optimal (~12,5 MB) |
| 3. Core Strategy RPG Simulation | ✅ Done | 7 Faksi × 7 Tier (49 makhluk), 3 Boss Kolosal, 16 mantra, 7 Pusaka, A*, Hex Combat, Fitur Modern |
| 4. Blitz.Net Rendering & Gamelan Audio | ✅ Done | 4 `Blitz.Net.Game` (`Title`, `Adventure`, `HexBattle`, `Credits`) + Pelog/Slendro Gamelan DSP |
| 5. Antarmuka Avalonia Premium | ✅ Done | Desain *Royal Teak & Gilded Brass*, Keraton UI, Minimap, Codex, Modal, ID/EN, Scrolling Credits |
| 6. Pengujian & Screenshot Otomatis | ✅ Done | Build Release **0 Warnings / 0 Errors**, **8/8 xUnit tests passed**, 8 screenshot terverifikasi visual |
| 7. Dokumentasi Dwibahasa (EN & ID) | ✅ Done | `README.md`, `README.id.md`, `docs/en/*`, `docs/id/*` lengkap dengan screenshot & kredit |

---

## Log Aktivitas

### Sesi 1 — Implementasi Lengkap & Verifikasi Visual
- [x] Membaca spesifikasi lengkap dari `Nusantara_Heroes_Rise_of_the_Archipelago.txt`, `solution-design.md`, dan panduan `frontend-design`.
- [x] Membuat 5 proyek dalam `NusantaraHeroes.slnx`: `Core`, `Audio`, `Engine`, `Desktop`, dan `Core.Tests`.
- [x] Menghasilkan seluruh ilustrasi 2D, potret pahlawan, ikon *Tujuh Pusaka Langit*, objek peta kepulauan, atlas makhluk, dan 4 strip animasi *pose-to-pose* transparan melalui Rodin MCP (`GenerateImageWithGptImageFlare`), lalu di-slice dan dioptimalkan dengan Python Pillow.
- [x] Mengimplementasikan simulasi strategi lengkap di `NusantaraHeroes.Core`: 49 makhluk, 3 Boss Kolosal multi-hex 3-fase, 12 pahlawan (4 kelas), 16 mantra (4 mazhab), 7 Pusaka Langit, 4 Ekspansi, pathfinder A* tanpa alokasi ulang, pertarungan hex 15×11, Living Kingdom, Hero Relationships, Dynasty, Mythological Events, Titah Raja, dan Save/Load AOT JSON.
- [x] Mengimplementasikan `GamelanAudioEngine` (tangga nada Pelog & Slendro + Gong Ageng + Kendang + SFX via `Blitz.Net.Audio` + `OpenALAudioOutput`) dan memperbaiki urutan argumen konstruktor `AudioClip(samples, channels, sampleRate)` yang tertangkap otomatis oleh unit test.
- [x] Mengimplementasikan 4 engine visual `Blitz.Net` (`TitleDioramaGame`, `AdventureMapGame`, `HexBattleGame`, `CreditsWayangGame`) dengan `LightingSystem`, `ParticleSystem2D`, `Camera2D`, dan *pose-to-pose sprite animator*.
- [x] Membangun aplikasi desktop Avalonia 11.3 (`NusantaraHeroes.Desktop`) lengkap dengan tema *Nusantara Royal Lacquer & Gilded Brass*, minimap interaktif, tombol bundar *Surya Majapahit*, pengalih bahasa langsung `ID/EN`, dan *Scrolling Wayang Credits* untuk **Ariana Mischa Fadhila dari Syubadubin Studios**.
- [x] Menangkap 8 screenshot otomatis (`--capture-screenshots`), melakukan audit visual langsung, dan menerapkan 5 penyempurnaan (widescreen full-bleed hex battlefield `1200×620`, penempatan spawn anti-tumpuk untuk Boss Kolosal Batara Kala, penyesuaian pita sumber daya atas, perataan tengah *Scrolling Credits*, serta sorotan tab aktif di Lontar Nusantara).
- [x] Menyelesaikan seluruh dokumentasi dwibahasa (`README.md`, `README.id.md`, `docs/en/*`, `docs/id/*`).

### Sesi 2 — Peningkatan Peta HoMM3 HD, Kit Pemasaran Media Sosial & Rilis Lintas Platform
- [x] Meng-upgrade `AdventureMapGame` menjadi peta lukisan hidup bergaya HoMM3 HD: compositor bioma tanpa batas kotak (`BakeSeamlessWorldTerrain`), *Jalan Batu Candi* berbatu, sungai jernih, hutan tropis & gunung karst berlapis, peti harta, penggergajian kayu jati, pasar rempah, air terjun teratai, obor menyala, bendera berkibar, kilau sihir, awan bergerak, kabut *Fog of War* halus, gerak pahlawan mulus, dan Minimap berbingkai kompas `N/E/S/W`.
- [x] Menghasilkan 4 poster promosi media sosial (16:9 Launch Banner, 16:9 7-Factions Clash, 1:1 Tujuh Pusaka Square, 9:16 Reels/TikTok Poster) melalui Rodin MCP (`GenerateImageWithGptImageFlare`) dan menyusun kit pemasaran dwibahasa di `docs/marketing/`.
- [x] Menyiapkan skrip kemasan & installer lintas platform (`installer/build-releases.ps1`, Inno Setup `NusantaraHeroes.iss`, Linux `install.sh`, macOS `.app` `install-macos.sh`, & GitHub Actions `.github/workflows/release.yml`).
- [x] Memindahkan seluruh solusi ke repositori `C:\experiment\syubadubin\Nusantara.Heroes`, commit, push ke GitHub, merilis installer lintas platform `v1.0.0`, serta membersihkan folder origin.
- [x] Menambahkan tipografi judul, keterangan, lencana fitur, dan kredit studio pada 4 poster promosi serta membuat 4 kartu *showcase* screenshot in-game berbingkai (`social_ingame_adventure_map.png`, `social_ingame_tactical_battle.png`, `social_ingame_colossal_boss.png`, `social_ingame_features_collage.png`) di `docs/marketing/images/`.
