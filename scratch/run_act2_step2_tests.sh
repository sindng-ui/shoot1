#!/usr/bin/env bash
set -e

DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
CSC="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\DotNetSdkRoslyn\\csc.dll"
NETSTANDARD="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\NetStandard\\ref\\2.1.0\\netstandard.dll"
MSCORLIB="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\MonoBleedingEdge\\lib\\mono\\4.5\\mscorlib.dll"
OUTPUT_DIR="K:\\unityprojects\\shoot1\\shoot1\\scratch\\TestHost\\bin\\Debug\\net8.0"

echo "[1/3] Compiling HappyShoot.Domain.dll..."
find /mnt/k/unityprojects/shoot1/shoot1/Assets/src/HappyShoot.Domain -name "*.cs" | sed 's|/mnt/k/|K:\\|g' | sed 's|/|\\|g' > /tmp/domain_sources.rsp

"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  $(cat /tmp/domain_sources.rsp | tr '\n' ' ')

echo "[2/3] Compiling HappyShoot.Domain.Tests.dll..."
find /mnt/k/unityprojects/shoot1/shoot1/Assets/tests/HappyShoot.Domain.Tests -name "*.cs" | sed 's|/mnt/k/|K:\\|g' | sed 's|/|\\|g' > /tmp/test_sources.rsp

"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.Domain.Tests.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${MSCORLIB}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  -r:"${OUTPUT_DIR}\\nunit.framework.dll" \
  -r:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  $(cat /tmp/test_sources.rsp | tr '\n' ' ')

echo "[3/3] Running Unit Test Suite via TestHost..."
"$DOTNET" "${OUTPUT_DIR}\\TestHost.dll"
