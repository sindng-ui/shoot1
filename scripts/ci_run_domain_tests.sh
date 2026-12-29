#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT"
STRICT_HYGIENE="${STRICT_HYGIENE:-0}"

echo "=== [Fast-Track CI] 1/2 Static Architecture & Hygiene Guardrails ==="

# 1. File line-count guardrail: EVERY .cs file under Assets/ must be <= 500 lines
OVER_LIMIT=0
while IFS= read -r -d '' file; do
  lines=$(wc -l < "$file")
  if [ "$lines" -gt 500 ]; then
    echo "[FAIL] File exceeds 500 lines ($lines): $file"
    OVER_LIMIT=$((OVER_LIMIT + 1))
  fi
done < <(find Assets -name "*.cs" -print0)
if [ "$OVER_LIMIT" -gt 0 ]; then
  echo "[FAIL] $OVER_LIMIT C# file(s) exceeded 500-line limit."
  exit 1
fi
echo "[PASS] All C# files are <= 500 lines."

# 2. View combat leak guardrail (excluding DevCheatButtonHelper.cs)
LEAKS=$(grep -rnE "CombatHitResolver\.ResolveHit|\.TakeDamage\(|\.ApplyBurn\(|\.ApplyChill\(|\.ApplyFreeze\(|\.ApplyShock\(" Assets/src/HappyShoot.View --include="*.cs" | grep -v "DevCheatButtonHelper.cs" || true)
if [ -n "$LEAKS" ]; then
  echo "[FAIL] View layer combat mutation leak(s) detected:"
  echo "$LEAKS"
  exit 1
fi
echo "[PASS] 0 View combat/status leaks."

# 3. Zero-Blur UI guardrail
BLURS=$(grep -rnE "GaussianBlur|BackdropBlur|TranslucentImage|UIBlur|UniversalBlur" Assets/src/HappyShoot.View/UI --include="*.cs" || true)
if [ -n "$BLURS" ]; then
  echo "[FAIL] Prohibited UI Blur usage detected:"
  echo "$BLURS"
  exit 1
fi
echo "[PASS] 0 UI Blur components."

# 4. Empty / 1-line stub .cs file guardrail under Assets/src/ (Always FAIL since Stage 1)
EMPTY_STUBS=()
while IFS= read -r -d '' file; do
  rel="${file#./}"
  total_lines=$(wc -l < "$file" | tr -d ' ')
  non_empty=$(grep -cve '^[[:space:]]*$' "$file" || true)
  has_type=$(grep -cE '\b(class|struct|enum|interface|record)\b' "$file" || true)
  if [ "$non_empty" -le 1 ] || { [ "$total_lines" -le 2 ] && [ "$has_type" -eq 0 ]; }; then
    EMPTY_STUBS+=("$rel")
  fi
done < <(find Assets/src -name "*.cs" -print0)

if [ "${#EMPTY_STUBS[@]}" -gt 0 ]; then
  echo "[FAIL] Empty/1-line stub .cs file(s) detected:"
  printf '  %s\n' "${EMPTY_STUBS[@]}"
  exit 1
fi
echo "[PASS] 0 empty stub .cs files."

# 5. Duplicate Assets/Config/skill_configs.json SSOT guardrail (Always FAIL since Stage 1)
if [ -f "Assets/Config/skill_configs.json" ]; then
  echo "[FAIL] Duplicate config detected: Assets/Config/skill_configs.json (SSOT is Assets/Resources/Config/skill_configs.json)."
  exit 1
fi
echo "[PASS] 0 duplicate skill_configs.json files (SSOT clean)."

# 6. Standardized Resources/ path guardrail (Always FAIL since Stage 2)
LEGACY_RES_FAIL=0
for legacy_dir in "Assets/Resources/Resources" "Assets/Resources/Vfx/Phase11B" "Assets/Resources/Monsters/DarkNight"; do
  if [ -d "$legacy_dir" ]; then
    echo "[FAIL] Legacy non-standard resource folder exists: $legacy_dir"
    LEGACY_RES_FAIL=1
  fi
done
if find Assets/Resources -maxdepth 1 -type d -name "skills" | grep -q .; then
  echo "[FAIL] Legacy lowercase resource folder exists: Assets/Resources/skills (use Assets/Resources/Skills)"
  LEGACY_RES_FAIL=1
fi
LEGACY_REFS=$(grep -rnE 'Resources/Resources|"Resources/|Vfx/Phase11B|Monsters/DarkNight|"skills/|Resources/skills' Assets/src Assets/Editor --include="*.cs" || true)
if [ -n "$LEGACY_REFS" ]; then
  echo "[FAIL] Legacy Resources/ path literal(s) detected in code:"
  echo "$LEGACY_REFS"
  LEGACY_RES_FAIL=1
fi
if [ "$LEGACY_RES_FAIL" -ne 0 ]; then
  exit 1
fi
echo "[PASS] 0 legacy non-standard Resources/ paths (Drops/Skills/Vfx/Battle/DarkKnight clean)."

# 7. Stage 5 legacy 11 individual skill manager deletion guardrail
LEGACY_MANAGERS=(
  "FireballSkillManagerView.cs"
  "MeteorStrikeManagerView.cs"
  "BlizzardManagerView.cs"
  "GlacialCataclysmManagerView.cs"
  "ArrowRainManagerView.cs"
  "WindGlaiveManagerView.cs"
  "BloodEaterManagerView.cs"
  "GroundStompManagerView.cs"
  "WhirlwindManagerView.cs"
  "MagicSkillManagerView.cs"
  "StormBowManagerView.cs"
)
LEGACY_MGR_FAIL=0
for mgr in "${LEGACY_MANAGERS[@]}"; do
  found_mgr=$(find Assets/src/HappyShoot.View -name "$mgr" -print)
  if [ -n "$found_mgr" ]; then
    echo "[FAIL] Legacy individual skill manager re-introduced: $found_mgr"
    LEGACY_MGR_FAIL=1
  fi
done
if [ "$LEGACY_MGR_FAIL" -ne 0 ]; then
  exit 1
fi
echo "[PASS] 0 legacy individual skill manager Views (Stage 5 4-archetype VFX pipeline intact)."

# 8. APP_MAP 2-Depth integrity guardrail (hub <= 120L/12KB, sub-maps <= 150L/30KB, 0 file:///, orphans, backlinks)
APP_MAP_FAIL=0
if [ ! -f "APP_MAP.md" ]; then
  echo "[FAIL] APP_MAP.md not found at repo root."
  exit 1
fi
hub_lines=$(wc -l < "APP_MAP.md" | tr -d ' ')
hub_bytes=$(wc -c < "APP_MAP.md" | tr -d ' ')
if [ "$hub_lines" -gt 120 ] || [ "$hub_bytes" -gt 12288 ]; then
  echo "[FAIL] APP_MAP.md exceeded hub budget (lines=${hub_lines}/120, bytes=${hub_bytes}/12288)."
  APP_MAP_FAIL=1
fi
if grep -q 'file:///' "APP_MAP.md"; then
  echo "[FAIL] Hardcoded file:/// link found in APP_MAP.md."
  APP_MAP_FAIL=1
fi
for sub in docs/app_map/*.md; do
  [ -f "$sub" ] || continue
  sub_base=$(basename "$sub")
  sub_lines=$(wc -l < "$sub" | tr -d ' ')
  sub_bytes=$(wc -c < "$sub" | tr -d ' ')
  if [ "$sub_lines" -gt 150 ] || [ "$sub_bytes" -gt 30720 ]; then
    echo "[FAIL] ${sub} exceeded sub-map budget (lines=${sub_lines}/150, bytes=${sub_bytes}/30720)."
    APP_MAP_FAIL=1
  fi
  if grep -q 'file:///' "$sub"; then
    echo "[FAIL] Hardcoded file:/// link found in ${sub}."
    APP_MAP_FAIL=1
  fi
  if ! grep -q "docs/app_map/${sub_base}" "APP_MAP.md"; then
    echo "[FAIL] Orphan sub-map not linked from APP_MAP.md: ${sub}"
    APP_MAP_FAIL=1
  fi
  if ! grep -q '\.\./\.\./APP_MAP\.md' "$sub"; then
    echo "[FAIL] Missing ../../APP_MAP.md backlink in ${sub}"
    APP_MAP_FAIL=1
  fi
done
if [ "$APP_MAP_FAIL" -ne 0 ]; then
  exit 1
fi
echo "[PASS] APP_MAP 2-Depth integrity verified (hub=${hub_lines}L/${hub_bytes}B, all sub-maps <= 150L/30KB, relative links & backlinks intact)."

echo "=== [Fast-Track CI] 2/2 Pure C# Domain NUnit Test Suite ==="

TMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TMP_DIR"' EXIT

cat > "$TMP_DIR/HappyShoot.Domain.Tests.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <IsPackable>false</IsPackable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>CS0168;CS0219;CS0414;CS0649</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="NUnit" Version="3.14.0" />
    <PackageReference Include="NUnit3TestAdapter" Version="4.6.0" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="$REPO_ROOT/Assets/src/HappyShoot.Domain/**/*.cs" />
    <Compile Include="$REPO_ROOT/Assets/tests/HappyShoot.Domain.Tests/**/*.cs" />
  </ItemGroup>
</Project>
EOF

dotnet test "$TMP_DIR/HappyShoot.Domain.Tests.csproj" --verbosity normal
echo "=== [Fast-Track CI] ALL CHECKS PASSED ==="
