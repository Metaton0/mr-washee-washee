#!/usr/bin/env bash
# Mr Washee Washee: tek seferlik Git kurulumu (macOS / Linux / Git Bash)
# Repo kökünde çalıştır:  bash tools/git-setup.sh
set -euo pipefail

git lfs install
git config core.autocrlf false
git config pull.rebase true

tool=""
for root in "/c/Program Files/Unity/Hub/Editor" "/Applications/Unity/Hub/Editor" "$HOME/Unity/Hub/Editor"; do
  if [ -d "$root" ]; then
    tool=$(find "$root" -iname "UnityYAMLMerge*" -type f 2>/dev/null | sort -r | head -n 1 || true)
    [ -n "$tool" ] && break
  fi
done
if [ -z "$tool" ]; then
  echo "UnityYAMLMerge bulunamadı. Önce Unity 6 LTS'i Unity Hub ile kur." >&2
  exit 1
fi

git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'$tool' merge -h -p --force %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
echo "Tamam. Smart Merge: $tool"
