param(
  [string]$Configuration = "Release",
  [string]$Phase = "Beta",
  [string]$Runtime = "win-x64"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) { $python = Get-Command python3 -ErrorAction SilentlyContinue }
if (-not $python) { throw "Python nie jest dostępny; potrzebny do tools/allocate_build_id.py (Build ID)." }
$buildId = & $python.Source (Join-Path $PSScriptRoot "allocate_build_id.py") --phase $Phase
if ($LASTEXITCODE -ne 0) { throw "Nie udało się zaalokować Build ID." }
$buildId = $buildId.Trim()
$artifact = Join-Path (Join-Path $root "artifacts") "PromptLama-$Phase-$buildId"
if (Test-Path -LiteralPath $artifact) { throw "Folder artefaktu już istnieje: $artifact" }
New-Item -ItemType Directory -Path (Split-Path -Parent $artifact) -Force | Out-Null
Write-Host "PromptLama $Phase Build $buildId -> $artifact"
Push-Location $root
try {
  if ($Phase -eq "RC") {
    $fdDir = Join-Path $artifact "windows-x64-fd"
    $scDir = Join-Path $artifact "windows-x64-sc"
    New-Item -ItemType Directory -Path $artifact -Force | Out-Null
    dotnet publish "src/PromptLama/PromptLama.csproj" -c $Configuration -r $Runtime --self-contained false -p:BuildId=$buildId -p:BuildPhase=$Phase -o $fdDir
    $ok = $LASTEXITCODE -eq 0
    if ($ok) {
      dotnet publish "src/PromptLama/PromptLama.csproj" -c $Configuration -r $Runtime --self-contained true -p:BuildId=$buildId -p:BuildPhase=$Phase -o $scDir
      $ok = $LASTEXITCODE -eq 0
    }
  } else {
    dotnet publish "src/PromptLama/PromptLama.csproj" -c $Configuration -r $Runtime --self-contained false -p:BuildId=$buildId -p:BuildPhase=$Phase -o $artifact
    $ok = $LASTEXITCODE -eq 0
  }
  if (-not $ok -and (Test-Path -LiteralPath $artifact)) { Remove-Item -LiteralPath $artifact -Recurse -Force }
  Add-Content (Join-Path $root "builds.log") ("{0} {1} {2} {3} {4}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $buildId, $Phase, $Configuration, $(if ($ok) { "PASS" } else { "FAIL" }))
  if (-not $ok) { exit 1 }
  Write-Host "Artifact ready: $artifact"
} finally { Pop-Location }
