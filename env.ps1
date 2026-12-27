# Portable toolchain environment for PS1 Native PC (reuses PS2 portable tools)
# Dot-source in PowerShell: . .\env.ps1
$portable = "D:\2. Kerjaan AI\PS 2 NATIVE\ps2-native-recomp\tools\portable"
if (-not (Test-Path $portable)) {
    Write-Error "Portable toolchain tidak ditemukan di: $portable"
    return
}
$env:Path = (@(
    "$portable\llvm-mingw\bin",
    "$portable\cmake\bin",
    "$portable\ninja",
    "$portable\python",
    "$portable\mingit\cmd",
    "$portable\mingit\usr\bin",
    "$portable\busybox",
    $env:Path
) -join ';')
Write-Host "PS1 Native toolchain ready (cmake, ninja, clang/llvm-mingw, python, mingit)." -ForegroundColor Cyan
