param(
    [string]$ChdDir = "D:\2. Kerjaan AI\BAHASA INDONESIA PS 1\Release CHD",
    [string]$Filter = ""
)

$ErrorActionPreference = "Stop"
$Root = "D:\2. Kerjaan AI\PS 1 NATIVE"
$Repo = "$Root\ps1-native-recomp"
$Engine = "$Repo\engine\psxrecomp"
$Ports = "$Repo\ports"
$Games = "$Root\Games"
$Tpl = "$Repo\launcher-template"
$Tools = "$Tpl\tools"
$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$Tc = "C:/Users/Ricky Saputra/.local/share/retcomm/toolchains/cmake-clang-v1/1.0.14"
$LogFile = "$Repo\port_log.txt"
$Utf8 = New-Object System.Text.UTF8Encoding($false)

$env:PSXRECOMP_TOOLCHAIN_DIR = $Tc
$env:PSXRECOMP_LIBCHDR = "$Engine/recompiler/build/libchdr.dll"
$env:ZLIB_ROOT = "$Tc/deps"
$env:CMAKE_PREFIX_PATH = "$Tc/deps"
$env:Path = "$Tc/bin;$env:Path"
$env:CMAKE_BUILD_PARALLEL_LEVEL = "8"

New-Item -ItemType Directory -Force $Ports, $Games | Out-Null

function Get-Slug([string]$name) {
    $clean = $name -replace '\s*\([^)]*\)\s*', ' '
    $clean = $clean.ToLowerInvariant() -replace '[^a-z0-9]+', '-'
    return $clean.Trim('-')
}

function Get-FolderName([string]$baseName) {
    $clean = $baseName -replace '\s*\(Bahasa Indonesia\)\s*$', ''
    $clean = $clean -replace '\s*\(USA\)\s*$', ''
    $clean = $clean -replace '[<>:"/\\|?*]', ''
    return $clean.Trim()
}

function Log([string]$msg) {
    $line = "[$(Get-Date -Format 'HH:mm:ss')] $msg"
    Write-Host $line -ForegroundColor Cyan
    [System.IO.File]::AppendAllText($LogFile, $line + "`r`n", $Utf8)
}

$files = Get-ChildItem -LiteralPath $ChdDir -Filter "*.chd" | Sort-Object Name
if ($Filter) {
    $files = $files | Where-Object { $_.Name -like "*$Filter*" }
}

Log "=== Starting batch port: $($files.Count) CHD file(s) ==="
$ok = 0; $skip = 0; $fail = 0

foreach ($f in $files) {
    $base = [System.IO.Path]::GetFileNameWithoutExtension($f.Name)
    $folderName = Get-FolderName $base
    $slug = Get-Slug $base
    $gDir = Join-Path $Games $folderName
    $port = Join-Path $Ports $slug

    # Skip Game #1 if already built (folder name slightly shortened)
    if ($f.Name -like "Bakusou Kyoudai*" -and (Test-Path "$Games\Bakusou Kyoudai Eternal Wings\bin\ps1run.exe")) {
        Log "SKIP (done): $base"
        $skip++; continue
    }
    if (Test-Path "$gDir\bin\ps1run.exe") {
        Log "SKIP (done): $base"
        $skip++; continue
    }

    Log ">>> PORTING: $base (slug=$slug)"
    try {
        New-Item -ItemType Directory -Force "$port\seeds", "$port\mods\preloaded" | Out-Null

        # 1. Probe CHD
        if (-not (Test-Path "$port\game.toml")) {
            python "$Engine\tools\new_project_layout\probe_disc.py" $f.FullName --write-game-toml "$port\game.toml" --write-seeds "$port\seeds\ghidra_funcs.txt"
            if ($LASTEXITCODE -ne 0) { throw "probe_disc failed ($LASTEXITCODE)" }
            $cfg = [System.IO.File]::ReadAllText("$port\game.toml", [System.Text.Encoding]::UTF8).Replace('out_dir = "generated"', 'out_dir = "build/generated/game"')
            [System.IO.File]::WriteAllText("$port\game.toml", $cfg, $Utf8)
        }

        # 2. Junction + manifests
        if (-not (Test-Path "$port\psxrecomp")) { cmd /c mklink /J "$port\psxrecomp" "$Engine" | Out-Null }
        [System.IO.File]::WriteAllText("$port\title.toml", "[title]`nlauncher = `"external`"`n[build]`n", $Utf8)
        [System.IO.File]::WriteAllText("$port\CMakeLists.txt", "cmake_minimum_required(VERSION 3.20)`nproject(PSXTitle C CXX)`nset(PSXRECOMP_ROOT `"`${CMAKE_CURRENT_SOURCE_DIR}/psxrecomp`" CACHE PATH `"Shared engine`")`ninclude(`"`${PSXRECOMP_ROOT}/cmake/PsxTitle.cmake`")`npsxrecomp_add_title()`n", $Utf8)

        # Extract serial from game.toml + generate diagnostics manifest
        $pyDiag = @"
import sys
from pathlib import Path
sys.path.insert(0, r'$Engine\tools')
from package_title_release import render_template
from title_project import load_title
root = Path(r'$port')
t = load_title(root, 'title.toml')['title']
p = t['executable']
tokens = dict(GAME_NAME=t['name'], ZIP_PREFIX=p, EXE_BASENAME=p, ENV_PREFIX='PSX_'+p.upper().replace('-','_'), VERSION='0.1.0', GAME_ID=t['id'], DIAGNOSTIC_ID=t['diagnostics_id'])
out = root / 'mods/preloaded/packages' / t['diagnostics_id'] / '1.0.0/manifest.toml'
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(render_template(Path(r'$Engine\tools\new_project_layout\templates\diagnostics.toml.in'), tokens), encoding='utf-8', newline='\n')
print(t['id'].upper())
"@
        $serial = (python -c $pyDiag).Trim()
        if ([string]::IsNullOrWhiteSpace($serial)) { $serial = "SLUS-00000" }

        # 3. Generate C code from game executable (skip if already generated)
        $hasGen = (Test-Path "$port\build\generated\game") -and ((Get-ChildItem "$port\build\generated\game" -Filter "*_dispatch.c" -ErrorAction SilentlyContinue).Count -gt 0)
        if (-not $hasGen) {
            python "$Engine\psxrecomp_cli.py" generate --project-root $port --config "$port\game.toml" --disc $f.FullName
            if ($LASTEXITCODE -ne 0) { throw "generate failed ($LASTEXITCODE)" }
        } else {
            Log "  (skipping generate, *_dispatch.c already exists)"
        }

        # 4. Configure & build native EXE (OpenBIOS MIT + Release)
        $buildDir = "$port\build\quick"
        cmake -S $port -B $buildDir -G Ninja `
            "-DPSXRECOMP_ROOT=$Engine" `
            "-DPSX_BUILD_MODE=quick" `
            "-DPSX_TITLE_MANIFEST=title.toml" `
            "-DCMAKE_BUILD_TYPE=Release" `
            "-DCMAKE_C_COMPILER=$Tc/bin/clang.exe" `
            "-DCMAKE_CXX_COMPILER=$Tc/bin/clang++.exe" `
            "-DCMAKE_MAKE_PROGRAM=$Tc/bin/ninja.exe" `
            "-DZLIB_INCLUDE_DIR=$Tc/deps/include" `
            "-DZLIB_LIBRARY=$Tc/deps/lib/libz.a"
        if ($LASTEXITCODE -ne 0) { throw "cmake configure failed ($LASTEXITCODE)" }

        cmake --build $buildDir --parallel 8 --target psx-runtime
        if ($LASTEXITCODE -ne 0) { throw "cmake build failed ($LASTEXITCODE)" }

        # 5. Locate built EXE
        $exe = Get-ChildItem -LiteralPath $buildDir -Filter "*.exe" -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if (-not $exe) { throw "No built .exe found in $buildDir" }

        # 6. Package into Games\<folderName>\
        New-Item -ItemType Directory -Force "$gDir\bin\bios", "$gDir\game", "$gDir\saves" | Out-Null
        Copy-Item -Force $exe.FullName "$gDir\bin\ps1run.exe"
        Copy-Item -Force "$Engine\recompiler\build\libchdr.dll" "$gDir\bin\libchdr.dll"
        Copy-Item -Force "$Engine\bios\openbios.bin" "$gDir\bin\bios\openbios.bin"
        Copy-Item -Force "$Tpl\creator_logo.png" "$gDir\game\creator_logo.png"
        Copy-Item -Force "$Tpl\creator_logo.png" "$gDir\creator_logo.png"

        $launcherName = "$folderName Launcher.exe"
        $manifestObj = @{
            title = $folderName
            serial = $serial
            runner = "bin\ps1run.exe"
            launcher = $launcherName
            gameDir = "game"
            memcardDir = "saves"
            defaultDisc = $f.FullName
            biosMode = "OpenBIOS"
            defaultWidescreen = $false
            defaultFullscreen = $false
            defaultScale = 2
            defaultPgxp = $false
            defaultFastCd = $false
            defaultFilter = "Sharp"
            defaultBackend = "Auto"
            defaultController = "DualShock"
        } | ConvertTo-Json -Compress
        [System.IO.File]::WriteAllText("$gDir\game.json", $manifestObj, $Utf8)

        & $Csc /nologo /codepage:65001 /target:winexe /optimize+ "/win32icon:$Tools\creator_logo.ico" `
            /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
            /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
            "/out:$gDir\$launcherName" "$Tpl\GameLauncher.cs"
        if ($LASTEXITCODE -ne 0) { throw "Launcher compile failed" }

        # Clean up large extracted .bin tracks inside port\disc to save disk space
        if (Test-Path "$port\disc") {
            Get-ChildItem -LiteralPath "$port\disc" -Filter "*.bin" -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
        }

        Log "OK: $folderName ($serial) -> $([math]::Round($exe.Length/1MB, 2)) MB"
        $ok++
    } catch {
        Log "FAIL: $base -> $($_.Exception.Message)"
        $fail++
    }
}

Log "=== BATCH DONE: OK=$ok  SKIP=$skip  FAIL=$fail ==="
