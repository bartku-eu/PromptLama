param(
  [string]$Configuration = "Release",
  [string]$Phase = "Beta",
  [string]$Runtime = "win-x64",
  [switch]$Publish
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) { $python = Get-Command python3 -ErrorAction SilentlyContinue }
if (-not $python) { throw "Python nie jest dostępny; potrzebny do tools/allocate_build_id.py (Build ID)." }
$buildId = & $python.Source (Join-Path $PSScriptRoot "allocate_build_id.py") --phase $Phase
if ($LASTEXITCODE -ne 0) { throw "Nie udało się zaalokować Build ID." }
$buildId = $buildId.Trim()
Write-Host "PromptLama $Phase Build $buildId"
Push-Location $root
try {
  if ($Publish) {
    $out = Join-Path $root "Releases\PromptLama-$Phase-$buildId"
    dotnet publish "src/PromptLama/PromptLama.csproj" -c $Configuration -r $Runtime --self-contained false -p:BuildId=$buildId -p:BuildPhase=$Phase -o $out
    $ok = $LASTEXITCODE -eq 0
  } else {
    dotnet build "PromptLama.sln" -c $Configuration -p:BuildId=$buildId -p:BuildPhase=$Phase
    $ok = $LASTEXITCODE -eq 0
  }
  Add-Content (Join-Path $root "builds.log") ("{0} {1} {2} {3} {4}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $buildId, $Phase, $Configuration, $(if ($ok) { "PASS" } else { "FAIL" }))
  if (-not $ok) { exit 1 }
} finally { Pop-Location }
