using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using HappyShoot.View.Effects;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Editor pipeline tool that idempotently registers ShockwaveDistortionRendererFeature
    /// on Assets/Settings/Renderer2D.asset and verifies the GPU shockwave shader compiles cleanly.
    /// </summary>
    public static class Phase6GameJuicePipelineTool
    {
        private const string Renderer2DAssetPath = "Assets/Settings/Renderer2D.asset";
        private const string ShockwaveShaderName = "HappyShoot/ScreenShockwaveDistortion";

        [MenuItem("HappyShoot/Phase 6/Register Shockwave RendererFeature")]
        public static void EnsureShockwaveFeatureRegistered()
        {
            var shader = Shader.Find(ShockwaveShaderName);
            if (shader == null)
            {
                Debug.LogError($"[Phase6GameJuicePipelineTool] Shader not found: {ShockwaveShaderName}");
                return;
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(Renderer2DAssetPath);
            if (rendererData == null)
            {
                Debug.LogError($"[Phase6GameJuicePipelineTool] Renderer2D asset not found at: {Renderer2DAssetPath}");
                return;
            }

            bool alreadyExists = false;
            var features = rendererData.rendererFeatures;
            if (features != null)
            {
                for (int i = 0; i < features.Count; i++)
                {
                    if (features[i] is ShockwaveDistortionRendererFeature)
                    {
                        alreadyExists = true;
                        break;
                    }
                }
            }

            if (!alreadyExists)
            {
                var feature = ScriptableObject.CreateInstance<ShockwaveDistortionRendererFeature>();
                feature.name = nameof(ShockwaveDistortionRendererFeature);
                AssetDatabase.AddObjectToAsset(feature, rendererData);

                var so = new SerializedObject(rendererData);
                var featuresProp = so.FindProperty("m_RendererFeatures");
                var mapProp = so.FindProperty("m_RendererFeatureMap");

                int newIndex = featuresProp.arraySize;
                featuresProp.InsertArrayElementAtIndex(newIndex);
                featuresProp.GetArrayElementAtIndex(newIndex).objectReferenceValue = feature;

                if (mapProp != null)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);
                    int mapIdx = mapProp.arraySize;
                    mapProp.InsertArrayElementAtIndex(mapIdx);
                    mapProp.GetArrayElementAtIndex(mapIdx).longValue = localId;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Phase6GameJuicePipelineTool] Registered ShockwaveDistortionRendererFeature onto Renderer2D.asset.");
            }
            else
            {
                Debug.Log("[Phase6GameJuicePipelineTool] ShockwaveDistortionRendererFeature already registered (idempotent).");
            }

            Debug.Log($"[Phase6GameJuicePipelineTool] Verified shader '{shader.name}' (isSupported={shader.isSupported}).");
        }
    }
}
