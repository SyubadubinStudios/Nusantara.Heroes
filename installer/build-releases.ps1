param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjPath = Join-Path $RepoRoot "src\NusantaraHeroes.Desktop\NusantaraHeroes.Desktop.csproj"
$DistPublish = Join-Path $RepoRoot "dist\publish"
$DistStage = Join-Path $RepoRoot "dist\stage"
$DistRelease = Join-Path $RepoRoot "dist\release"

Remove-Item -Recurse -Force (Join-Path $RepoRoot "dist") -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $DistPublish, $DistStage, $DistRelease | Out-Null

$rids = @("win-x64", "linux-x64", "osx-arm64", "osx-x64")
foreach ($rid in $rids) {
    Write-Host "==> Publishing self-contained $rid..." -ForegroundColor Cyan
    $outDir = Join-Path $DistPublish $rid
    dotnet publish $ProjPath -c Release -r $rid --self-contained true `
        -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false `
        -p:Version=$Version -o $outDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $rid" }
}

# 1. Windows Portable ZIP
Write-Host "==> Packaging Windows Portable ZIP..." -ForegroundColor Cyan
$winZip = Join-Path $DistRelease "NusantaraHeroes-v$Version-win-x64-portable.zip"
Compress-Archive -Path (Join-Path $DistPublish "win-x64\*") -DestinationPath $winZip -CompressionLevel Optimal -Force

# 2. Windows Native Inno Setup Installer (.exe)
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    Write-Host "==> Compiling Windows Setup.exe with Inno Setup ($iscc)..." -ForegroundColor Cyan
    & $iscc "/DMyAppVersion=$Version" (Join-Path $PSScriptRoot "NusantaraHeroes.iss")
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed" }
} else {
    Write-Warning "Inno Setup (ISCC.exe) not found; skipping Setup.exe."
}

# 3. Linux x64 Installer Bundle (.tar.gz with install.sh & .desktop entry)
Write-Host "==> Packaging Linux x64 Installer (.tar.gz)..." -ForegroundColor Cyan
$linStage = Join-Path $DistStage "nusantara-heroes-v$Version-linux-x64"
New-Item -ItemType Directory -Force -Path (Join-Path $linStage "app") | Out-Null
Copy-Item -Recurse -Force (Join-Path $DistPublish "linux-x64\*") (Join-Path $linStage "app")
$linScript = (Get-Content -Raw (Join-Path $PSScriptRoot "linux\install.sh")) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText((Join-Path $linStage "install.sh"), $linScript, (New-Object System.Text.UTF8Encoding($false)))
Copy-Item (Join-Path $RepoRoot "LICENSE") $linStage
$linTar = Join-Path $DistRelease "NusantaraHeroes-v$Version-linux-x64-installer.tar.gz"
tar -czf $linTar -C $DistStage "nusantara-heroes-v$Version-linux-x64"

# 4. macOS Apple Silicon (osx-arm64) & Intel (osx-x64) .app Bundles (.tar.gz + install-macos.sh)
foreach ($macRid in @("osx-arm64", "osx-x64")) {
    Write-Host "==> Packaging macOS ($macRid) .app Installer (.tar.gz)..." -ForegroundColor Cyan
    $macFolder = "nusantara-heroes-v$Version-$macRid"
    $macStage = Join-Path $DistStage $macFolder
    $appContents = Join-Path $macStage "Nusantara Heroes.app\Contents"
    $appMacOs = Join-Path $appContents "MacOS"
    New-Item -ItemType Directory -Force -Path $appMacOs | Out-Null
    Copy-Item -Recurse -Force (Join-Path $DistPublish "$macRid\*") $appMacOs
    Copy-Item (Join-Path $PSScriptRoot "macos\Info.plist") (Join-Path $appContents "Info.plist")
    $macScript = (Get-Content -Raw (Join-Path $PSScriptRoot "macos\install-macos.sh")) -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText((Join-Path $macStage "install-macos.sh"), $macScript, (New-Object System.Text.UTF8Encoding($false)))
    Copy-Item (Join-Path $RepoRoot "LICENSE") $macStage
    $macTar = Join-Path $DistRelease "NusantaraHeroes-v$Version-$macRid-installer.tar.gz"
    tar -czf $macTar -C $DistStage $macFolder
}

# 5. SHA256 Checksums
Write-Host "==> Computing SHA256SUMS.txt..." -ForegroundColor Cyan
$checksumLines = Get-ChildItem $DistRelease -File | Sort-Object Name | ForEach-Object {
    $hash = (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($_.Name)"
}
[System.IO.File]::WriteAllLines((Join-Path $DistRelease "SHA256SUMS.txt"), $checksumLines, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "==> Release Artifacts Ready:" -ForegroundColor Green
Get-ChildItem $DistRelease | Select-Object Name, @{N='MB';E={[math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize
