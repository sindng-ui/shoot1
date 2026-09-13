#!/usr/bin/env bash
set -e

DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
CSC="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\DotNetSdkRoslyn\\csc.dll"
NETSTANDARD="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\NetStandard\\ref\\2.1.0\\netstandard.dll"
OUTPUT_DIR="K:\\unityprojects\\shoot1\\shoot1\\scratch\\TestHost\\bin\\Debug\\net8.0"

echo "[1/3] Gathering domain sources and compiling HappyShoot.Domain.dll..."
cd /mnt/k/unityprojects/shoot1/shoot1
SOURCES=$(find Assets/src/HappyShoot.Domain -name "*.cs" | sed 's|/|\\|g' | tr '\n' ' ')

"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  $SOURCES

echo "[2/3] Compiling DirectAct2TestRunner.exe..."
"$DOTNET" "$CSC" -target:exe -langversion:latest -out:"${OUTPUT_DIR}\\DirectTestRunner.exe" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  -r:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  "scratch\\DirectAct2TestRunner.cs"

echo "[3/3] Running DirectAct2TestRunner..."
"$DOTNET" "${OUTPUT_DIR}\\DirectTestRunner.exe"
