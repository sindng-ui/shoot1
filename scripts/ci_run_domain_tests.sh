#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT"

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
