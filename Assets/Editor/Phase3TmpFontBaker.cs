#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Bakes Pretendard Korean/Damage TMP SDF FontAssets, outline materials, and wires TMP_Settings
    /// on behalf of Phase3UiAssetPipelineTool.
    /// </summary>
    public static class Phase3TmpFontBaker
    {
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string BoldFontPath = "Assets/Resources/Fonts/Pretendard-Bold.ttf";
        public const string ExtraBoldFontPath = "Assets/Resources/Fonts/Pretendard-ExtraBold.ttf";
        public const string KrSdfPath = "Assets/Resources/Fonts/HappyShootKR_SDF.asset";
        public const string KrOutlineMatPath = "Assets/Resources/Fonts/HappyShootKR_SDF_Outline.mat";
        public const string DamageSdfPath = "Assets/Resources/Fonts/HappyShootDamage_SDF.asset";

        public static TMP_FontAsset BuildKoreanSdfFont(Action<string> ensureFolder, out Material outlineMat)
        {
            outlineMat = null;
            ensureFolder?.Invoke("Assets/Resources/Fonts");

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[Phase3UiPipeline] Missing bundled Korean TTF at {BoldFontPath}!");
                return null;
            }

            if (File.Exists(KrSdfPath)) AssetDatabase.DeleteAsset(KrSdfPath);
            if (File.Exists(KrOutlineMatPath)) AssetDatabase.DeleteAsset(KrOutlineMatPath);

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont, samplingPointSize: 36, atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA, atlasWidth: 1024, atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: true);

            if (fontAsset == null)
            {
                Debug.LogError("[Phase3UiPipeline] TMP_FontAsset.CreateFontAsset failed for Pretendard-Bold!");
                return null;
            }

            fontAsset.name = "HappyShootKR_SDF";
            SetClearDynamicDataOnBuild(fontAsset, false);

            Shader mobileSdf = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (mobileSdf != null && fontAsset.material != null) fontAsset.material.shader = mobileSdf;

            fontAsset.TryAddCharacters(CollectCodebaseCharacters(), out _);

            AssetDatabase.CreateAsset(fontAsset, KrSdfPath);
            PersistFontSubAssets(fontAsset, "HappyShootKR_SDF");

            if (fontAsset.material != null)
            {
                outlineMat = new Material(fontAsset.material) { name = "HappyShootKR_SDF_Outline" };
                outlineMat.EnableKeyword("OUTLINE_ON");
                outlineMat.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.95f));
                outlineMat.SetFloat("_OutlineWidth", 0.16f);
                outlineMat.EnableKeyword("UNDERLAY_ON");
                outlineMat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.78f));
                outlineMat.SetFloat("_UnderlayOffsetX", 0.5f);
                outlineMat.SetFloat("_UnderlayOffsetY", -0.5f);
                outlineMat.SetFloat("_UnderlayDilate", 0.08f);
                outlineMat.SetFloat("_UnderlaySoftness", 0.05f);
                AssetDatabase.CreateAsset(outlineMat, KrOutlineMatPath);
                EditorUtility.SetDirty(outlineMat);
            }

            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        public static TMP_FontAsset BuildDamageSdfFont()
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ExtraBoldFontPath)
                ?? AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath);
            if (sourceFont == null) return null;

            if (File.Exists(DamageSdfPath)) AssetDatabase.DeleteAsset(DamageSdfPath);

            var dmgAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont, samplingPointSize: 54, atlasPadding: 7,
                renderMode: GlyphRenderMode.SDFAA, atlasWidth: 512, atlasHeight: 512,
                atlasPopulationMode: AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: false);

            if (dmgAsset == null) return null;

            dmgAsset.name = "HappyShootDamage_SDF";
            SetClearDynamicDataOnBuild(dmgAsset, false);

            Shader mobileSdf = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (mobileSdf != null && dmgAsset.material != null) dmgAsset.material.shader = mobileSdf;

            const string damageChars = "0123456789,!+-% .:/()[]ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz치명타회피막음흡수";
            dmgAsset.TryAddCharacters(damageChars, out _);

            if (dmgAsset.material != null)
            {
                dmgAsset.material.EnableKeyword("OUTLINE_ON");
                dmgAsset.material.SetColor("_OutlineColor", Color.black);
                dmgAsset.material.SetFloat("_OutlineWidth", 0.24f);
                dmgAsset.material.EnableKeyword("UNDERLAY_ON");
                dmgAsset.material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
                dmgAsset.material.SetFloat("_UnderlayOffsetX", 0.6f);
                dmgAsset.material.SetFloat("_UnderlayOffsetY", -0.6f);
            }

            AssetDatabase.CreateAsset(dmgAsset, DamageSdfPath);
            PersistFontSubAssets(dmgAsset, "HappyShootDamage_SDF");
            EditorUtility.SetDirty(dmgAsset);
            return dmgAsset;
        }

        public static void ConfigureTmpSettings(TMP_FontAsset defaultFont, TMP_SpriteAsset defaultSprites)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null)
            {
                Debug.LogWarning($"[Phase3UiPipeline] TMP Settings not found at {TmpSettingsPath}.");
                return;
            }

            var so = new SerializedObject(settings);
            var fontProp = so.FindProperty("m_defaultFontAsset");
            if (fontProp != null && defaultFont != null) fontProp.objectReferenceValue = defaultFont;

            var spriteProp = so.FindProperty("m_defaultSpriteAsset");
            if (spriteProp != null && defaultSprites != null) spriteProp.objectReferenceValue = defaultSprites;

            var warnProp = so.FindProperty("m_warningsDisabled");
            if (warnProp != null) warnProp.boolValue = true;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        public static void SetSerializedString(UnityEngine.Object obj, string fieldName, string value)
        {
            if (obj == null) return;
            var so = new SerializedObject(obj);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.stringValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetClearDynamicDataOnBuild(TMP_FontAsset fontAsset, bool value)
        {
            if (fontAsset == null) return;
            var so = new SerializedObject(fontAsset);
            var prop = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (prop != null)
            {
                prop.boolValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PersistFontSubAssets(TMP_FontAsset fontAsset, string baseName)
        {
            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{baseName} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    var tex = fontAsset.atlasTextures[i];
                    if (tex != null)
                    {
                        tex.name = $"{baseName} Atlas_{i}";
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
            }
        }

        private static string CollectCodebaseCharacters()
        {
            var unique = new HashSet<char>();
            for (int c = 32; c <= 126; c++) unique.Add((char)c);

            const string extraSymbols = "★☆·•×÷±→←↑↓▶◀▼▲✕✓—–…「」『』【】°℃₩";
            foreach (char c in extraSymbols) unique.Add(c);

            string srcRoot = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "src");
            if (Directory.Exists(srcRoot))
            {
                foreach (string file in Directory.GetFiles(srcRoot, "*.cs", SearchOption.AllDirectories))
                {
                    string text = File.ReadAllText(file, Encoding.UTF8);
                    for (int i = 0; i < text.Length; i++)
                    {
                        char c = text[i];
                        if ((c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u3131' && c <= '\u318E'))
                            unique.Add(c);
                    }
                }
            }

            const string commonExtra = "가나다라마바사아자차카타파하거너더러머버서어저처커터퍼허고노도로모보소오조초코토포호구누두루무부수우주추쿠투푸후기니디리미비시이지치키티피히강공격방어체력마력속도범위회피치명타보상선택완료진화각성강화장착해제구매판매교환골드보석루비에메랄드자수정마법사전사궁수원정대리더동료호위수호돌격요새코어마차탈출차원보스승리패배일시정지계속다시시작종료설정저장초기화튜토리얼건너뛰기이동대시경험치레벨업리롤";
            foreach (char c in commonExtra) unique.Add(c);

            var sb = new StringBuilder(unique.Count);
            foreach (char c in unique) sb.Append(c);
            return sb.ToString();
        }
    }
}
#endif
