#!/usr/bin/env bash
set -e

DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
CSC="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\DotNetSdkRoslyn\\csc.dll"
NETSTANDARD="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\NetStandard\\ref\\2.1.0\\netstandard.dll"
OUTPUT_DIR="K:\\unityprojects\\shoot1\\shoot1\\scratch\\TestHost\\bin\\Debug\\net8.0"
UNITY_ENG="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.dll"
UNITY_CORE="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.CoreModule.dll"
UNITY_UI_MOD="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.UIModule.dll"
UNITY_UI="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Resources\\PackageManager\\ProjectTemplates\\libcache\\com.unity.template.2d-cross-platform-2d-6.1.6\\ScriptAssemblies\\UnityEngine.UI.dll"
UNITY_IMG="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.ImageConversionModule.dll"
UNITY_AUDIO="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.AudioModule.dll"
UNITY_PHYSICS2D="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.Physics2DModule.dll"
UNITY_TEXT="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.TextRenderingModule.dll"
UNITY_ANIM="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.AnimationModule.dll"
UNITY_INPUT="K:\\unityprojects\\shoot1\\shoot1\\Library\\ScriptAssemblies\\Unity.InputSystem.dll"
UNITY_INPUT_LEGACY="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.InputLegacyModule.dll"
UNITY_JSON="S:\\Unity\\hub\\6000.3.22f1\\Editor\\Data\\Managed\\UnityEngine\\UnityEngine.JSONSerializeModule.dll"

cd /mnt/k/unityprojects/shoot1/shoot1

echo "Finding all View sources..."
SOURCES_VIEW=$(find Assets/src/HappyShoot.View -name "*.cs" | sed 's|/|\\|g' | tr '\n' ' ')

echo "Compiling HappyShoot.View.dll..."
"$DOTNET" "$CSC" -target:library -langversion:latest -out:"${OUTPUT_DIR}\\HappyShoot.View.dll" \
  -r:"${NETSTANDARD}" \
  -r:"${OUTPUT_DIR}\\UnityEngine.CoreModule.dll" \
  -r:"${OUTPUT_DIR}\\HappyShoot.Domain.dll" \
  -r:"${UNITY_ENG}" \
  -r:"${UNITY_CORE}" \
  -r:"${UNITY_UI_MOD}" \
  -r:"${UNITY_UI}" \
  -r:"${UNITY_IMG}" \
  -r:"${UNITY_AUDIO}" \
  -r:"${UNITY_PHYSICS2D}" \
  -r:"${UNITY_TEXT}" \
  -r:"${UNITY_ANIM}" \
  -r:"${UNITY_INPUT}" \
  -r:"${UNITY_INPUT_LEGACY}" \
  -r:"${UNITY_JSON}" \
  $SOURCES_VIEW

echo "SUCCESS: HappyShoot.View compiled with 0 errors!"
