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
            var krSdf = Phase3TmpFontBaker.BuildKoreanSdfFont(EnsureFolder, out var krOutlineMat);

            // 4. Build High-Impact Damage Number SDF Font
            var dmgSdf = Phase3TmpFontBaker.BuildDamageSdfFont();

            // 5. Wire TMP_Settings defaults
            Phase3TmpFontBaker.ConfigureTmpSettings(krSdf, spriteAsset);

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
            Phase3TmpFontBaker.SetSerializedString(spriteAsset, "m_Version", "1.1.0");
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
