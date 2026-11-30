# Stardew Alchemy play tests with THIS checkout's code (not the published build).
#   powershell -ExecutionPolicy Bypass -File deploy\selftest.ps1                 every alchemy:* scenario
#   powershell -ExecutionPolicy Bypass -File deploy\selftest.ps1 -Only alchemy:story-intro
# Builds Stardew Alchemy and Stardew Mod Master (from the sibling stardewmodmaster folder) into a separate Mods
# folder (%LOCALAPPDATA%\StardewAlchemy\selftest\Mods; your own Mods folder isn't touched), starts Stardew with
# Mod Master's play-tester, loads your latest save WITHOUT saving, runs the scenarios and closes the game.
# Exit code 0 = passed, 1 = something failed, 2 = couldn't run, 3 = the game is already open.
param(
  [string]$Only = "alchemy:*",
  [int]$TimeoutMinutes = 8,
  [string]$Save = "",
  [switch]$Slow,
  [string]$ModMaster = (Join-Path $PSScriptRoot "..\..\stardewmodmaster")
)
$ErrorActionPreference = "Continue"
$repo = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$work = Join-Path $env:LOCALAPPDATA "StardewAlchemy\selftest"
$mods = Join-Path $work "Mods"
$zips = Join-Path $work "zip"
$report = Join-Path $work "report.txt"
New-Item -ItemType Directory -Force -Path $work | Out-Null

function Done([int]$code, [string]$text) {
  if ($code -eq 0) { Write-Host $text -ForegroundColor Green } else { Write-Host $text -ForegroundColor Red }
  exit $code
}

$targets = Join-Path $env:USERPROFILE "stardewvalley.targets"
$m = if (Test-Path $targets) { [regex]::Match((Get-Content $targets -Raw), '<GamePath>([^<]+)</GamePath>') } else { $null }
if (-not $m -or -not $m.Success) { Done 2 "Game path not found in $targets." }
$GamePath = $m.Groups[1].Value.Trim()
$smapi = Join-Path $GamePath "StardewModdingAPI.exe"
if (-not (Test-Path $smapi)) { Done 2 "SMAPI not found at $smapi." }
if (Get-Process -Name "StardewModdingAPI", "Stardew Valley" -ErrorAction SilentlyContinue) { Done 3 "Stardew Valley is already running. Close it and run again." }
if (-not (Test-Path (Join-Path $ModMaster "src\StardewModMaster\StardewModMaster.csproj"))) { Done 2 "Stardew Mod Master not found at $ModMaster (pass -ModMaster)." }

if (Test-Path $zips) { Remove-Item $zips -Recurse -Force }
foreach ($p in @((Join-Path $ModMaster "src\StardewModMaster\StardewModMaster.csproj"), (Join-Path $repo "src\StardewAlchemy\StardewAlchemy.csproj"))) {
  Write-Host "Building $p ..."
  $log = Join-Path $work "build.log"
  & dotnet build $p -c Release "-p:EnableModDeploy=false" "-p:ModZipPath=$zips" "-p:GamePath=$GamePath" *> $log
  if ($LASTEXITCODE -ne 0) { Get-Content $log -Tail 30; Done 2 "Build failed; log: $log" }
}
if (Test-Path $mods) { Remove-Item $mods -Recurse -Force }
New-Item -ItemType Directory -Force -Path $mods | Out-Null
$expect = @()
foreach ($z in (Get-ChildItem $zips -Filter *.zip)) { Expand-Archive -Path $z.FullName -DestinationPath $mods -Force }
foreach ($mf in (Get-ChildItem $mods -Recurse -Filter manifest.json)) { $expect += ((Get-Content $mf.FullName -Raw) | ConvertFrom-Json).UniqueID }

Remove-Item $report -ErrorAction SilentlyContinue
$env:SMM_SELFTEST = "1"
$env:SMM_SELFTEST_REPORT = $report
$env:SMM_SELFTEST_EXPECT = ($expect -join ",")
$env:SMM_SELFTEST_SAVE = $Save
$env:SMM_SELFTEST_ONLY = $Only
$env:SMM_SELFTEST_ARGS = ""
$env:SMM_SELFTEST_SHOTS = Join-Path $work "shots"
$env:SMM_SELFTEST_HOLD = ""
$env:SMM_SELFTEST_SLOW = $(if ($Slow) { "1" } else { "" })
$env:SMM_SELFTEST_ONLINE = ""
Write-Host "Starting Stardew Valley for the play test (never saved); please don't touch it ..."
$started = Get-Date
$proc = Start-Process -FilePath $smapi -ArgumentList @("--mods-path", "`"$mods`"") -WorkingDirectory $GamePath -PassThru
if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
  Write-Host "Timed out after $TimeoutMinutes minutes; closing the game."
  Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
  Get-Process -Name "Stardew Valley" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
}
$smapiLog = Join-Path $env:APPDATA "StardewValley\ErrorLogs\SMAPI-latest.txt"
if (Test-Path $smapiLog) { Copy-Item $smapiLog (Join-Path $work "SMAPI-latest.txt") -Force }

if (-not ((Test-Path $report) -and ((Get-Item $report).LastWriteTime -ge $started))) { Done 2 "No report: the game closed or timed out first. See $work\SMAPI-latest.txt" }
$text = Get-Content $report -Raw
Write-Host $text
$errors = Select-String -Path (Join-Path $work "SMAPI-latest.txt") -Pattern '\sERROR\s' -ErrorAction SilentlyContinue | Select-Object -First 15
if ($errors) { Write-Host "SMAPI logged errors:" -ForegroundColor Yellow; $errors | ForEach-Object { Write-Host "  $($_.Line)" } }
$line = ($text -split "`n" | Where-Object { $_ -like "SMM-SELFTEST RESULT:*" } | Select-Object -First 1)
if ($line -like "*RESULT: PASS*" -or $line -like "*RESULT: SKIP*") { Done 0 $line.Trim() } else { Done 1 "$line" }
