#!/usr/bin/env bash
set -e

DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
CSC="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\DotNetSdkRoslyn\\csc.dll"
NETSTANDARD="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\NetStandard\\ref\\2.1.0\\netstandard.dll"
OUTPUT_DIR="K:\\unityprojects\\shoot1\\shoot1\\scratch\\TestHost\\bin\\Debug\\net8.0"
NUNIT="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Resources\\PackageManager\\BuiltInPackages\\com.unity.ext.nunit\\net40\\unity-custom\\nunit.framework.dll"

cd /mnt/k/unityprojects/shoot1/shoot1

echo "[1/2] Compiling HappyShoot.Domain.dll..."
SOURCES_DOMAIN=$(find Assets/src/HappyShoot.Domain -name "*.cs" | sed 's|/|\\|g' | tr '\n' ' ')
"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  $SOURCES_DOMAIN

echo "[2/2] Compiling HappyShoot.Domain.Tests.dll..."
SOURCES_TESTS=$(find Assets/tests/HappyShoot.Domain.Tests -name "*.cs" | sed 's|/|\\|g' | tr '\n' ' ')
"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.Domain.Tests.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  -r:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  -r:"${NUNIT}" \
  $SOURCES_TESTS

echo "SUCCESS: Both HappyShoot.Domain and HappyShoot.Domain.Tests compiled with 0 errors!"
