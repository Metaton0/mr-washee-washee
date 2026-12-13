# Mr Washee Washee: tek seferlik Git kurulumu (Windows, PowerShell)
# Repo kökünde çalıştır:  powershell -ExecutionPolicy Bypass -File tools/git-setup.ps1
$ErrorActionPreference = "Stop"

git lfs install
git config core.autocrlf false
git config pull.rebase true

# UnityYAMLMerge'i Unity Hub'ın kurduğu editörlerde ara (en yeni sürüm seçilir)
$roots = @("$env:ProgramFiles\Unity\Hub\Editor", "$env:ProgramFiles\Unity")
$tool = $null
foreach ($r in $roots) {
  if (Test-Path $r) {
    $tool = Get-ChildItem -Path $r -Recurse -Filter "UnityYAMLMerge.exe" -ErrorAction SilentlyContinue |
      Sort-Object FullName -Descending | Select-Object -First 1
    if ($tool) { break }
  }
}
if (-not $tool) { Write-Error "UnityYAMLMerge.exe bulunamadı. Önce Unity 6 LTS'i Unity Hub ile kur." }

$path = $tool.FullName -replace '\\', '/'
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'$path' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
Write-Host "Tamam. Smart Merge: $path"
