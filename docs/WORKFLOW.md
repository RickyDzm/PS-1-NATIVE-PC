# Panduan Permanen Porting Game PS1 Native PC (`v1.0.0`)

Checklist & alur standar dari file `.chd`, `.bin/.cue`, atau `.iso` sampai terbit di **PS1 Native PC Hub** & **GitHub Releases** — tanpa emulator, menggunakan static recompilation **`RetroPortingToolKit/psxrecomp`**.

---

## Prasyarat & Path Penting

- **Root proyek:** `D:\2. Kerjaan AI\PS 1 NATIVE`
- **Repo utama:** `D:\2. Kerjaan AI\PS 1 NATIVE\ps1-native-recomp` (branch `main`, remote `https://github.com/RickyDzm/PS-1-NATIVE-PC.git`)
- **Engine static recompiler:** `ps1-native-recomp\engine\psxrecomp` (`RetroPortingToolKit/psxrecomp`, MIT OpenBIOS)
- **Toolchain portabel:** gunakan kembali toolchain dari PS2 Native via `. .\env.ps1` (`cmake`, `ninja`, `llvm-mingw`, `python`, `mingit`)
- **Compiler Launcher/Hub:** `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- **Folder output portable:** `D:\2. Kerjaan AI\PS 1 NATIVE\Games\<Nama Game>\`
- **Folder arsip rilis:** `D:\2. Kerjaan AI\PS 1 NATIVE\Releases\<Nama Game> v1.0.0.zip`
- **AI Banner Lokal (Gratis, Tanpa Kuota):** **SD WebUI Forge** di `D:\2. Kerjaan AI\AI\`
  - Model: `D:\2. Kerjaan AI\AI\webui\models\Stable-diffusion\Juggernaut-XL_v9_RunDiffusionPhoto_v2.safetensors` (`6.62 GB`)
  - Jalankan via API: `D:\2. Kerjaan AI\AI\system\python\python.exe launch.py --api --skip-install` di `D:\2. Kerjaan AI\AI\webui\` (`http://127.0.0.1:7860`, cek readiness di `/sdapi/v1/progress`, matikan setelah selesai agar VRAM/RAM bebas)
- **Alat bantu di `launcher-template\tools\`:**
  - `set_exe_icon.exe` (`set_exe_icon.cs`) — tanam `icon.ico` ke executable runner
  - `capture_one.exe` (`capture_one.cs`) — ambil screenshot GUI Hub/Launcher
  - `gen_banner.py` — generate `game\banner.jpg` (`1344×756`) + gradasi gelap kiri via API SD WebUI Forge lokal
  - `creator_logo.ico` — ikon untuk `PS1 Native Hub.exe`

---

## Diagram Alur (8 Tahap)

```mermaid
flowchart TD
    A["1. Inspeksi Disc (BIN/CUE/ISO)"] --> B["2. Riset Cheat & Patch"]
    B --> C["3. Aktifkan env.ps1 & Recompile via psxrecomp"]
    C --> D["4. Cek Output & Overlay Capture"]
    D --> E["5. Siapkan Aset (Banner & Icon)"]
    E --> F["6. Pack Portable + Compile Launcher + ZIP"]
    F --> G["7. Screenshot Launcher + Uji Jalan"]
    G --> H["8. Update Hub, Push & GitHub Release"]
```

---

## Tahap Demi Tahap

### 1. Inspeksi Disc (`.chd` / `.bin/.cue` / `.iso` / `.img`)
- Baca `SYSTEM.CNF` di dalam disc (Mode 2 Form 1 `2352` byte offset `24`, ISO `2048` byte offset `0`, atau `.chd` lewat `tools/psx_chd.py` + `libchdr.dll` — mendukung kompresi LZMA/zlib/FLAC/zstd untuk `MODE1_RAW`, `MODE2_RAW`, `AUDIO`).
- Catat **Serial** (`SLUS`/`SLES`/`SLPS`/`SCUS`/`SCES`/`SCPS`), region (`NTSC-U`/`PAL`/`NTSC-J`), dan nama executable utama.
- Tentukan `<slug>` huruf kecil dengan tanda `-` (mis. `tomba`, `crash-bandicoot`).

### 2. Riset Cheat & Patch
- Kumpulkan kode **GameShark / Action Replay** raw & patch widescreen/60 FPS jika tersedia.
- Simpan di `game\cheats.cht` dengan format `[Nama Cheat]`, dan masukkan nama section default nonaktif ke `game\cheats_disabled.txt`.

### 3. Static Recompilation via `psxrecomp`
Aktifkan toolchain portabel di PowerShell:
```powershell
cd "D:\2. Kerjaan AI\PS 1 NATIVE\ps1-native-recomp"
. .\env.ps1
```
Gunakan CLI/tool bawaan `engine\psxrecomp`:
- Inspeksi disc: `python engine\psxrecomp\tools\inspect_disc_inventory.py <disc>`
- Buat/kelola project game baru: `python engine\psxrecomp\psxrecomp_cli.py --help`
- Generate BIOS backend (OpenBIOS MIT, tanpa perlu dump BIOS retail):
  ```powershell
  bash engine/psxrecomp/tools/regen_bios.sh --config engine/psxrecomp/bios/OpenBIOS.toml
  ```
- Recompile & build executable native Windows x64 ke `bin\ps1run.exe` (atau runner spesifik game) dan catat overlay/seed yang dibutuhkan.

### 4. Cek Output & Overlay Capture
- Pastikan game boot ke logo/title screen dengan runtime `psxrecomp`.
- Jika ada overlay yang di-load dinamis dari CD, jalankan `compile_overlays.py` / `aot_overlay_pipeline.py` agar dieksekusi secara native.

### 5. Aset & Tema Kustom
- **`game\banner.jpg` (`1344×756`):** ilustrasi *cinematic* tanpa teks dengan sisi kiri gelap (agar judul launcher terbaca jelas).
  - Gunakan SD WebUI Forge lokal (`D:\2. Kerjaan AI\AI`, model `Juggernaut XL v9`) lewat helper:
    ```powershell
    python launcher-template\tools\gen_banner.py --prompt "<deskripsi cinematic game tanpa teks>" --out "D:\2. Kerjaan AI\PS 1 NATIVE\Games\<Nama Game>\game\banner.jpg"
    ```
  - Parameter default: `1344×756`, `DPM++ 2M Karras`, `28` steps, `CFG 5.5` + gradasi gelap halus di sisi kiri.
- **`game\icon.ico` (multi-size `256/128/64/48/32/16`):** logo/emblem game.
- Tambahkan entri game di:
  1. `launcher-template\GameHub.cs` (`Catalog`)
  2. `launcher-template\GameLauncher.cs` (`ApplyTheme`)
  3. `launcher-template\publish_update.ps1` (`$Games`)

### 6. Packaging Portable (`Games\<Nama Game>\`)
Isi folder game:
- `bin\` — executable native hasil compile (`ps1run.exe`) & DLL runtime (SDL3/SDL2 dll, plus `libchdr.dll` jika memakai `.chd`)
- `game\` — `banner.jpg`, `icon.ico`, `creator_logo.png`, `cheats.cht`, `cheats_disabled.txt`, serta data/overlay hasil recomp
- `saves\` — folder kosong (jangan diikutkan ke dalam ZIP)
- `game.json` — manifest launcher (`title`, `serial`, `runner`, `launcher`, `gameDir`, `memcardDir`, dll.)
- `<Nama Game> Launcher.exe` — dicompile oleh `publish_update.ps1`

Tanam ikon ke runner:
```powershell
& "launcher-template\tools\set_exe_icon.exe" "D:\2. Kerjaan AI\PS 1 NATIVE\Games\<Nama Game>\bin\ps1run.exe" "D:\2. Kerjaan AI\PS 1 NATIVE\Games\<Nama Game>\game\icon.ico"
```

### 7. Uji Akhir
- Ambil screenshot GUI launcher:
  ```powershell
  & "launcher-template\tools\capture_one.exe" "D:\2. Kerjaan AI\PS 1 NATIVE\Games\<Nama Game>\<Nama Game> Launcher.exe" "docs\launcher_<slug>.png"
  ```
- Uji jalankan game dari launcher dan pastikan status `Disc ready` & FPS/audio stabil.

### 8. Publikasi Hub & GitHub Releases
1. Jalankan build & zip:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\launcher-template\publish_update.ps1 -Version v1.0.0
   ```
2. Push perubahan ke `main` di `https://github.com/RickyDzm/PS-1-NATIVE-PC.git`.
3. Upload release dengan flag `-Upload` (Hub akan otomatis ditandai sebagai `--latest`).
4. Sinkronkan `DownloadUrl` di `GameHub.cs` — ingat GitHub mengganti spasi di nama asset ZIP menjadi titik (`.`).
