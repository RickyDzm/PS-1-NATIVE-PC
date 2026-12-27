# Portable toolchain environment for PS1 Native PC
# Dot-source in PowerShell: . .\env.ps1
$official = "C:\Users\Ricky Saputra\.local\share\retcomm\toolchains\cmake-clang-v1\1.0.14"
$ps2Portable = "D:\2. Kerjaan AI\PS 2 NATIVE\ps2-native-recomp\tools\portable"

$parts = @()
if (Test-Path "$official\bin") {
    $env:PSXRECOMP_TOOLCHAIN_DIR = $official
    $parts += "$official\bin"
}
if (Test-Path $ps2Portable) {
    $parts += @(
        "$ps2Portable\mingit\cmd",
        "$ps2Portable\mingit\usr\bin",
        "$ps2Portable\busybox"
    )
}
$parts += $env:Path
$env:Path = ($parts -join ';')
Write-Host "PS1 Native toolchain ready (cmake-clang-v1 + mingit)." -ForegroundColor Cyan
