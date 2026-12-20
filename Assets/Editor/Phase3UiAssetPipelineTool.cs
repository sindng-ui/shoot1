#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using HappyShoot.View.UI.Core;

namespace HappyShoot.Editor
{
    /// <summary>
    /// Headless & MenuItem Phase 3 UI Asset Pipeline:
    /// 1) Imports official TMP Essential Resources (TMP Settings + Mobile SDF Shaders)
    /// 2) Generates 52 Fantasy 64x64 UI Icon PNGs + packs Atlas_UiIcons.spriteatlasv2 + UiIconCatalog.asset
    /// 3) Builds HappyShootIcons_SpriteAsset.asset (TMP_SpriteAsset for 1-draw-call inline icons)
    /// 4) Builds HappyShootKR_SDF.asset (Pretendard-Bold Dynamic Multi-Atlas SDF pre-warmed with Korean) + Outline Material
    /// 5) Builds HappyShootDamage_SDF.asset (Pretendard-ExtraBold compact numeric SDF with thick black outline)
    /// 6) Configures TMP Settings defaultFontAsset & defaultSpriteAsset
    /// CLI: -batchmode -nographics -quit -executeMethod HappyShoot.Editor.Phase3UiAssetPipelineTool.BuildAll
    /// </summary>
    public static class Phase3UiAssetPipelineTool
    {
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string BoldFontPath = "Assets/Resources/Fonts/Pretendard-Bold.ttf";
        private const string ExtraBoldFontPath = "Assets/Resources/Fonts/Pretendard-ExtraBold.ttf";
        private const string KrSdfPath = "Assets/Resources/Fonts/HappyShootKR_SDF.asset";
        private const string KrOutlineMatPath = "Assets/Resources/Fonts/HappyShootKR_SDF_Outline.mat";
        private const string DamageSdfPath = "Assets/Resources/Fonts/HappyShootDamage_SDF.asset";
        private const string SpriteAssetPath = "Assets/Resources/Fonts/HappyShootIcons_SpriteAsset.asset";
        private const string UiAtlasPath = "Assets/Resources/Art/Atlases/Atlas_UiIcons.spriteatlasv2";
        private const string UiCatalogPath = "Assets/Resources/Art/UiIconCatalog.asset";

        [MenuItem("HappyShoot/Assets/1. Import TMP Essential Resources", priority = 44)]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) != null)
            {
                Debug.Log("[Phase3UiPipeline] TMP Essential Resources already imported.");
                return;
            }

            string pkgPath = FindTmpEssentialPackagePath();
            if (string.IsNullOrEmpty(pkgPath))
            {
                Debug.LogError("[Phase3UiPipeline] Could not locate TMP Essential Resources.unitypackage in Library/PackageCache!");
                return;
            }

            Debug.Log($"[Phase3UiPipeline] Importing TMP Essential Resources from: {pkgPath}");
            AssetDatabase.ImportPackage(pkgPath, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        [MenuItem("HappyShoot/Assets/2. Build Phase 3 UI Fonts & Icons", priority = 45)]
        public static void BuildAll()
        {
            Debug.Log("[Phase3UiPipeline] === Starting Phase 3 UI Font & Icon Bake ===");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ImportTmpEssentials();

            // 1. Generate 52 UI Icons + packed 512x512 sheet
            var cells = Phase3UiIconGenerator.GenerateAllIcons();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureUiIconImporters();
            var uiAtlas = BuildUiIconAtlas();
            BuildUiIconCatalog(uiAtlas);

            // 2. Build TMP SpriteAsset for inline <sprite name="..."> icons
            var spriteAsset = BuildTmpSpriteAsset(cells);

            // 3. Build Korean Master SDF Font + Shared Outline Material
            var krSdf = BuildKoreanSdfFont(out var krOutlineMat);

            // 4. Build High-Impact Damage Number SDF Font
            var dmgSdf = BuildDamageSdfFont();

            // 5. Wire TMP_Settings defaults
            ConfigureTmpSettings(krSdf, spriteAsset);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Verification reload check
            var verifyKr = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KrSdfPath);
            var verifyDmg = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DamageSdfPath);
            var verifySprites = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(SpriteAssetPath);
            var verifySettings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            string krAtlasSize = (verifyKr?.atlasTextures != null && verifyKr.atlasTextures.Length > 0 && verifyKr.atlasTextures[0] != null)
                ? $"{verifyKr.atlasTextures[0].width}x{verifyKr.atlasTextures[0].height}"
                : "none";
            string dmgAtlasSize = (verifyDmg?.atlasTextures != null && verifyDmg.atlasTextures.Length > 0 && verifyDmg.atlasTextures[0] != null)
                ? $"{verifyDmg.atlasTextures[0].width}x{verifyDmg.atlasTextures[0].height}"
                : "none";
            bool settingsFontWired = false;
            bool settingsSpriteWired = false;
            if (verifySettings != null)
            {
                var verifySo = new SerializedObject(verifySettings);
                settingsFontWired = verifySo.FindProperty("m_defaultFontAsset")?.objectReferenceValue != null;
                settingsSpriteWired = verifySo.FindProperty("m_defaultSpriteAsset")?.objectReferenceValue != null;
            }
            Debug.Log($"[Phase3UiPipeline] VERIFY: KR_SDF={(verifyKr != null)}, Chars={verifyKr?.characterTable?.Count ?? 0}, Mat={(verifyKr?.material != null)}, Atlas0={(verifyKr?.atlasTextures != null && verifyKr.atlasTextures.Length > 0 && verifyKr.atlasTextures[0] != null)}, Atlas0Size={krAtlasSize}");
            Debug.Log($"[Phase3UiPipeline] VERIFY: DMG_SDF={(verifyDmg != null)}, Chars={verifyDmg?.characterTable?.Count ?? 0}, DmgAtlas0Size={dmgAtlasSize}, OutlineMat={(krOutlineMat != null)}, SpriteAsset={(verifySprites != null)}, SpriteCount={verifySprites?.spriteCharacterTable?.Count ?? 0}, TmpSettings={(verifySettings != null)}, DefaultFontWired={settingsFontWired}, DefaultSpriteWired={settingsSpriteWired}");
            Debug.Log("[Phase3UiPipeline] === Phase 3 UI Font & Icon Bake COMPLETED ===");
        }

        private static string FindTmpEssentialPackagePath()
        {
            string cacheRoot = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            if (!Directory.Exists(cacheRoot)) return null;
            foreach (string dir in Directory.GetDirectories(cacheRoot, "com.unity.ugui*"))
            {
                string candidate = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static void ConfigureUiIconImporters()
        {
            if (!AssetDatabase.IsValidFolder(Phase3UiIconGenerator.IconsFolder)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Phase3UiIconGenerator.IconsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 128;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.ClearPlatformTextureSettings("Android");
                importer.ClearPlatformTextureSettings("Standalone");

                importer.SaveAndReimport();
            }
        }

        private static SpriteAtlas BuildUiIconAtlas()
        {
            EnsureFolder("Assets/Resources/Art/Atlases");
            var atlasAsset = new SpriteAtlasAsset();
            var folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Phase3UiIconGenerator.IconsFolder);
            if (folderObj != null)
            {
                atlasAsset.Add(new[] { folderObj });
            }

            SpriteAtlasAsset.Save(atlasAsset, UiAtlasPath);
            AssetDatabase.ImportAsset(UiAtlasPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(UiAtlasPath) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = false,
                    padding = 4
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = false,
                    sRGB = true,
                    filterMode = FilterMode.Bilinear
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    maxTextureSize = 1024,
                    textureCompression = TextureImporterCompression.Compressed
                });
                importer.SaveAndReimport();
            }

            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAtlasPath);
        }

        private static void BuildUiIconCatalog(SpriteAtlas atlas)
        {
            EnsureFolder("Assets/Resources/Art");
            var catalog = AssetDatabase.LoadAssetAtPath<UiIconCatalogAsset>(UiCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UiIconCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, UiCatalogPath);
            }

            catalog.UiIconsAtlas = atlas;
            var entries = new List<UiIconCatalogAsset.IconEntry>(UiIconRichText.AllIconKeys.Length);
            foreach (string key in UiIconRichText.AllIconKeys)
            {
                string path = $"{Phase3UiIconGenerator.IconsFolder}/ui_{key}.png";
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null)
                {
                    entries.Add(new UiIconCatalogAsset.IconEntry { Key = key, Sprite = sp });
                }
            }
            catalog.Entries = entries.ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static TMP_SpriteAsset BuildTmpSpriteAsset(List<Phase3UiIconGenerator.CellInfo> cells)
        {
            EnsureFolder("Assets/Resources/Fonts");

            var sheetImporter = AssetImporter.GetAtPath(Phase3UiIconGenerator.SheetPath) as TextureImporter;
            if (sheetImporter != null)
            {
                sheetImporter.textureType = TextureImporterType.Default;
                sheetImporter.alphaIsTransparency = true;
                sheetImporter.mipmapEnabled = false;
                sheetImporter.filterMode = FilterMode.Bilinear;
                sheetImporter.maxTextureSize = 512;
                sheetImporter.textureCompression = TextureImporterCompression.Uncompressed;
                sheetImporter.SaveAndReimport();
            }

            var sheetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Phase3UiIconGenerator.SheetPath);
            if (sheetTex == null)
            {
                Debug.LogError("[Phase3UiPipeline] Failed to load packed icon sheet texture.");
                return null;
            }

            if (File.Exists(SpriteAssetPath))
            {
                AssetDatabase.DeleteAsset(SpriteAssetPath);
            }

            var spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            spriteAsset.name = "HappyShootIcons_SpriteAsset";
            SetSerializedString(spriteAsset, "m_Version", "1.1.0");
            spriteAsset.hashCode = TMP_TextUtilities.GetSimpleHashCode(spriteAsset.name);
            spriteAsset.spriteSheet = sheetTex;

            Shader spriteShader = Shader.Find("TextMeshPro/Sprite") ?? Shader.Find("UI/Default");
            var mat = new Material(spriteShader) { name = "HappyShootIcons_SpriteMat" };
            mat.mainTexture = sheetTex;
            spriteAsset.material = mat;
            spriteAsset.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(mat.name);

            spriteAsset.spriteGlyphTable.Clear();
            spriteAsset.spriteCharacterTable.Clear();

            int cellPx = Phase3UiIconGenerator.IconSize;
            foreach (var cell in cells)
            {
                var glyph = new TMP_SpriteGlyph
                {
                    index = (uint)cell.Index,
                    metrics = new GlyphMetrics(cellPx, cellPx, 0f, cellPx * 0.80f, cellPx),
                    glyphRect = new GlyphRect(cell.Col * cellPx, cell.RowFromBottom * cellPx, cellPx, cellPx),
                    scale = 1.15f,
                    atlasIndex = 0
                };
                spriteAsset.spriteGlyphTable.Add(glyph);

                var character = new TMP_SpriteCharacter((uint)(0xE000 + cell.Index), glyph)
                {
                    name = cell.Key,
                    scale = 1.15f
                };
                spriteAsset.spriteCharacterTable.Add(character);
            }

            spriteAsset.UpdateLookupTables();
            AssetDatabase.CreateAsset(spriteAsset, SpriteAssetPath);
            AssetDatabase.AddObjectToAsset(mat, spriteAsset);
            EditorUtility.SetDirty(spriteAsset);
            EditorUtility.SetDirty(mat);
            return spriteAsset;
        }

        private static TMP_FontAsset BuildKoreanSdfFont(out Material outlineMat)
        {
            outlineMat = null;
            EnsureFolder("Assets/Resources/Fonts");

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[Phase3UiPipeline] Missing bundled Korean TTF at {BoldFontPath}!");
                return null;
            }

            if (File.Exists(KrSdfPath)) AssetDatabase.DeleteAsset(KrSdfPath);
            if (File.Exists(KrOutlineMatPath)) AssetDatabase.DeleteAsset(KrOutlineMatPath);

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 36,
                atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (fontAsset == null)
            {
                Debug.LogError("[Phase3UiPipeline] TMP_FontAsset.CreateFontAsset failed for Pretendard-Bold!");
                return null;
            }

            fontAsset.name = "HappyShootKR_SDF";
            SetClearDynamicDataOnBuild(fontAsset, false);

            Shader mobileSdf = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (mobileSdf != null && fontAsset.material != null)
            {
                fontAsset.material.shader = mobileSdf;
            }

            // Pre-warm ASCII + punctuation + ALL Hangul characters scanned from Assets/src + common UI syllables
            string warmChars = CollectCodebaseCharacters();
            fontAsset.TryAddCharacters(warmChars, out _);

            AssetDatabase.CreateAsset(fontAsset, KrSdfPath);
            PersistFontSubAssets(fontAsset, "HappyShootKR_SDF");

            // Create shared 1-Pass SDF Outline + Underlay Material (replaces expensive UI.Outline 5x vertices)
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

        private static TMP_FontAsset BuildDamageSdfFont()
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ExtraBoldFontPath)
                ?? AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath);
            if (sourceFont == null) return null;

            if (File.Exists(DamageSdfPath)) AssetDatabase.DeleteAsset(DamageSdfPath);

            var dmgAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 54,
                atlasPadding: 7,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 512,
                atlasHeight: 512,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: false);

            if (dmgAsset == null) return null;

            dmgAsset.name = "HappyShootDamage_SDF";
            SetClearDynamicDataOnBuild(dmgAsset, false);

            Shader mobileSdf = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (mobileSdf != null && dmgAsset.material != null)
            {
                dmgAsset.material.shader = mobileSdf;
            }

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

        private static void SetSerializedString(UnityEngine.Object obj, string fieldName, string value)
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

        private static void ConfigureTmpSettings(TMP_FontAsset defaultFont, TMP_SpriteAsset defaultSprites)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null)
            {
                Debug.LogWarning($"[Phase3UiPipeline] TMP Settings not found at {TmpSettingsPath}.");
                return;
            }

            var so = new SerializedObject(settings);
            var fontProp = so.FindProperty("m_defaultFontAsset");
            if (fontProp != null && defaultFont != null)
            {
                fontProp.objectReferenceValue = defaultFont;
            }

            var spriteProp = so.FindProperty("m_defaultSpriteAsset");
            if (spriteProp != null && defaultSprites != null)
            {
                spriteProp.objectReferenceValue = defaultSprites;
            }

            var warnProp = so.FindProperty("m_warningsDisabled");
            if (warnProp != null)
            {
                warnProp.boolValue = true;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static string CollectCodebaseCharacters()
        {
            var unique = new HashSet<char>();

            // 1. Full printable ASCII
            for (int c = 32; c <= 126; c++) unique.Add((char)c);

            // 2. Common Korean punctuation & UI symbols
            const string extraSymbols = "★☆·•×÷±→←↑↓▶◀▼▲✕✓—–…「」『』【】°℃₩";
            foreach (char c in extraSymbols) unique.Add(c);

            // 3. Every Hangul character present in Assets/src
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
                        {
                            unique.Add(c);
                        }
                    }
                }
            }

            // 4. Extra common Korean UI/gameplay syllables for zero runtime hitches
            const string commonExtra = "가나다라마바사아자차카타파하거너더러머버서어저처커터퍼허고노도로모보소오조초코토포호구누두루무부수우주추쿠투푸후기니디리미비시이지치키티피히강공격방어체력마력속도범위회피치명타보상선택완료진화각성강화장착해제구매판매교환골드보석루비에메랄드자수정마법사전사궁수원정대리더동료호위수호돌격요새코어마차탈출차원보스승리패배일시정지계속다시시작종료설정저장초기화튜토리얼건너뛰기이동대시경험치레벨업리롤";
            foreach (char c in commonExtra) unique.Add(c);

            var sb = new StringBuilder(unique.Count);
            foreach (char c in unique) sb.Append(c);
            return sb.ToString();
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
