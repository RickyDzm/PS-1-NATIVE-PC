# PS1 Native PC Hub & Launcher (`v1.0.0`)

Proyek porting **PlayStation 1 (PS1 / PSX)** agar berjalan **native di PC Windows tanpa emulator**, menggunakan static recompilation **[`RetroPortingToolKit/psxrecomp`](https://github.com/RetroPortingToolKit/psxrecomp)** (dengan OpenBIOS MIT).

Dilengkapi dengan **PS1 Native PC Hub** dan **Game Launcher** portabel (zero dependency, dicompile dengan `.NET Framework 4.0 csc.exe`).

![PS1 Native PC Hub](docs/hub_preview.png)

## Fitur Utama

### PS1 Native PC Hub (`PS1 Native Hub.exe`)
- Katalog game & auto-detect port lokal di `Games\<Nama Game>\game.json`
- Filter **Semua / Terpasang / Favorit**, pencarian cepat, sort nama & waktu main
- Pelacakan waktu bermain (`.hub_user_state.json`) & bahasa **ID / EN**
- Auto-check update & unduh rilis langsung dari **GitHub Releases** (`RickyDzm/PS-1-NATIVE-PC`)

### PS1 Game Launcher (`GameLauncher.cs`)
- Hero banner `1344×756` dengan gradasi gelap & tema warna unik per game
- **PS1 Disc Inspector**: membaca `SYSTEM.CNF` dari `.bin/.cue`, `.iso`, dan `.img` (mendukung Mode 2 Form 1 `2352` byte & ISO `2048` byte), serta dukungan native `.chd` (via `libchdr` di runtime `psxrecomp`)
- Pengaturan: Resolusi (`1x–4x`), Filter (`Sharp/Smooth/CRT`), Backend (`Auto/OpenGL/Software`), Kontroler (`DualShock/Analog/Digital`), BIOS (`OpenBIOS` / `SCPH1001.BIN`), Widescreen 16:9, Fullscreen, PGXP Anti-Wobble, Fast CD Loading, Audio
- Panel Cheats (`.cht` / `.pnach` + `cheats_disabled.txt`)

![PS1 Native Launcher Preview](docs/launcher_preview.png)

## Struktur Repository

```text
ps1-native-recomp/
├── docs/
│   ├── WORKFLOW.md          # Panduan porting PS1 dari disc ke rilis
│   ├── hub_preview.png
│   └── launcher_preview.png
├── launcher-template/
│   ├── GameHub.cs           # Source PS1 Native PC Hub
│   ├── GameLauncher.cs      # Template Launcher per game
│   ├── publish_update.ps1   # Build, package ZIP, & publish GitHub Release
│   ├── version.txt
│   └── tools/               # set_exe_icon.cs, capture_one.cs, creator_logo.ico
├── env.ps1                  # Loader toolchain portabel (cmake, ninja, llvm-mingw, python, mingit)
└── engine/psxrecomp/        # (local clone, di-ignore di git) RetroPortingToolKit/psxrecomp
```

## Build Hub & Packaging

```powershell
powershell -ExecutionPolicy Bypass -File .\launcher-template\publish_update.ps1 -Version v1.0.0
```

Tambahkan `-Upload` untuk menerbitkan ke **GitHub Releases** (memerlukan `gh` CLI terautentikasi).

---

Dibuat oleh **Ricky_Dzm** · Repo: https://github.com/RickyDzm/PS-1-NATIVE-PC
